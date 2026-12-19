using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using System.Diagnostics;

partial class MainWindow {
 const string runPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
 string prefs {get{return Path.Combine(home,"preferences-v9");}}
 bool light,startHidden,rememberMode,skipDialog,autoRun;
 int lastMode;
 void ReadPrefs(){
  try{
   if(File.Exists(prefs)){
    var a=File.ReadAllLines(prefs);
    light=a[0]=="1";startHidden=a[1]=="1";rememberMode=a[2]=="1";skipDialog=a[3]=="1";lastMode=a[4]=="1"?1:0;
   }
   #if !PREVIEW && !SMOKE && !BENCH
   using(var k=Registry.CurrentUser.OpenSubKey(runPath))autoRun=k!=null&&k.GetValue("VideoTimer")!=null;
   #endif
  }catch(Exception ex){alert=ex.Message;}
 }
 void SavePrefs(){
  File.WriteAllLines(prefs,new[]{light,startHidden,rememberMode,skipDialog,run.SelectedIndex==1}.Select(v=>v?"1":"0"));
 }
 void Startup(bool enabled){
  using(var k=Registry.CurrentUser.CreateSubKey(runPath)){
   if(enabled)k.SetValue("VideoTimer","\""+Application.ExecutablePath+"\"");
   else k.DeleteValue("VideoTimer",false);
  }
  autoRun=enabled;
 }
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 void Palette(){
  bg=C(light?"EFF2F8":"161922");card=C(light?"FFFFFF":"222837");face=C(light?"DDE4F1":"30384B");
  ink=C(light?"172237":"EDF2FF");muted=C(light?"475974":"ADBAD2");mint=C(light?"11685F":"61DECA");blue=C("3465DD");
  BackColor=bg;ForeColor=ink;
  foreach(Control c in Controls){
   if(c is Panel)c.BackColor=card;
   if(c==period||c==run){c.ForeColor=ink;c.BackColor=face;}
   if(c is Label||c==audio)c.ForeColor=muted;
  }
  hint.ForeColor=light?Color.Firebrick:Color.LightSalmon;
  stats.ForeColor=display.ForeColor=muted;clock.ForeColor=ink;
  list.ForeColor=ink;list.BackColor=card;
  if(IsHandleCreated){int on=light?0:1;DwmSetWindowAttribute(Handle,20,ref on,4);}
  Invalidate(true);
 }
 static string AdminFlag {get{return Path.Combine(home,"admin-start");}}
 static bool RelaunchIfRequested(){
  if(!File.Exists(AdminFlag))return false;
  try{
   using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent()){
    if(new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))return false;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--admin-requested")>=0)return false;
   using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--admin-requested"){UseShellExecute=true,Verb="runas",WorkingDirectory=Application.StartupPath})){
    return child!=null;
   }
  }catch(Exception ex){
   MessageBox.Show("本次使用普通权限启动。游戏内快捷键可能受限。\n"+ex.Message,"VideoTimer");
   return false;
  }
 }
 void Options(){
  using(var f=new Form{Text="VideoTimer   /   偏好设置",Font=Font,ClientSize=new Size(466,430),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
   Theme(f);
   string[] labels={"浅色主题（取消勾选使用深色）","登录 Windows 时启动 VideoTimer","启动后隐藏到系统托盘","记住上次使用的模式","已保存配置时，启动跳过 OBS 端口弹窗","以管理员身份启动（游戏快捷键兼容，下次启动生效）"};
   bool[] values={light,autoRun,startHidden,rememberMode,skipDialog,File.Exists(AdminFlag)};
   CheckBox[] boxes=new CheckBox[values.Length];
   for(int i=0;i<values.Length;i++){
    var b=boxes[i]=new CheckBox{Text=labels[i],Checked=values[i]};
    b.SetBounds(24,16+i*43,418,35);f.Controls.Add(b);
   }
   var note=new Label{Text="管理员模式启动时可能需要 Windows 确认，登录自启也一样。取消后以普通权限运行。",ForeColor=muted};
   note.SetBounds(24,285,418,64);f.Controls.Add(note);
   var save=new Tile{Accent=true,Text="保存设置"};save.SetBounds(297,360,143,44);f.Controls.Add(save);
   save.Click+=delegate{
    try{
     if(boxes[1].Checked!=autoRun)Startup(boxes[1].Checked);
     light=boxes[0].Checked;startHidden=boxes[2].Checked;rememberMode=boxes[3].Checked;skipDialog=boxes[4].Checked;
     if(boxes[5].Checked)File.WriteAllText(AdminFlag,"1");else if(File.Exists(AdminFlag))File.Delete(AdminFlag);
     SavePrefs();Palette();RefreshUI();f.Close();
    }catch(Exception ex){MessageBox.Show(f,ex.Message);}
   };
   #if PREVIEW
   Preview(f,"settings.png");
   #else
   f.ShowDialog(this);
   #endif
  }
 }
 static bool Side(int k){return k==5||k==6;}
 [StructLayout(LayoutKind.Sequential)]struct Device{public ushort page,usage;public uint flags;public IntPtr target;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterRawInputDevices(Device[] d,uint count,uint size);
 [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr input,uint command,IntPtr data,ref uint size,uint header);
 bool mouseOn;
 bool MouseInput(bool enable){
  if(enable==mouseOn)return true;
  var d=new Device{page=1,usage=2,flags=enable?256u:1u,target=enable?Handle:IntPtr.Zero};
  if(!RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(typeof(Device))))return false;
  mouseOn=enable;return true;
 }
 readonly byte[] mouseData=new byte[96];
 void RawMouse(IntPtr handle){
  int header=8+IntPtr.Size*2;
  uint size=(uint)mouseData.Length;
  var pin=GCHandle.Alloc(mouseData,GCHandleType.Pinned);
  try{
   uint bytes=GetRawInputData(handle,0x10000003,pin.AddrOfPinnedObject(),ref size,(uint)header);
   ParseMouse(mouseData,bytes,header);
  }finally{pin.Free();}
 }
 void ParseMouse(byte[] data,uint bytes,int header){
  // pcbSize is buffer capacity on input. The return value is the byte count.
  if(bytes>data.Length||bytes<header+6||BitConverter.ToInt32(data,0)!=0)return;
  int flags=BitConverter.ToUInt16(data,header+4);
  if((flags&320)!=0)DispatchSide(flags);
 }
 void DispatchSide(int flags){
  foreach(int key in new[]{5,6}){
   if((flags&(key==5?64:256))==0)continue;
   if(capture!=null)capture(key);
   else{int i=Array.IndexOf(codes,key);if(i>0)NativePress(i);}
  }
 }
 static bool ObsRunning(){
  foreach(string name in new[]{"obs64","obs32"}){
   var procs=Process.GetProcessesByName(name);foreach(var p in procs)p.Dispose();if(procs.Length>0)return true;
  }
  return false;
 }
 static GraphicsPath Round(Rectangle r,int radius){
  int d=Math.Max(2,Math.Min(Math.Min(r.Width,r.Height),2*radius));
  var p=new GraphicsPath();
  p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void DrawSymbol(Graphics g,int id,Color color,int h){
  var save=g.Save();
  float k=h/54f;
  g.TranslateTransform(15*k,17*k);g.ScaleTransform(k,k);
  using(var p=new Pen(color,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
   if(id==1){g.DrawLine(p,10,3,10,17);g.DrawLine(p,3,10,17,10);}
   if(id==2){g.DrawEllipse(p,2,2,16,16);g.DrawLine(p,10,5,10,10);g.DrawLine(p,10,10,14,12);}
   if(id==3){g.DrawLine(p,10,2,10,13);g.DrawLines(p,new[]{new Point(5,8),new Point(10,13),new Point(15,8)});g.DrawLines(p,new[]{new Point(2,14),new Point(2,18),new Point(18,18),new Point(18,14)});}
   if(id==4){g.DrawArc(p,2,2,16,16,-135,295);g.DrawLines(p,new[]{new Point(5,0),new Point(4,5),new Point(9,5)});g.DrawRectangle(p,8,8,4,4);}
  }
  g.Restore(save);
 }
 class Card:Panel{
  protected override void OnPaintBackground(PaintEventArgs e){
   e.Graphics.Clear(bg);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=Round(ClientRectangle,Width/36))using(var b=new SolidBrush(card))e.Graphics.FillPath(b,path);
  }
  protected override void OnResize(EventArgs e){
   base.OnResize(e);if(Width<10||Height<10)return;
   using(var path=Round(ClientRectangle,Width/36)){var old=Region;Region=new Region(path);if(old!=null)old.Dispose();}
  }
 }
 class Lamp:Control{
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var b=new SolidBrush(ForeColor))e.Graphics.FillEllipse(b,1,1,Width-2,Height-2);
  }
 }
 Lamp lightDot=new Lamp();
 Label[] headers=new Label[4];
 Tile historyToggle=new Tile();
 ListBox list=new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false};
 bool expanded;
 volatile Session visibleSession;
 Session shown;
 int shownCount;
 void ToggleHistory(){
  expanded=!expanded;
  int change=list.Height+historyToggle.Height;
  if(expanded){
   int fit=Screen.FromControl(this).WorkingArea.Height-Height-historyToggle.Height;
   list.Height=Math.Min(historyToggle.Height*4,Math.Max(historyToggle.Height,fit));change=list.Height+historyToggle.Height;
  }
  ClientSize=new Size(ClientSize.Width,ClientSize.Height+(expanded?change:-change));
  foreach(var label in headers)label.Visible=expanded;
  list.Visible=expanded;
  if(expanded&&Bottom>Screen.FromControl(this).WorkingArea.Bottom)Top=Math.Max(0,Screen.FromControl(this).WorkingArea.Bottom-Height);
  HistoryUI();
 }
 void HistoryUI(){
  var s=visibleSession;
  int count=s==null?0:s.LogCount;
  string title=(expanded?"−  收起记录":"＋  时间戳历史")+"   "+count;
  if(historyToggle.Text!=title)historyToggle.Text=title;
  if(s==null&&expanded&&list.Items.Count==0)list.Items.Add("   本次还没有时间戳");
  if(!expanded||s==null||(s==shown&&shownCount==count))return;
  string[] rows=s.Rows();
  list.BeginUpdate();list.Items.Clear();list.Items.AddRange(rows);
  if(rows.Length==0)list.Items.Add("   本次还没有时间戳");
  list.EndUpdate();shown=s;shownCount=count;
 }
 void Indicator(){
  var color=muted;string text=state;
  if(state.StartsWith("OBS")){
   string raw=state.Substring(state.IndexOf('/')+1).Trim();
   if(raw=="等待录制"){color=C("39CA89");text="OBS 已连接，等待录制";}
   else if(raw.StartsWith("录制中")){color=C("FF5469");text="OBS "+raw;}
   else if(raw=="已暂停"){color=C("F4CC50");text="OBS 已暂停";}
   else if(raw=="等待 OBS 启动"){color=light?Color.SlateGray:Color.WhiteSmoke;text=raw;}
   else if(raw.StartsWith("连接失败")){color=C("FF983C");text="正在重连 · "+raw.Substring(4).Trim(' ','·');}
   else text="OBS "+raw;
  }else if(ready&&busy)color=C("FF5469");
  status.Text=text;status.ForeColor=ink;lightDot.ForeColor=color;
 }
}
