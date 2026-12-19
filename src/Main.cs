using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Security.Cryptography;
using System.Linq;

[assembly: System.Reflection.AssemblyProduct("VideoTimer")]
[assembly: System.Reflection.AssemblyFileVersion("0.9.3.0")]
[assembly: System.Reflection.AssemblyVersion("0.9.3.0")]

partial class MainWindow:Form {
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,int mods,int key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LOLMarker");
 #if SMOKE
 static int Smoke(){
  var edge=new Press();
  if(!edge.Native(10)||edge.Sample(true,true,20)||edge.Sample(true,true,90))return 41;
  edge.Sample(false,false,100);
  if(!edge.Sample(true,true,120)||edge.Native(117)||edge.Sample(true,true,300))return 42;
  edge.Sample(false,false,320);
  if(edge.Sample(true,false,360)||edge.Sample(true,true,400))return 43;
  edge.Sample(false,false,420);
  if(!edge.Sample(true,true,440)||edge.Sample(true,true,900))return 44;
  edge.Sample(false,false,920);
  if(!edge.Native(930)||!edge.Native(950))return 45;
  Console.WriteLine("PASS missing native events, both delivery orders, hold, rapid taps, modifiers");
  home=Path.Combine(Path.GetTempPath(),"MarkerUi-"+Guid.NewGuid());
  Directory.CreateDirectory(home);config=Path.Combine(home,"settings");
  wake=new EventWaitHandle(false,EventResetMode.AutoReset);
  using(var w=new MainWindow()){
   if(!w.audio.Checked||!Chimes.Enabled)return 16;
   w.audio.Checked=false;
   w.port.Value=19467;w.pwd.Text="temporary-test";
   if(!w.Persist())throw new Exception(w.alert);
   using(var restored=new MainWindow()){
    if(restored.audio.Checked||Chimes.Enabled)return 17;
    restored.audio.Checked=true;
    if(!Chimes.Enabled||File.ReadAllText(restored.AudioPath)!="on")return 18;
    if(restored.port.Value!=19467||restored.pwd.Text!="temporary-test")return 8;
    restored.busy=true;restored.ready=true;restored.RefreshUI();
    if(!restored.buttons[2].Enabled||restored.buttons[1].Enabled||restored.buttons[4].Enabled||!restored.buttons[3].Enabled)return 9;
    if(restored.ReadClose()!="ask"||!restored.Remember("hide")||w.ReadClose()!="hide"||!w.Remember("exit")||restored.ReadClose()!="exit"||!w.Remember("ask"))return 12;
    Console.WriteLine("PASS OBS controls and persistent close preference");
    restored.ready=false;restored.RefreshUI();
    if(restored.buttons[2].Enabled)return 10;
    restored.busy=false;restored.RefreshUI();
    restored.tray.Dispose();restored.Fire(5);
   }
   if(w.ConnectionDialog()||w.port.Value!=19467||w.pwd.Text!="temporary-test")return 11;
   Console.WriteLine("PASS saved port and password, dialog cancel, disabled/active states");
   if(Environment.GetEnvironmentVariable("MARKER_TEST_HOTKEY")=="1"){
   var test=Defaults();string err;
   test[1]=test[4]=0;test[2]=5;test[3]=6;
   if(!w.SaveKeys(test,out err)||!w.mouseOn)return 21;
   int got=0;w.capture=k=>got=got*10+k;
   foreach(int header in new[]{16,24}){
    var packet=new byte[96];got=0;
    foreach(ushort flag in new ushort[]{64,128,256,512}){
     BitConverter.GetBytes(flag).CopyTo(packet,header+4);
     w.ParseMouse(packet,(uint)(header+24),header);
    }
    if(got!=56)return 28;
    packet[header+4]=64;
    w.ParseMouse(packet,uint.MaxValue,header);w.ParseMouse(packet,12,header);
    if(got!=56)return 29;
   }
   if(File.ReadAllText(w.KeyPath).Trim()!="0,0,5,6,0")return 30;
   w.capture=null;
   if(got!=56||!w.SaveKeys(new int[5],out err)||w.mouseOn)return 22;
   Console.WriteLine("PASS side buttons registration, press/release dispatch");
   test=Defaults();
   for(int k=1;k<=4;k++)test[k]=(int)(Keys.Control|Keys.Shift)+(int)Keys.F17+k;
   if(!w.SaveKeys(test,out err)){Console.WriteLine(err);return 4;}
   if(w.ids[1]!=0||w.ids[4]!=0||w.ids[2]==0||w.ids[3]==0)return 13;
   w.run.SelectedIndex=1;
   if(w.ids[1]==0||w.ids[4]==0)return 14;
   w.run.SelectedIndex=0;
   if(w.ids[1]!=0||w.ids[4]!=0)return 15;
   test[2]=test[1];if(w.SaveKeys(test,out err)||w.codes[2]!=((int)(Keys.Control|Keys.Shift)+(int)Keys.F19))return 5;
   test=(int[])w.desired.Clone();test[2]=(int)(Keys.Alt|Keys.F22);
   if(!w.SaveKeys(test,out err))return 6;
   if(!w.SaveKeys(new int[5],out err))return 7;
   Console.WriteLine("PASS RegisterHotKey");}
   w.run.SelectedIndex=1;w.Fire(1);
   if(!SpinWait.SpinUntil(()=>w.busy,3000))return 1;
   // Drop all native events. Feed only sampled states through the real
   // binding filter, dispatcher, session queue and history.
   var beforeCodes=w.codes;var beforeIds=w.ids;
   simulated=new int[0];
   foreach(int code in new[]{(int)(Keys.Alt|Keys.F1),5,6}){
    w.codes=new[]{0,0,code,0,0};w.ids=new[]{0,0,Side(code)?-code:123,0,0};
    w.ResetInput();
    if(!w.fallback.Enabled)return 46;
    if(!Side(code)){
     simulated=new[]{18,112,16};w.CheckBindings(null,null);
     simulated=new int[0];w.CheckBindings(null,null);
    }
    simulated=Side(code)?new[]{code}:new[]{18,112};
    for(int n=0;n<8;n++)w.CheckBindings(null,null);
    simulated=new int[0];w.CheckBindings(null,null);
   }
   w.codes=beforeCodes;w.ids=beforeIds;simulated=null;w.ResetInput();
   if(!SpinWait.SpinUntil(()=>w.visibleSession!=null&&w.visibleSession.Rows().Length==3,3000))return 47;
   Console.WriteLine("PASS Alt+F1, XButton1, XButton2: exactly three marks without native notifications");
   var samples=new long[1000];
   for(int i=0;i<samples.Length;i++){
    long before=System.Diagnostics.Stopwatch.GetTimestamp();
    w.Fire(2);
    samples[i]=System.Diagnostics.Stopwatch.GetTimestamp()-before;
   }
   w.Fire(5);
   if(!SpinWait.SpinUntil(()=>w.quit,3000))return 2;
   if(w.visibleSession==null||w.visibleSession.Rows().Length!=1003||!w.visibleSession.Rows()[0].StartsWith("1003 |"))return 23;
   w.rememberMode=w.startHidden=w.light=w.skipDialog=true;w.SavePrefs();
   w.light=false;w.ReadPrefs();if(!w.light||w.lastMode!=1||!w.startHidden||!w.skipDialog)return 24;
   foreach(string st in new[]{"等待录制","录制中","已暂停","等待 OBS 启动","连接失败"}){
    w.state="OBS   /   "+st;w.Indicator();
    if(!w.status.Text.Contains(st=="连接失败"?"正在重连":st))return 25;
   }
   w.ToggleHistory();if(!w.expanded||w.list.Items.Count!=1003)return 26;
   w.ToggleHistory();if(w.expanded)return 27;
   Console.WriteLine("PASS history, collapse, preferences, five states");
   w.tray.Dispose();
   Console.WriteLine(w.info);
   Array.Sort(samples);
   Console.WriteLine("Fire enqueue p95 ms = {0:F6}",1000.0*samples[949]/System.Diagnostics.Stopwatch.Frequency);
   var lines=File.ReadAllLines(Directory.GetFiles(w.dir.Text).Single());
   for(int i=0;i<samples.Length;i++)
    if(!lines[i+1].StartsWith((i+1).ToString("000")+" |"))return 3;
   return 0;
  }
 }
 #endif
 static string config=Path.Combine(home,"settings");
 static EventWaitHandle wake;
 Engine e=new Engine();
 BlockingCollection<Action> q=new BlockingCollection<Action>(2048);
 Obs obs;
 int connectedPort;
 string connectedPassword;
 volatile string info="",alert="";
 volatile bool busy,quit;
 NotifyIcon tray=new NotifyIcon();
 ComboBox run=new ComboBox();
 TextBox dir=new TextBox(),pwd=new TextBox();
 NumericUpDown period=new NumericUpDown(),port=new NumericUpDown();
 Label display=new Label(),hint=new Label();
 string legacy="0,0,0,0,0";
 readonly CheckBox audio=new CheckBox{AutoSize=true,ForeColor=ink};
 string AudioPath {get{return Path.Combine(home,"sound");}}
 Button[] buttons=new Button[5];
 int[] codes=new int[5],ids=new int[5];
 int serial=100;

 void Add(Control c,int x,int y,int w,int h,string label){
  c.SetBounds(x,y,w,h); c.Text=label;Controls.Add(c);
 }
 void Push(Action a){if(!q.TryAdd(a))alert="队列已满，本次操作未执行";}
 void Work(){
  while(!e.Exit){
   Action a;
   try{
    if(q.TryTake(out a,e.Busy&&e.s.Dirty?50:500))a();
    e.Tick();
   }catch(Exception ex){e.Notice=ex.Message;}
   busy=e.Busy;
   var s=e.s;if(s!=null)visibleSession=s;
   long pos=e.Position(Session.Now);
   ready=pos>=0;ending=s!=null&&s.Ending;
   state=e.Auto?"OBS   /   "+e.Status:busy?"手动计时   /   记录中":"手动计时   /   待新建";
   timeText=pos<0?(e.Auto?"--:--:--":"00:00:00"):Session.Time(pos);
   summary=s==null?"0 条记录":s.Count+" 条记录    "+(s.Ending?"结束待保存":s.Dirty?"待保存":s.FileName==null?"等待打点":"已保存")+"\n最近打点   "+s.Last;
   info=(s==null?(e.History!=""?e.History:e.Auto?"录制开始后将自动新建记录":"点击「新建记录」从零开始计时"):(s.FileName??(s.Count==0?"首次打点后开始保存":"等待首次保存")))+"\n"+(s!=null&&s.Error!=""?s.Error:e.Notice);
  }
  quit=true;
 }
 void Configure(bool persist=true){
  bool auto=run.SelectedIndex==0;int p=(int)port.Value,sec=(int)period.Value;
  string folder=dir.Text,password=pwd.Text;
  Push(delegate{
   if(e.Busy){e.Notice="记录中不可更改设置";return;}
   e.Auto=auto;e.Dir=folder;e.Period=sec;e.Notice="";
   // Selecting a display mode must not discard an observed recording start.
   if(auto&&obs!=null&&p==connectedPort&&password==connectedPassword)return;
   if(obs!=null)obs.cancel.Cancel();
   obs=null;e.Event("idle",0,0,null);
   if(auto){
    connectedPort=p;connectedPassword=password;
    e.Status="连接中";
    Obs o=obs=new Obs();
    o.On=(state,pos,t,path)=>Push(delegate{if(o==obs){e.Event(state,pos,t,path);if(state=="offline"&&!ObsRunning())e.Status="等待 OBS 启动";}});
    Task.Run(()=>o.Run(p,password));
   }
  });
  if(persist)Persist();
 }
 bool Persist(){
  try{
   File.WriteAllLines(config,new[]{dir.Text,period.Value.ToString(),port.Value.ToString(),
    Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(pwd.Text),null,DataProtectionScope.CurrentUser)),
    legacy});return true;
  }catch(Exception ex){alert="配置未保存 "+ex.Message;return false;}
 }
 static readonly string[] names={"","新建记录","记录时间戳","保存记录","结束记录并重置"};
 static int[] Defaults(){return new[]{0,(int)(Keys.Alt|Keys.D1),(int)(Keys.Alt|Keys.D2),(int)(Keys.Alt|Keys.D3),(int)(Keys.Alt|Keys.D4)};}
 static string Caption(int code){
  if(Side(code))return code==5?"鼠标侧键 1":"鼠标侧键 2";
  if(code==0)return "未绑定";
  int k=code&65535;
  return ((code&(int)Keys.Control)!=0?"Ctrl+":"")+((code&(int)Keys.Alt)!=0?"Alt+":"")+((code&(int)Keys.Shift)!=0?"Shift+":"")+
   (k>=48&&k<=57?((char)k).ToString():new KeysConverter().ConvertToString((Keys)k));
 }
 int Register(int code){
  if(Side(code))return MouseInput(true)?-code:0;
  int mods=((code&(int)Keys.Control)!=0?2:0)|((code&(int)Keys.Shift)!=0?4:0)|((code&(int)Keys.Alt)!=0?1:0);
  return RegisterHotKey(Handle,++serial,mods|0x4000,code&65535)?serial:0;
 }
 string KeyPath {get{return Path.Combine(home,"shortcuts-v4");}}
 int[] desired=Defaults();
 string ClosePath {get{return Path.Combine(home,"close-action");}}
 string ReadClose(){
  try{
   if(File.Exists(ClosePath)){
    string value=File.ReadAllText(ClosePath).Trim();
    if(value=="hide"||value=="exit")return value;
   }
  }catch(Exception ex){alert="关闭偏好读取失败 "+ex.Message;}
  return "ask";
 }
 bool Remember(string value){
  try{File.WriteAllText(ClosePath,value);return true;}
  catch(Exception ex){alert="关闭偏好保存失败 "+ex.Message;return false;}
 }
 bool asking;
 void RequestClose(){
  if(asking||quit)return;
  asking=true;
  try{
   string choice=ReadClose();
   if(choice=="ask")choice=AskClose();
   if(choice=="hide")Hide();
   if(choice=="exit")Fire(5);
  }finally{asking=false;}
 }
 string AskClose(){
  using(var box=new Form{Text="VideoTimer  ·  关闭窗口",Font=Font,ClientSize=new Size(472,240),
   StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false}){
   Theme(box);
   var title=new Label{Text="关闭后，是否继续在后台运行？",Font=new Font(Font.FontFamily,13,FontStyle.Bold)};
   title.SetBounds(22,18,430,32);
   var note=new Label{ForeColor=muted,Text="仅关闭界面后，托盘、快捷键与自动保存继续工作。\n退出将先保存记录，OBS 录制不受影响。"};
   if(run.SelectedIndex==0&&busy)note.Text="仅关闭界面后，仍会跟随 OBS 录制和保存。\n现在退出只保留本地记录，OBS 会继续录制。";
   note.SetBounds(24,62,431,53);
   var remember=new CheckBox{Text="记住我的选择，下次不再询问",AutoSize=true};
   remember.Location=new Point(24,122);
   var hide=new Tile{Text="仅关闭界面",Accent=true};
   var exit=new Tile{Text="退出程序"};
   hide.SetBounds(24,171,205,45);exit.SetBounds(243,171,205,45);
   box.Controls.AddRange(new Control[]{title,note,remember,hide,exit});
   string result=null;
   Action<string> choose=v=>{
    if(remember.Checked&&!Remember(v)){MessageBox.Show(box,alert);return;}
    result=v;box.Close();
   };
   hide.Click+=delegate{choose("hide");};exit.Click+=delegate{choose("exit");};
   box.AcceptButton=hide;
   box.KeyPreview=true;box.KeyDown+=(s,k)=>{if(k.KeyCode==Keys.Escape)box.Close();};
   #if PREVIEW
   Preview(box,"close.png");
   #else
   box.ShowDialog(this);
   #endif
   return result;
  }
 }
 void AddClosePrefs(){
  var menu=new ToolStripMenuItem("关闭窗口时");
  string[] choices={"ask","hide","exit"};
  string[] labels={"每次询问","仅关闭界面","退出程序"};
  for(int j=0;j<choices.Length;j++){
   int i=j;
   menu.DropDownItems.Add(labels[i],null,delegate{Remember(choices[i]);});
  }
  menu.DropDownOpening+=delegate{
   string value=ReadClose();
   for(int i=0;i<choices.Length;i++)((ToolStripMenuItem)menu.DropDownItems[i]).Checked=value==choices[i];
  };
  tray.ContextMenuStrip.Items.Add(menu);
 }
 bool Allowed(int i){return run.SelectedIndex==1||i!=1&&i!=4;}
 void SyncKeys(){
  for(int i=1;i<=4;i++){
   if(!Allowed(i)){
    if(ids[i]>0)UnregisterHotKey(Handle,ids[i]);
    ids[i]=codes[i]=0;
   }else if(desired[i]!=0&&ids[i]==0){
    ids[i]=Register(desired[i]);
    if(ids[i]!=0)codes[i]=desired[i];else alert="部分按键已被占用，请在快捷键设置中修改。";
   }
  }
  RenderKeys();
 }
 void RenderKeys(){
  ResetInput();
  if(capture==null&&!codes.Any(Side))MouseInput(false);
  for(int i=1;i<=4;i++)
   buttons[i].Text=names[i]+"     "+(!Allowed(i)?"OBS 控制":ids[i]==0&&desired[i]!=0?Caption(desired[i])+" 不可用":Caption(codes[i]));
 }
 void LoadKeys(){
  try{
   if(File.Exists(KeyPath)){
    var data=File.ReadAllText(KeyPath).Split(',').Select(int.Parse).ToArray();
    if(data.Length!=5||data[0]!=0)throw new FormatException();
    desired=data;
   }
  }catch{alert="快捷键配置读取失败，使用默认值";}
  SyncKeys();
 }
 bool SaveKeys(int[] next,out string error){
  int[] reserved=new int[5];error="";
  try{
   for(int i=1;i<=4;i++){
    if(next[i]==0)continue;
    if(Array.IndexOf(next,next[i])!=i)throw new Exception("按键重复，请为每项选择不同的快捷键。");
    if(!Allowed(i))continue;
    int existing=Array.IndexOf(codes,next[i]);
    reserved[i]=existing>0?ids[existing]:Register(next[i]);
    if(reserved[i]==0)throw new Exception(Caption(next[i])+" 无法注册，请换一个按键。");
   }
   File.WriteAllText(KeyPath,String.Join(",",next));
  }catch(Exception ex){
   foreach(int id in reserved)if(id>0&&!ids.Contains(id))UnregisterHotKey(Handle,id);
   error=ex.Message;return false;
  }
  foreach(int id in ids)if(id>0&&!reserved.Contains(id))UnregisterHotKey(Handle,id);
  ids=reserved;codes=(int[])next.Clone();for(int i=1;i<=4;i++)if(ids[i]==0)codes[i]=0;desired=(int[])next.Clone();alert="";RenderKeys();return true;
 }
 class ShortcutBox:TextBox{
  public Action<Keys> SetShortcut;
  protected override void OnMouseDown(MouseEventArgs args){
   base.OnMouseDown(args);
   if(args.Button==MouseButtons.XButton1||args.Button==MouseButtons.XButton2){
    Focus();SetShortcut(args.Button==MouseButtons.XButton1?Keys.XButton1:Keys.XButton2);
   }
  }
  protected override bool ProcessCmdKey(ref Message msg,Keys key){
   if(key==Keys.Tab||key==(Keys.Shift|Keys.Tab)||key==Keys.Escape)return base.ProcessCmdKey(ref msg,key);
   var k=key&Keys.KeyCode;
   if(k!=Keys.ControlKey&&k!=Keys.ShiftKey&&k!=Keys.Menu&&k!=Keys.LWin&&k!=Keys.RWin)SetShortcut(key);
   return true;
  }
 }
 Action<int> capture;
 void EditKeys(){
  using(var panel=new Form{Text="VideoTimer  ·  快捷键设置",ClientSize=new Size(586,342),Font=Font,BackColor=Color.White,
   FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false}){
   Theme(panel);
   int[] next=(int[])desired.Clone();
   var boxes=new ShortcutBox[5];
   var note=new Label{Text="点输入框按键，或直接选择侧键 1 / 2。侧键仍会传给游戏。",ForeColor=mint};
   note.SetBounds(20,18,550,28);panel.Controls.Add(note);
   var error=new Label{ForeColor=Color.LightSalmon};error.SetBounds(20,235,425,44);panel.Controls.Add(error);
   for(int j=1;j<=4;j++){
    int i=j,y=51+45*(i-1);
    var label=new Label{Text=names[i]};label.SetBounds(20,y+5,155,28);panel.Controls.Add(label);
    var box=boxes[i]=new ShortcutBox{Text=Caption(next[i]),ReadOnly=true,BackColor=face,ForeColor=ink,ShortcutsEnabled=false};
    box.SetBounds(182,y,174,31);panel.Controls.Add(box);
    box.SetShortcut=k=>{next[i]=(int)k;box.Text=Caption(next[i]);error.Text="";};
    for(int n=0;n<2;n++){
     Keys side=n==0?Keys.XButton1:Keys.XButton2;
     var pick=new Tile{Text="侧键 "+(n+1),Enabled=Allowed(i)};
     pick.SetBounds(363+n*70,y-2,64,32);panel.Controls.Add(pick);
     pick.Click+=delegate{box.SetShortcut(side);};
    }
    var clear=new Tile{Text="清除"};clear.SetBounds(503,y-2,62,32);panel.Controls.Add(clear);
    box.Enabled=clear.Enabled=Allowed(i);if(!Allowed(i))box.Text="由 OBS 控制";
    clear.Click+=delegate{box.SetShortcut(Keys.None);};
   }
   var reset=new Tile{Text="恢复默认"};reset.SetBounds(20,283,110,36);panel.Controls.Add(reset);
   reset.Click+=delegate{var d=Defaults();for(int i=1;i<=4;i++)if(Allowed(i))boxes[i].SetShortcut((Keys)d[i]);};
   var save=new Tile{Accent=true,Text="保存并关闭"};save.SetBounds(428,283,137,36);panel.Controls.Add(save);
   save.Click+=delegate{string msg;if(SaveKeys(next,out msg))panel.Close();else error.Text=msg;};
   capture=code=>{for(int i=1;i<=4;i++)if(boxes[i].Focused)boxes[i].SetShortcut((Keys)code);};
   #if PREVIEW
   panel.CreateControl();Preview(panel,"shortcuts.png");
   #else
   if(!MouseInput(true))error.Text="鼠标侧键不可用";
   fallback.Stop();try{panel.ShowDialog(this);}finally{capture=null;ResetInput();if(!codes.Any(Side))MouseInput(false);}
   #endif
  }
 }
 // Poll only active bindings. Native messages remain the fast path for short taps.
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern int GetMessageTime();
 #if SMOKE
 static int[] simulated;
 #endif
 static bool Down(int key){
  #if SMOKE
  if(simulated!=null)return Array.IndexOf(simulated,key)>=0;
  #endif
  return GetAsyncKeyState(key)<0;
 }
 static int ModifiersNow(){
  return (Down(18)?(int)Keys.Alt:0)|(Down(16)?(int)Keys.Shift:0)|
         (Down(17)?(int)Keys.Control:0)|((Down(91)||Down(92))?1:0);
 }
 sealed class Press {
  bool held,waitingNative;
  int pollTime;
  public void Reset(bool down){held=down;waitingNative=false;}
  public bool Sample(bool down,bool matches,int now){
   bool rising=down&&!held;
   held=down;
   if(!rising||!matches)return false;
   waitingNative=true;pollTime=now;
   return true;
  }
  public bool Native(int stamp){
   // WM_HOTKEY and raw mouse down are already single-shot. A queued
   // message for a sampled edge predates the poll (allow one clock tick).
   bool duplicate=waitingNative&&unchecked(stamp-pollTime)<=16;
   waitingNative=false;
   if(!duplicate)held=true;
   return !duplicate;
  }
 }
 readonly Press[] presses={null,new Press(),new Press(),new Press(),new Press()};
 readonly System.Windows.Forms.Timer fallback=new System.Windows.Forms.Timer{Interval=16};
 void ResetInput(){
  fallback.Stop();
  bool any=false;
  for(int i=1;i<=4;i++){
   bool active=ids[i]!=0&&codes[i]!=0&&Allowed(i);
   presses[i].Reset(active&&Down(codes[i]&65535));
   any|=active;
  }
  if(any&&capture==null)fallback.Start();
 }
 void CheckBindings(object sender,EventArgs args){
  if(capture!=null)return;
  for(int i=1;i<=4;i++){
   int code=codes[i];
   if(code==0||ids[i]==0||!Allowed(i))continue;
   bool down=Down(code&65535);
   if(presses[i].Sample(down,down&&(Side(code)||ModifiersNow()==(code&~65535)),Environment.TickCount))Fire(i);
  }
 }
 void NativePress(int i){
  if(capture!=null){capture(codes[i]);return;}
  if(presses[i].Native(GetMessageTime()))Fire(i);
 }
 void Fire(int i){
  if(!Allowed(i))return;
  long t=Session.Now;var utc=DateTime.UtcNow;
  Push(()=>e.Action(i,t,utc));
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0xff&&mouseOn)RawMouse(m.LParam);
  if(m.Msg==0x312){
   int i=Array.IndexOf(ids,m.WParam.ToInt32());
   if(i>0&&codes[i]!=0)NativePress(i);
   return;
  }
  base.WndProc(ref m);
 }
 void ShowWindow(){Show();WindowState=FormWindowState.Normal;Activate();}
 static Color bg=Color.FromArgb(26,29,37),card=Color.FromArgb(37,42,53),face=Color.FromArgb(53,61,78),ink=Color.FromArgb(240,244,255),muted=Color.FromArgb(174,186,208),blue=Color.FromArgb(44,98,224),mint=Color.FromArgb(86,225,199);
 class Tile:Button{
  public bool Accent;
  public int Symbol;
  protected override void OnPaint(PaintEventArgs args){
   var g=args.Graphics;
   bool over=ClientRectangle.Contains(PointToClient(MousePosition));
   var fill=!Enabled?(bg.R>100?C("E1E6F0"):C("292F3D")):Accent?blue:face;
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.Clear(Parent.BackColor);
   using(var path=Round(ClientRectangle,Math.Max(6,Height/5)))
   using(var brush=new SolidBrush(over&&Enabled?ControlPaint.Light(fill,.12f):fill))g.FillPath(brush,path);
   var parts=Text.Split(new[]{"     "},StringSplitOptions.None);
   Color fg=Enabled?(Accent?Color.White:ink):(bg.R>100?C("66768C"):C("909CB3"));
   var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
   if(parts.Length==1)TextRenderer.DrawText(g,Text,Font,ClientRectangle,fg,flags|TextFormatFlags.HorizontalCenter);
   else{
    int width=Math.Min(Width/2,TextRenderer.MeasureText(parts[1],Font).Width+12);
    var badge=new Rectangle(Width-width-13,Height/4,width,Height/2);
    using(var brush=new SolidBrush(Color.FromArgb(54,0,0,0)))using(var curve=Round(badge,6))g.FillPath(brush,curve);
    DrawSymbol(g,Symbol,fg,Height);
    int left=Height*4/5;
    TextRenderer.DrawText(g,parts[0],Font,new Rectangle(left,0,badge.Left-left-2,Height),fg,flags);
    TextRenderer.DrawText(g,parts[1],Font,badge,fg,flags|TextFormatFlags.HorizontalCenter);
   }
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-4,-4),fg,fill);
  }
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 void Theme(Form f){
  f.AutoScaleDimensions=new SizeF(96,96);f.AutoScaleMode=AutoScaleMode.Dpi;
  f.BackColor=bg;f.ForeColor=ink;f.Icon=Icon;
  f.HandleCreated+=delegate{int on=light?0:1;try{DwmSetWindowAttribute(f.Handle,20,ref on,4);}catch(DllNotFoundException){}};
 }
 Button connect=new Tile();
 Label clock=new Label(),stats=new Label(),status=new Label(),description=new Label();
 volatile bool ready,ending;
 volatile string timeText="--:--:--",summary="",state="";
 void RefreshUI(){
  bool active=ready&&busy&&!ending;
  clock.Text=timeText;stats.Text=summary;Indicator();HistoryUI();
  display.Text=info;hint.Text=alert;
  run.Enabled=connect.Enabled=period.Enabled=!busy;
  buttons[1].Enabled=!ending&&Allowed(1);
  buttons[2].Enabled=active;
  buttons[3].Enabled=busy;buttons[4].Enabled=busy&&Allowed(4);
 }
 bool ConnectionDialog(){
  using(var dialog=new Form{Text="VideoTimer  ·  OBS 连接",Font=Font,ClientSize=new Size(476,365),FormBorderStyle=FormBorderStyle.FixedDialog,
   StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false}){
   Theme(dialog);
   Action<Control,int,int,int,int,string> add=(c,x,y,w,h,t)=>{c.SetBounds(x,y,w,h);c.Text=t;dialog.Controls.Add(c);};
   add(new Label{ForeColor=muted},24,23,120,24,"服务器端口");
   add(new Label{ForeColor=muted},163,23,265,24,"服务器密码");
   var p=new NumericUpDown{Minimum=1,Maximum=65535,Value=port.Value,BackColor=face,ForeColor=ink};
   var pass=new TextBox{UseSystemPasswordChar=true,BackColor=face,ForeColor=ink};
   add(p,24,52,119,30,port.Value.ToString());add(pass,163,52,288,30,pwd.Text);
   add(new Label{ForeColor=mint},24,108,360,25,"端口配置教程");
   add(new Label{BackColor=card,Padding=new Padding(12)},24,138,427,143,
    "1. 在 OBS 打开「工具」→「WebSocket 服务器设置」。\n\n2. 开启服务器并保留身份认证，查看端口（通常为 4455）。\n\n3. 点击「显示连接信息」，复制密码并确认 OBS 设置。\n\n4. 在上方填入端口和密码，保存后等待连接。");
   var cancel=new Tile{DialogResult=DialogResult.Cancel};add(cancel,212,303,93,38,"取消");
   var save=new Tile{Accent=true};add(save,317,303,134,38,"保存并连接");
   dialog.AcceptButton=save;dialog.CancelButton=cancel;
   save.Click+=delegate{
    decimal oldPort=port.Value;string oldPwd=pwd.Text;
    port.Value=p.Value;pwd.Text=pass.Text;
    if(!Persist()){port.Value=oldPort;pwd.Text=oldPwd;MessageBox.Show(dialog,alert);return;}
    alert="";dialog.DialogResult=DialogResult.OK;
   };
   #if SMOKE
   if(p.Value!=19467||pass.Text!="temporary-test"||!pass.UseSystemPasswordChar)throw new Exception("Incorrect port or password prefill");
   pass.Text="unsaved";p.Value=12345;return false;
   #elif PREVIEW
   Preview(dialog,"connection.png");return false;
   #else
   return dialog.ShowDialog(this)==DialogResult.OK;
   #endif
  }
 }
 MainWindow(){
  fallback.Tick+=CheckBindings;ReadPrefs();Palette();Text="VideoTimer    0.9.3";Font=new Font("Microsoft YaHei UI",10);
  ClientSize=new Size(600,487);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Theme(this);StartPosition=FormStartPosition.CenterScreen;
  run.DrawMode=DrawMode.OwnerDrawFixed;run.ItemHeight=25;
  run.DrawItem+=(sender,args)=>{
   if(args.Index<0)return;
   args.Graphics.FillRectangle((args.State&DrawItemState.Selected)!=0&&run.DroppedDown?Brushes.RoyalBlue:Brushes.Transparent,args.Bounds);
   if(!run.DroppedDown||(args.State&DrawItemState.Selected)==0)using(var brush=new SolidBrush(face))args.Graphics.FillRectangle(brush,args.Bounds);
   TextRenderer.DrawText(args.Graphics,run.Items[args.Index].ToString(),Font,args.Bounds,ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
  };
  Add(run,22,21,148,32,"");run.DropDownStyle=ComboBoxStyle.DropDownList;run.FlatStyle=FlatStyle.Flat;run.BackColor=face;run.ForeColor=ink;
  run.Items.AddRange(new[]{"OBS同步模式","手动计时模式"});run.SelectedIndex=0;
  description.TextAlign=ContentAlignment.MiddleLeft;description.ForeColor=muted;
  Add(description,177,18,112,33,"OBS时间轴");
  Add(connect,288,17,90,35,"端口配置");
  connect.Click+=delegate{if(ConnectionDialog())Configure(false);};
  var settings=new Tile();Add(settings,386,17,108,35,"快捷键设置");
  var prefsButton=new Tile();Add(prefsButton,502,17,76,35,"设置");prefsButton.Click+=delegate{Options();};
  settings.Click+=delegate{EditKeys();};
  var area=new Card{BackColor=card};Add(area,22,71,556,154,"");area.Resize+=delegate{area.Invalidate();};
  lightDot.SetBounds(21,19,13,13);area.Controls.Add(lightDot);status.SetBounds(42,14,493,23);area.Controls.Add(status);
  clock.Font=new Font("Consolas",35,FontStyle.Bold);clock.SetBounds(14,41,297,58);area.Controls.Add(clock);
  stats.SetBounds(313,44,224,53);stats.ForeColor=muted;stats.TextAlign=ContentAlignment.MiddleRight;area.Controls.Add(stats);
  display.SetBounds(20,105,518,44);display.ForeColor=muted;display.AutoEllipsis=true;area.Controls.Add(display);
  for(int i=1;i<=4;i++){
   int index=i;
   var b=buttons[i]=new Tile{Accent=i==2,Enabled=false,Symbol=i};
   Add(b,22+((i-1)%2)*284,242+((i-1)/2)*64,272,53,names[i]);
   b.Click+=delegate{Fire(index);};
  }
  dir.Text=Path.Combine(home,"Records");
  port.Maximum=65535;port.Minimum=1;port.Value=4455;
  Add(new Label{ForeColor=muted},22,387,109,26,"自动保存周期");
  period.Maximum=3600;period.Minimum=1;period.BackColor=face;period.ForeColor=ink;Add(period,131,383,66,30,"5");
  Add(new Label{ForeColor=muted},204,387,30,25,"秒");
  Add(audio,244,384,100,30,"按键音效");
  audio.Checked=true;
  try{if(File.Exists(AudioPath))audio.Checked=File.ReadAllText(AudioPath).Trim()!="off";}
  catch(Exception ex){alert="按键音效设置读取失败 "+ex.Message;}
  Chimes.Enabled=audio.Checked;
  audio.CheckedChanged+=delegate{
   Chimes.Enabled=audio.Checked;
   try{File.WriteAllText(AudioPath,audio.Checked?"on":"off");if(alert.StartsWith("按键音效设置"))alert="";}
   catch(Exception ex){alert="按键音效设置未保存 "+ex.Message;}
  };
  #if !SMOKE && !BENCH && !PREVIEW
  e.Sound=Chimes.Play;
  #endif
  Add(historyToggle,22,428,556,42,"＋  时间戳历史   0");historyToggle.Click+=delegate{ToggleHistory();};
  list.DrawMode=DrawMode.OwnerDrawFixed;
  list.DrawItem+=(o,a)=>{
   if(a.Index<0||a.Index>=list.Items.Count)return;
   bool selected=(a.State&DrawItemState.Selected)!=0;
   using(var b=new SolidBrush(selected?blue:card))a.Graphics.FillRectangle(b,a.Bounds);
   string[] cols=list.Items[a.Index].ToString().Split('|');
   for(int i=0;i<cols.Length;i++){
    int x=a.Bounds.Width*(i==0?3:i==1?19:48)/100;
    TextRenderer.DrawText(a.Graphics,cols[i].Trim(),list.Font,new Rectangle(x,a.Bounds.Top,a.Bounds.Width-x,a.Bounds.Height),selected?Color.White:i==1?mint:muted,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
   }
  };
  list.Font=new Font("Consolas",11);list.ItemHeight=list.Font.Height+10;list.IntegralHeight=false;list.Visible=false;
  Add(list,22,498,556,146,"");
  list.DoubleClick+=delegate{
   if(list.SelectedItem==null)return;
   var parts=list.SelectedItem.ToString().Split('|');
   if(parts.Length==3)try{Clipboard.SetText(parts[1].Trim());alert="已复制 "+parts[1].Trim();}catch{alert="剪贴板忙，请重试";}
  };
  Add(headers[0]=new Label{ForeColor=muted,Visible=false},38,474,76,24,"序号");
  Add(headers[1]=new Label{ForeColor=muted,Visible=false},127,474,133,24,"时间戳");
  Add(headers[2]=new Label{ForeColor=muted,Visible=false},288,474,117,24,"北京时间");
  Add(headers[3]=new Label{ForeColor=muted,Visible=false},452,474,124,24,"双击复制时间");
  Add(hint,338,376,240,48,"");hint.ForeColor=Color.LightSalmon;
  if(File.Exists(config))try{
   var a=File.ReadAllLines(config);dir.Text=a[0];period.Value=int.Parse(a[1]);port.Value=int.Parse(a[2]);
   pwd.Text=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(a[3]),null,DataProtectionScope.CurrentUser));
   legacy=a[4];
  }catch(Exception ex){alert=ex.Message;}
  if(rememberMode&&lastMode==1){run.SelectedIndex=1;connect.Visible=false;description.Text="从零开始计时";}
  PerformAutoScale();
  #if SMOKE || BENCH || PREVIEW
  RenderKeys();
  #else
  LoadKeys();
  #endif
  period.ValueChanged+=delegate{if(!busy)Configure();};
  run.SelectedIndexChanged+=delegate{
   bool auto=run.SelectedIndex==0;
   #if !SMOKE && !PREVIEW && !BENCH
   if(rememberMode)try{SavePrefs();}catch(Exception ex){alert=ex.Message;}
   #endif
   description.Text=auto?"OBS时间轴":"从零开始计时";
   connect.Visible=auto;
   #if PREVIEW || BENCH
   RenderKeys();
   #elif SMOKE
   if(Environment.GetEnvironmentVariable("MARKER_TEST_HOTKEY")=="1")SyncKeys();
   #else
   SyncKeys();
   #endif
   RefreshUI();
   if(auto&&Visible)ConnectionDialog();
   #if SMOKE
   if(!auto)Configure(false);
   #else
   Configure(false);
   #endif
  };
  tray.Icon=Icon;tray.Text=Text;tray.Visible=true;tray.DoubleClick+=delegate{ShowWindow();};
  tray.ContextMenuStrip=new ContextMenuStrip();tray.ContextMenuStrip.Items.Add("打开",null,delegate{ShowWindow();});
  var browse=tray.ContextMenuStrip.Items.Add("手动记录目录…",null,delegate{
   if(busy)return;
   using(var f=new FolderBrowserDialog{SelectedPath=dir.Text})if(f.ShowDialog()==DialogResult.OK){dir.Text=f.SelectedPath;Configure();}
  });
  tray.ContextMenuStrip.Opening+=delegate{browse.Enabled=!busy;};
  AddClosePrefs();
  tray.ContextMenuStrip.Items.Add("保存并退出",null,delegate{ShowWindow();Fire(5);});
  FormClosing+=(a,b)=>{if(!quit&&b.CloseReason==CloseReason.UserClosing){b.Cancel=true;if(!asking)BeginInvoke((Action)RequestClose);}};
  FormClosed+=delegate{fallback.Dispose();MouseInput(false);tray.Dispose();foreach(int id in ids)if(id>0)UnregisterHotKey(Handle,id);if(obs!=null)obs.cancel.Cancel();};
  var timer=new System.Windows.Forms.Timer{Interval=250};
  #if !PREVIEW
  timer.Tick+=delegate{
   if(quit){Close();return;}
   if(wake.WaitOne(0))ShowWindow();
   if(!Visible)return;
   RefreshUI();
  };
  timer.Start();Task.Run((Action)Work);
  #endif
  #if !SMOKE && !PREVIEW && !BENCH
  Shown+=delegate{if(startHidden)Hide();else if(run.SelectedIndex==0&&(!skipDialog||!File.Exists(config)))ConnectionDialog();Configure(false);};
  #endif
 }
 #if BENCH
 static void Benchmark(){
  home=Path.Combine(Path.GetTempPath(),"MarkerBench-"+Guid.NewGuid());
  Directory.CreateDirectory(home);config=Path.Combine(home,"settings");
  wake=new EventWaitHandle(false,EventResetMode.AutoReset);
  Application.EnableVisualStyles();
  using(var w=new MainWindow()){
   w.run.SelectedIndex=1;w.Fire(1);
   if(!SpinWait.SpinUntil(()=>w.busy,3000))throw new Exception("start failed");
   var process=System.Diagnostics.Process.GetCurrentProcess();
   var timer=new System.Windows.Forms.Timer{Interval=1000};
   var clock=System.Diagnostics.Stopwatch.StartNew();
   double baseline=0,begin=0,previous=0;
   int interruptions=0;
   Console.WriteLine("seconds,cpu_percent,working_set_bytes,processors");
   timer.Tick+=delegate{
    process.Refresh();
    double t=clock.Elapsed.TotalSeconds;
    double cpu=process.TotalProcessorTime.TotalSeconds;
    if(previous!=0&&t-previous>3){
     Console.Error.WriteLine("Sampling interrupted after {0:F3}s; gap {1:F3}s",previous-begin,t-previous);
     if(++interruptions>1){Environment.ExitCode=6;w.Fire(5);timer.Stop();Application.ExitThread();return;}
     begin=0;
    }
    previous=t;
    if(begin==0){
     if(t<10)return;
     baseline=cpu;begin=t;return;
    }
    int n=Environment.ProcessorCount;
    Console.WriteLine(String.Format(System.Globalization.CultureInfo.InvariantCulture,
     "{0:F3},{1:F5},{2},{3}",t-begin,100*(cpu-baseline)/(t-begin)/n,process.WorkingSet64,n));
    if(t-begin>=(Environment.GetEnvironmentVariable("MARKER_LONG_TEST")=="1"?14400:600)){
     w.Fire(5);timer.Stop();Application.ExitThread();
    }
   };
   timer.Start();Application.Run();
   SpinWait.SpinUntil(()=>w.quit,3000);w.tray.Dispose();
  }
 }
 #endif
 #if PREVIEW
 static void Preview(Form f,string path){
  f.ShowInTaskbar=false;f.Opacity=0;f.Show();f.Refresh();
  using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));bmp.Save(path);}
  f.Hide();
 }
 #endif
 [STAThread]static void Main(){
  #if PREVIEW
  Application.EnableVisualStyles();
  home=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());config=Path.Combine(home,"settings");
  wake=new EventWaitHandle(false,EventResetMode.AutoReset);
  using(var w=new MainWindow()){
   w.ids=new[]{0,1,2,3,4};w.codes=Defaults();w.RenderKeys();
   w.state="OBS   /   等待录制";w.summary="0 条记录";w.info="录制开始后将自动新建记录";w.RefreshUI();
   Preview(w,"main.png");
   w.busy=true;w.ready=true;w.state="OBS   /   录制中";w.timeText="00:13:45";
   w.summary="6 条记录    已保存\n最近打点   00:12:00";w.info="Demo\\LOL_20250101_180000_000_0.videotimer.tmp";w.RefreshUI();

   var demo=new Session(home,true,0,5);for(int i=0;i<6;i++)demo.Mark(20000+i*140000,new DateTime(2025,1,1,10,0,20).AddSeconds(i*140));
   w.visibleSession=demo;w.HistoryUI();Preview(w,"active.png");w.ToggleHistory();Preview(w,"history.png");w.light=true;w.Palette();w.RefreshUI();Preview(w,"light.png");w.ToggleHistory();w.light=false;w.Palette();w.Options();w.EditKeys();w.ConnectionDialog();w.AskClose();
   w.visibleSession=null;w.busy=false;w.ready=false;w.run.SelectedIndex=1;w.state="手动计时   /   待新建";w.timeText="00:00:00";w.summary="0 条记录";w.info="点击「新建记录」从零开始计时";w.RefreshUI();Preview(w,"manual.png");
   w.Scale(new SizeF(1.5f,1.5f));Preview(w,"scaled.png");w.tray.Dispose();
  }
  #else
  #if BENCH
  Benchmark();
  #elif SMOKE
  Environment.ExitCode=Smoke();
  return;
  #else
  if(RelaunchIfRequested())return;
  bool first;
  using(wake=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\LOLMarker03",out first)){
   if(!first){wake.Set();MessageBox.Show("打点工具已在运行。若要切换版本，请先从托盘保存并退出旧版。","VideoTimer");return;}
   Directory.CreateDirectory(home);Application.EnableVisualStyles();
   Application.Run(new MainWindow());
  }
  #endif
  #endif
 }
}

