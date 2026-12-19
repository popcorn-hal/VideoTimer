using System;
using System.IO;
using System.Runtime.InteropServices;

enum Cue { Start, Mark, End }
static class Chimes {
 const int Rate=44100;
 [DllImport("winmm.dll",EntryPoint="PlaySoundW")]
 static extern bool PlaySound(IntPtr wave,IntPtr module,uint flags);
 static readonly object gate=new object();
 static GCHandle[] waves;
 static bool enabled=true;
 public static bool Enabled {
  get {lock(gate)return enabled;}
  set {lock(gate){
   enabled=value;
   if(!enabled&&waves!=null)PlaySound(IntPtr.Zero,IntPtr.Zero,0);
  }}
 }
 public static void Play(Cue cue){
  lock(gate){
   if(!enabled)return;
   if(waves==null){
    // Async playback requires the buffers to remain pinned until playback stops.
    var data=new GCHandle[3];
    for(int i=0;i<data.Length;i++)data[i]=GCHandle.Alloc(Render((Cue)i),GCHandleType.Pinned);
    waves=data;
   }
   // SND_MEMORY | SND_NODEFAULT | SND_ASYNC
   if(!PlaySound(waves[(int)cue].AddrOfPinnedObject(),IntPtr.Zero,7))
    throw new IOException("提示音播放失败，请检查默认音频设备");
  }
 }
 public static byte[] Render(Cue cue){
  double[] tones=cue==Cue.Start?new[]{392.0,523.25}:cue==Cue.Mark?new[]{587.33}:new[]{293.66,220.0,196.0};
  double spacing=cue==Cue.Start?.085:.139;
  double duration=cue==Cue.Mark?.145:cue==Cue.Start?.205:.30;
  int count=(int)(Rate*(duration+spacing*(tones.Length-1)));
  using(var stream=new MemoryStream())
  using(var w=new BinaryWriter(stream)){
   w.Write(0x46464952);w.Write(36+2*count);w.Write(0x45564157);
   w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);
   w.Write(Rate);w.Write(2*Rate);w.Write((short)2);w.Write((short)16);
   w.Write(0x61746164);w.Write(2*count);
   for(int i=0;i<count;i++){
    double y=0;
    for(int j=0;j<tones.Length;j++){
     double t=(double)i/Rate-spacing*j;
     if(t<0||t>=duration)continue;
     double x=2*Math.PI*tones[j]*t;
     double attack=Math.Min(1,t/(cue==Cue.Mark?.007:.013));
     double fade=Math.Min(1,(duration-t)/.045);
     double env=Math.Pow(Math.Sin(attack*Math.PI/2)*Math.Sin(fade*Math.PI/2),2)*Math.Exp(-3*t/duration);
     y+=env*(Math.Sin(x)+.15*Math.Sin(2*x)*Math.Exp(-20*t)+.045*Math.Sin(3*x));
    }
    w.Write((short)(y*32767*(cue==Cue.Mark?.102:.118)));
   }
   return stream.ToArray();
  }
 }
}
