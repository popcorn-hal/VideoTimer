using System;
using System.Text;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

class Obs {
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 public Action<string,long,long,string> On;
 public CancellationTokenSource cancel=new CancellationTokenSource();
 ClientWebSocket socket;
 CancellationToken Token {get{return cancel.Token;}}
 static string Hash(string s){
  using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(s)));
 }
 async Task Send(object data){
  var b=Encoding.UTF8.GetBytes(json.Serialize(data));
  await socket.SendAsync(new ArraySegment<byte>(b),WebSocketMessageType.Text,true,Token);
 }
 async Task<Map> Read(){
  var b=new byte[65536];int n=0;
  while(true){
   var r=await socket.ReceiveAsync(new ArraySegment<byte>(b,n,b.Length-n),Token);
   if(r.MessageType!=WebSocketMessageType.Text)throw new Exception("连接关闭，请核对密码");
   n+=r.Count;
   if(r.EndOfMessage)return json.Deserialize<Map>(Encoding.UTF8.GetString(b,0,n));
   if(n==b.Length)throw new Exception("消息过长");
  }
 }
 async Task<Map> Hello(){
  var task=Read();
  if(await Task.WhenAny(task,Task.Delay(5000,Token))!=task)throw new TimeoutException();
  return await task;
 }
 async Task<Map> ConnectLocal(int port){
  bool unexpected=false;
  foreach(string host in new[]{"[::1]","127.0.0.1"}){
   Token.ThrowIfCancellationRequested();
   socket=new ClientWebSocket();
   try{
    socket.Options.Proxy=null;
    using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(Token)){
     timeout.CancelAfter(2000);
     await socket.ConnectAsync(new Uri("ws://"+host+":"+port),timeout.Token);
    }
    var hello=await Hello();
    var data=hello.ContainsKey("d")?hello["d"] as Map:null;
    if(data!=null&&hello.ContainsKey("op")&&Convert.ToInt32(hello["op"])==0&&
       data.ContainsKey("obsWebSocketVersion")&&data.ContainsKey("rpcVersion"))return data;
    unexpected=true;
   }catch(Exception err){if(socket.State==WebSocketState.Open||err.GetBaseException().Message.Contains("404"))unexpected=true;}
   socket.Dispose();
  }
  throw new Exception(unexpected?"端口未返回 OBS 握手，请检查端口冲突":"无法连接 OBS，请核对 WebSocket 开关及端口 "+port);
 }
 public async Task Run(int port,string password){
  while(!Token.IsCancellationRequested){
   try{
    var d=await ConnectLocal(port);
    using(socket){
     var id=new Map{{"rpcVersion",1},{"eventSubscriptions",64}};
     if(d.ContainsKey("authentication")){
      var a=(Map)d["authentication"];
      id["authentication"]=Hash(Hash(password+a["salt"])+a["challenge"]);
     }
     await Send(new {op=1,d=id});
     if((int)(await Hello())["op"]!=2)throw new Exception("认证失败");
     long next=0,sent=0;int seq=0;
     bool refreshDirectory=true;
     var read=Read();
     while(!Token.IsCancellationRequested){
      if(Session.Now>=next){
       sent=Session.Now;
       if(refreshDirectory){
        await Send(new {op=6,d=new {requestType="GetRecordDirectory",requestId="dir"+(seq+1)}});
        refreshDirectory=false;
       }
       await Send(new {op=6,d=new {requestType="GetRecordStatus",requestId=(++seq).ToString()}});
       next=sent+3000;
      }
      if(await Task.WhenAny(read,Task.Delay((int)Math.Max(1,next-Session.Now),Token))!=read){
       if(sent!=0)throw new TimeoutException("OBS 无响应");
       continue;
      }
      var msg=await read;long now=Session.Now;
      d=(Map)msg["d"];
      if((int)msg["op"]==5){
       string type=(string)d["eventType"];
       if(type=="RecordStateChanged"||type=="RecordFileChanged"){
        var ev=(Map)d["eventData"];
        string state=type=="RecordFileChanged"?"SPLIT":((string)ev["outputState"]).Replace("OBS_WEBSOCKET_OUTPUT_","");
        if(state=="STARTED")refreshDirectory=true;
        On(state,0,now,ev.ContainsKey("outputPath")?(string)ev["outputPath"]:null);
        next=0;
       }
      }else if((int)msg["op"]==7&&(string)d["requestId"]=="dir"+seq){
       var result=d.ContainsKey("responseData")?d["responseData"] as Map:null;
       On("directory",0,now,result!=null&&result.ContainsKey("recordDirectory")?result["recordDirectory"] as string:null);
      }else if((int)msg["op"]==7&&(string)d["requestId"]==seq.ToString()){
       var r=(Map)d["responseData"];
       bool active=(bool)r["outputActive"];
       if(now-sent>500)throw new TimeoutException("OBS 延迟过高");
       On(!active?"idle":(bool)r["outputPaused"]?"paused":"live",Convert.ToInt64(r["outputDuration"]),(sent+now)/2,null);
       sent=0;next=now+(active?2000:10000);
      }
      read=Read();
     }
    }
   }catch(Exception e){
    if(Token.IsCancellationRequested)return;
    On("offline",0,Session.Now,e.Message);
   }
   await Task.Delay(5000,Token);
  }
 }
}
