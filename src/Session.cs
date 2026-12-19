using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Collections.Generic;

class Session {
 public static long Now {get{return Stopwatch.GetTimestamp()*1000/Stopwatch.Frequency;}}
 public static string Time(long ms){
  return String.Format("{0:00}:{1:00}:{2:00}",ms/3600000,ms/60000%60,ms/1000%60);
 }
 public string FileName,Last="-",Error="",Target;
 public bool Auto,Ending,Done;
 public long Start,Due;
 public int Count,Period=5;
 readonly Queue<string> rows=new Queue<string>();
 public volatile int LogCount;
 public string[] Rows(){lock(rows){var data=rows.ToArray();Array.Reverse(data);return data;}}
 long offset;
 StringBuilder pending=new StringBuilder();
 public Session(string dir,bool auto,long pos,int seconds){
  Auto=auto; Period=seconds;
  directory=dir;
  Start=Now;
  if(!Auto){Create();pending.AppendLine("序号 | 已用时间 | 北京时间");}
  Due=Start;
 }
 readonly string directory;
 void Create(){
  string dir=directory;
  Directory.CreateDirectory(dir);
  string stem=Path.Combine(dir,"LOL_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
  for(int i=0;;i++){
   string candidate=stem+"_"+i+(Auto?".videotimer.tmp":".txt");
   try{using(File.Open(candidate,FileMode.CreateNew,FileAccess.Write)){} FileName=candidate;break;}
   catch(IOException){if(!File.Exists(candidate)||i>=999)throw;}
  }
 }
 static string BeijingDate(DateTime utc){return utc.AddHours(8).ToString("yyyy-MM-dd HH:mm:ss");}
 public void Mark(long pos,DateTime utc){
  if(Ending||Done||pos<0)throw new InvalidOperationException("无法确定时间");
  if(pending.Length>1000000)throw new IOException("待保存记录过多，请检查磁盘");
  if(pending.Length==0)Due=Now+Period*1000;
  if(Auto&&Count==0)pending.AppendLine("序号 | OBS时间轴 | 北京时间");
  Last=Time(pos);
  string line=(++Count).ToString("000")+" | "+Last+" | "+BeijingDate(utc);
  pending.AppendLine(line);
  lock(rows){if(rows.Count==5000)rows.Dequeue();rows.Enqueue(line);LogCount=Count;}
 }
 public bool Dirty {get{return pending.Length>0;}}
 public void End(string video){
  if(Auto&&Count==0){Ending=Done=true;return;}
  if(!Ending){
   Ending=true;
   if(!String.IsNullOrEmpty(video)){
    Target=Path.ChangeExtension(video,".txt");
    pending.AppendLine("视频 | "+Path.GetFileName(video));
   }
   pending.AppendLine("共 "+Count+" 条");
  }
  Save();
 }
 public void Save(){
  if(Done)return;
  try{
   if(Dirty){
    if(FileName==null)Create();
    byte[] bytes=Encoding.UTF8.GetBytes(pending.ToString());
    using(var f=new FileStream(FileName,FileMode.Open,FileAccess.ReadWrite,FileShare.Read)){
     if(f.Length<offset||f.Length>offset+bytes.Length)throw new IOException("文件长度已改变");
     f.Position=offset;
     for(long i=0;i<f.Length-offset;i++)if(f.ReadByte()!=bytes[i])throw new IOException("文件内容冲突");
     int skip=(int)(f.Length-offset);
     f.Write(bytes,skip,bytes.Length-skip);
     f.Flush(true);
    }
    offset+=bytes.Length; pending.Clear();
   }
   if(Ending){
    if(Auto&&Target==null)Target=Path.ChangeExtension(FileName,"txt");
    if(Target!=null){
     if(File.Exists(Target))throw new IOException("同名 TXT 已存在，记录保留在 "+FileName);
     File.Move(FileName,Target); FileName=Target;
    }
    Done=true;
   }
   Error="";
  }catch(Exception e){Error=e.Message;Due=Now+10000;throw;}
 }
}
