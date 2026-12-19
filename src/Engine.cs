using System;
using System.IO;

class Engine {
 public Action<Cue> Sound {get;set;}
 void Notify(Cue cue){
  if(Sound==null||!Chimes.Enabled)return;
  try{Sound(cue);}catch(Exception ex){Notice="提示音不可用 · "+ex.Message;}
 }
 public Session s;
 public bool Auto=true,Exit;
 public int Period=5;
 public string Dir,Status="等待连接",Notice="",History="";
 public string OutputDir;
 public long zero,stamp;
 bool live,hold,stopping,split;
 bool starting,awaitIdle,endPlayed;
 void StopCue(){
  if(!Busy||s.Ending||endPlayed)return;
  endPlayed=true;
  Notify(Cue.End);
 }
 long idleDeadline;
 // Encoded frame counts can trail captured video by the encoder queue.
 // Keep the capture clock anchored at STARTED when observed.
 bool anchored,estimated;
 long pausedAt;
 int retries;
 public bool Busy {get{return s!=null;}}
 public long Position(long t){
  if(!Auto)return Busy?t-s.Start:-1;
  return live&&t-stamp<=5000?t-zero:-1;
 }
 public void Start(){
  long pos=Auto?Position(Session.Now):0;
  if(pos<0)throw new Exception("OBS 时间不可用");
  if(Busy){
   if(s.Ending)throw new Exception("请先完成保存");
   s.Save();
  }
  var n=new Session(Auto&&OutputDir!=null?OutputDir:Dir,Auto,pos,Period);
  if(Busy)Finish(null);
  s=n;hold=false;endPlayed=false;retries=0;s.Save();Notify(Cue.Start);
 }
 public void Finish(string path,bool announce=false){
  if(!Busy)return;
  hold=Auto;
  s.End(path);
  History=s.FileName==null?"本次无时间戳，未生成文件":"已保存 "+s.FileName;
  if(s.FileName==null)Notice="";
  s=null;
  if(announce)Notify(Cue.End);
 }
 public void Event(string state,long pos,long t,string path){
  if(!Auto)return;
  if(state=="directory"){
   OutputDir=null;
   if(!String.IsNullOrWhiteSpace(path)&&Path.IsPathRooted(path)&&Directory.Exists(path))
    OutputDir=Path.GetFullPath(path);
   else Notice="未取得有效 OBS 目录，使用本地目录 "+Dir;
   return;
  }
  live=false;
  if(state=="STARTING"){starting=true;Status="正在启动";return;}
  if(state=="STARTED"||state=="offline"){
   starting=false;awaitIdle=false;
  }
  if(state=="idle")awaitIdle=false;
  if(state=="STOPPED"){starting=false;awaitIdle=true;}
  if(state=="STARTED"){anchored=true;estimated=false;zero=t;pausedAt=0;}
  if(state=="STOPPED"||state=="offline"||state=="SPLIT"||state=="idle"){
   anchored=false;estimated=false;pausedAt=0;
  }
  if((state=="PAUSED"||state=="paused")&&pausedAt==0)pausedAt=t;
  if((state=="RESUMED"||state=="live")&&pausedAt!=0){
   if(anchored||estimated)zero+=t-pausedAt;
   pausedAt=0;
  }
  switch(state){
   case "STOPPING":starting=false;stopping=true;Status="正在停止，等待视频路径";StopCue();return;
   case "live":
    if(starting||awaitIdle)return;
    if(split){Status="分文件不支持，请结束本次录制";return;}
    if(idleDeadline!=0&&!stopping){
     idleDeadline=0;
     if(Busy&&!s.Ending)Finish(null);
     Notice="未收到停止事件，已保留本地记录，等待下一次 OBS 录制";
     return;
    }
    if(stopping)return;
    if(Busy&&!s.Ending&&stamp>0&&t-pos>zero+1500&&(Status=="录制中"||Status=="录制中 · 中途接入")){
     hold=Auto;Status="时间跳变，请核对素材";Finish(null);return;
    }
    live=true;stamp=t;
    // A slower encoder sample must never move an active timeline backwards.
    if((!anchored&&!estimated)||pos>t-zero+500){
     zero=t-pos;anchored=false;estimated=true;
    }else if(estimated)zero=Math.Min(zero,t-pos);
    Status=anchored?"录制中":"录制中 · 中途接入";
    if(!Busy&&!hold)Start();
    break;
   case "paused":case "PAUSED":Status="已暂停";break;
   case "idle":case "STOPPED":
    if(state=="STOPPED")StopCue();
    if(state=="idle"&&Busy&&!s.Ending){
     if(idleDeadline==0)idleDeadline=t+5000;
     Status="等待视频路径";return;
    }
    idleDeadline=0;split=false;stopping=false;Status="等待录制";
    if(Busy&&String.IsNullOrWhiteSpace(path))Notice="未取得视频路径，仅保存本地副本";
    if(Busy&&!s.Ending)Finish(path);
    hold=false;break;
   case "STARTED":idleDeadline=0;split=false;stopping=false;if(Busy&&!s.Ending)Finish(null);hold=false;Status="正在校准";break;
   case "offline":case "SPLIT":
    idleDeadline=0;
    if(state=="SPLIT")split=true;
    stopping=false;Status=state=="SPLIT"?"分文件不支持，请核对记录":"连接失败 · "+path;
    if(Busy&&!s.Ending){Notice="素材中断，前段保留在本地目录";Finish(null);if(state=="offline")hold=false;}
    break;
   default:Status="校准中";break;
  }
 }
 public void Action(int i,long t,DateTime utc){
  Notice="";
  if(Auto&&(i==1||i==4))return;
  if(i==1){Start();return;}
  if(i==5){if(Busy)Finish(null);Exit=true;return;}
  if(!Busy)throw new Exception("没有活动记录");
  if(i==2){s.Mark(Position(t),utc);Notify(Cue.Mark);}
  if(i==3&&!s.Ending){s.Save();retries=0;}
  else if(i==3||i==4)Finish(null,i==4);
 }
 public void Tick(){
  if(idleDeadline!=0&&Session.Now>=idleDeadline){
   idleDeadline=0;
   Event("STOPPED",0,Session.Now,null);
  }
  if(Busy&&(s.Dirty||s.Ending)&&Session.Now>=s.Due&&retries<3){
   retries++;
   if(s.Ending)Finish(null);else s.Save();
   retries=0;
  }
 }
}
