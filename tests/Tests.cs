using System;
using System.IO;
using System.Linq;
class Tests {
 static void Check(bool ok){if(!ok)throw new Exception("failed");}
 static int Main(string[] args){
  if(args.Length==1&&args[0]=="--samples"){
   foreach(Cue cue in Enum.GetValues(typeof(Cue)))File.WriteAllBytes(cue+".wav",Chimes.Render(cue));
   return 0;
  }
  if(args.Length>0){
   var client=new Obs();
   var engine=new Engine{Dir=args[1]};
   var sounds=new System.Collections.Generic.List<Cue>();
   engine.Sound=sounds.Add;
   var signal=new System.Threading.ManualResetEvent(false);
   client.On=(state,pos,t,path)=>{
    Console.WriteLine(state+" "+path);
    engine.Event(state,pos,t,path);
    if(state=="live"&&engine.Position(t)>=0)engine.Action(2,t,DateTime.UtcNow);
    if(state=="STOPPING")Check(sounds.Last()==Cue.End);
    if(state=="STOPPED")signal.Set();
   };
   var task=client.Run(int.Parse(args[0]),"test");
   bool ok=signal.WaitOne(9000);client.cancel.Cancel();
   if(task.IsFaulted)Console.WriteLine(task.Exception);
   return ok&&sounds.SequenceEqual(new[]{Cue.Start,Cue.Mark,Cue.Mark,Cue.End})?0:1;
  }
  try{
   var dir=Path.Combine(Path.GetTempPath(),"Marker-"+Guid.NewGuid());
   CheckSounds(dir);
   CheckTransitions(dir);
   CheckLongClock(dir);
   var heard=new System.Collections.Generic.List<Cue>();
   var e=new Engine{Auto=false,Dir=dir,Sound=heard.Add};
   e.Start();
   string f=e.s.FileName;
   for(int i=0;i<2;i++)e.Action(2,e.s.Start+5000,DateTime.UtcNow);
   using(File.Open(f,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
    try{e.Finish(null);}catch(IOException){}
    Check(e.s.Ending&&e.s.Dirty);
   }
   Check(heard.SequenceEqual(new[]{Cue.Start,Cue.Mark,Cue.Mark}));
   e.Action(4,Session.Now,DateTime.UtcNow);
   Check(heard.Count==4&&heard[3]==Cue.End);heard.Clear();
   Check(File.ReadAllLines(f)[0]=="序号 | 已用时间 | 北京时间");
   Check(!File.ReadAllText(f).Contains("+08:00"));
   Check(File.ReadAllLines(f).Count(x=>x.Contains("00:00:05"))==2);
   e.Auto=true;
   long t=Session.Now;e.Event("live",600000,t,null);
   var active=e.s;
   e.Action(1,t,DateTime.UtcNow);e.Action(4,t,DateTime.UtcNow);
   Check(e.s==active&&!active.Ending);
   e.Action(2,t+4999,DateTime.UtcNow);
   e.Action(3,t,DateTime.UtcNow);Check(!active.Dirty&&active.Count==1);
   Console.WriteLine("PASS OBS ignores new/end and allows mark/save");
   e.Event("PAUSED",0,t,null);Check(e.Position(t)<0);
   string v=Path.Combine(dir,"game.mkv");
   e.Event("STOPPED",0,t,v);
   Check(heard.SequenceEqual(new[]{Cue.Start,Cue.Mark,Cue.End}));heard.Clear();
   Chimes.Enabled=false;
   e.Auto=false;e.Action(1,t,DateTime.UtcNow);e.Action(2,Session.Now,DateTime.UtcNow);
   e.Action(3,t,DateTime.UtcNow);e.Action(4,t,DateTime.UtcNow);
   Check(heard.Count==0);Chimes.Enabled=true;
   Console.WriteLine("PASS start/mark/end, silent save, mute, failed end");
   Check(!e.Busy&&File.ReadAllText(Path.ChangeExtension(v,".txt")).Contains("00:10:04"));
   Check(Session.Time(360000000)=="100:00:00");
   e.Auto=false;e.Period=1;e.Start();e.Action(2,e.s.Start+3600000,new DateTime(2025,1,1,16,0,0,DateTimeKind.Utc));
   System.Threading.Thread.Sleep(1050);e.Tick();
   Check(!e.s.Dirty&&File.ReadAllText(e.s.FileName).Contains("2025-01-02 00:00:00"));
   var old=e.s.FileName;
   e.Start();Check(old!=e.s.FileName&&e.s.Count==0);e.Finish(null);
   e.Auto=true;e.Event("STARTED",0,0,null);e.Event("live",0,Session.Now,null);
   e.Action(2,Session.Now,DateTime.UtcNow);
   e.Event("STOPPING",0,Session.Now,null);e.Event("idle",0,Session.Now,null);e.Tick();Check(e.Busy);
   try{e.Event("STOPPED",0,0,v);}catch(IOException){}
   Check(e.Busy&&e.s.Ending&&File.ReadAllText(Path.ChangeExtension(v,".txt")).Contains("00:10:04"));
   Console.WriteLine("PASS "+dir);return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
 static void CheckSounds(string dir){
  var heard=new System.Collections.Generic.List<Cue>();
  var e=new Engine{Dir=dir,Sound=heard.Add};
  long t=Session.Now;
  e.Event("STARTED",0,t,null);e.Event("live",0,t,null);
  e.Event("STOPPING",0,t,null);
  Check(heard.SequenceEqual(new[]{Cue.Start,Cue.End}));
  Check(e.Busy&&e.Position(t)<0);
  e.Event("STOPPING",0,t,null);
  e.Event("live",800,t,null);e.Event("idle",0,t,null);
  e.Event("STOPPED",0,t,null);e.Event("live",850,t,null);
  Check(!e.Busy&&heard.Count==2);
  e.Event("STARTING",0,t,null);e.Event("live",0,t,null);
  e.Event("STARTED",0,t,null);e.Event("live",0,t,null);
  e.Event("STOPPED",0,t,null);e.Event("STOPPED",0,t,null);
  Check(heard.SequenceEqual(new[]{Cue.Start,Cue.End,Cue.Start,Cue.End}));
  Console.WriteLine("PASS immediate STOPPING, stale status, duplicate events, STOPPED fallback");
 }
 static void CheckLongClock(string dir){
  var e=new Engine{Dir=dir};
  long t=Session.Now;
  e.Event("live",600000,t,null);
  e.Event("live",601150,t+2000,null);
  Check(e.Position(t+3000)==603000);
  e.Event("PAUSED",0,t+4000,null);
  e.Event("RESUMED",0,t+14000,null);
  e.Event("live",604900,t+15000,null);
  Check(e.Position(t+15000)==605000);
  e.Finish(null);
  e.Event("STARTED",0,t,null);
  for(int i=0;i<=7200000;i+=2000){
   e.Event("live",Math.Max(0,i-850),t+i,null);
   Check(e.Position(t+i)==i);
  }
  e.Finish(null);
  Console.WriteLine("PASS late join, encoder jitter, simulated two-hour clock");
 }
 static void CheckTransitions(string dir){
  var e=new Engine{Dir=dir};
  long origin=Session.Now-8000;
  e.Event("STARTED",0,origin,null);
  e.Event("live",5100,origin+6000,null);
  Check(e.Position(origin+6250)==6250);
  e.Event("PAUSED",0,origin+6300,null);
  e.Event("RESUMED",0,origin+7300,null);
  e.Event("live",5900,origin+7800,null);
  Check(e.Position(origin+8000)==7000);
  e.Event("STOPPED",0,Session.Now,null);
  e.Event("STARTED",0,Session.Now,null);e.Event("live",0,Session.Now,null);
  e.Action(3,Session.Now,DateTime.UtcNow);
  e.Event("STOPPED",0,Session.Now,Path.Combine(dir,"empty.mp4"));
  Check(!Directory.Exists(dir)||!Directory.EnumerateFiles(dir).Any());
  e.Event("idle",0,Session.Now,null);
  e.Event("live",10000,Session.Now,null);
  e.Action(2,Session.Now,DateTime.UtcNow);
  e.Event("idle",0,Session.Now,null);
  Check(e.Busy&&e.Position(Session.Now)<0);
  e.Event("STOPPED",0,Session.Now,Path.Combine(dir,"first.mkv"));
  Check(File.Exists(Path.Combine(dir,"first.txt"))&&!e.Busy);
  e.Event("STARTED",0,Session.Now,null);
  e.Event("live",0,Session.Now,null);
  e.Event("SPLIT",0,Session.Now,null);
  e.Event("live",30000,Session.Now,null);
  Check(!e.Busy&&e.Position(Session.Now)<0);
  e.Event("STOPPED",0,Session.Now,null);
  e.Event("idle",0,Session.Now,null);
  e.Event("live",10000,Session.Now,null);
  e.Event("idle",0,Session.Now-5100,null);
  e.Tick();
  Check(!e.Busy&&e.History.Contains("未生成文件"));
  e.Event("idle",0,Session.Now,null);
  e.Event("live",10000,Session.Now,null);
  Check(e.Busy);
  e.Action(2,Session.Now,DateTime.UtcNow);
  e.Event("offline",0,Session.Now,"test");
  Check(Directory.GetFiles(dir,"*.videotimer.txt").Length==1);
  e.Event("live",12000,Session.Now,null);
  Check(e.Busy&&e.s.Count==0);
  e.Finish(null);
  Console.WriteLine("PASS delayed stop, split guard, timeout, reconnect");
 }
}
