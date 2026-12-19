using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class MakeIcon {
 static void Main(){
  int[] sizes={16,20,24,32,40,48,64,128,256};
  using(var w=new BinaryWriter(File.Create("VideoTimer.ico"))){
   w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
   int offset=6+16*sizes.Length;
   foreach(int n in sizes){
    using(var b=new Bitmap(n,n))
    using(var g=Graphics.FromImage(b))
    using(var stream=new MemoryStream()){
     g.SmoothingMode=SmoothingMode.AntiAlias;
     g.ScaleTransform(n/100f,n/100f);
     using(var path=new GraphicsPath()){
      for(int i=0;i<4;i++)path.AddArc(i==1||i==2?56:0,i>=2?56:0,44,44,180+i*90,90);
      path.CloseFigure();
      using(var bg=new LinearGradientBrush(new Point(0,0),new Point(85,95),Color.FromArgb(44,105,245),Color.FromArgb(34,46,138)))g.FillPath(bg,path);
     }
     using(var pen=new Pen(Color.White,7){StartCap=LineCap.Round,EndCap=LineCap.Round}){
      g.DrawArc(pen,13,12,67,67,82,274);
      g.DrawLine(pen,46,26,46,46);
      g.DrawLine(pen,46,46,57,52);
     }
     using(var pen=new Pen(Color.FromArgb(90,255,213),7){StartCap=LineCap.Round,EndCap=LineCap.Round}){
      g.DrawLine(pen,60,64,88,64);
      g.DrawLine(pen,54,79,82,79);
     }
     b.Save(stream,ImageFormat.Png);
     w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);
     w.Write((int)stream.Length);w.Write(offset);
     long pos=w.BaseStream.Position;w.BaseStream.Position=offset;w.Write(stream.ToArray());offset+=(int)stream.Length;w.BaseStream.Position=pos;
    }
   }
  }
 }
}
