using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Replay one identical, uninterrupted cursor flick at both speed settings.
class SpeedPreview {
    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        var area=new Rectangle(-5000,-5000,10000,10000);
        var renderer=new Sculpt();
        var names=Motion.SpeedNames;
        var actors=new Motion[names.Length];
        var back=new[]{Color.FromArgb(255,239,216),Color.FromArgb(228,235,247)};
        for(int j=0;j<actors.Length;j++)actors[j]=new Motion{Coat=Catalog.IdOf(Sculpt.FoxGirl),Speed=(FollowSpeed)j};
        using(var frame=new Bitmap(800,144*actors.Length,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(188,188,PixelFormat.Format32bppPArgb))
        using(var shadow=new SolidBrush(Color.FromArgb(38,94,46,33)))
        using(var ink=new SolidBrush(Color.FromArgb(57,36,38)))
        using(var font=new Font("Microsoft JhengHei UI",22,FontStyle.Bold,GraphicsUnit.Pixel)) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<108;i++) {
                int pointer=209+30*Math.Min(18,Math.Max(0,i-18));
                for(int j=0;j<actors.Length;j++) {
                    var m=actors[j];
                    int y=j*144+76;
                    m.Step(i/60.0,new Point(pointer,y),area,1,false,false,0);
                    if(i==0) {m.X=pointer-56;m.Y=y;m.Pose.yaw=Math.PI/2;}
                    if(i%2!=0)continue;
                    int x=(int)Math.Round(m.X);
                    g.SetClip(new Rectangle(0,j*144,800,144));
                    using(var brush=new SolidBrush(back[j]))g.FillRectangle(brush,0,j*144,800,144);
                    g.DrawString(names[j],font,ink,19,y-19);
                    g.FillEllipse(shadow,x-28,y+47,56,7);
                    renderer.Render(m.Pose,sprite,1);
                    g.DrawImageUnscaled(sprite,x-94,y-94);
                    g.FillEllipse(Brushes.White,pointer-7,y-7,14,14);
                    g.FillEllipse(ink,pointer-5,y-5,10,10);
                }
                if(i%2==0)frame.Save(Path.Combine(args[0],(i/2).ToString("000")+".png"),ImageFormat.Png);
            }
        }
    }
}
