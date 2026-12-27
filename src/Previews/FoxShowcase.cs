using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

class FoxShowcase {
    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        var r=new Sculpt();
        var gait=new Gait();
        using(var frame=new Bitmap(768,276,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(328,328,PixelFormat.Format32bppPArgb))
        using(var shadow=new SolidBrush(Color.FromArgb(39,94,46,33))) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var back=new Color[]{Color.FromArgb(252,240,216),Color.FromArgb(247,213,180),Color.FromArgb(226,228,199)};
            for(int i=0;i<120;i++) {
                double t=i/25.0,cycle=i/120.0;
                for(int j=0;j<3;j++){
                    using(var brush=new SolidBrush(back[j]))g.FillRectangle(brush,256*j,0,256,276);
                    var p=new Pose3D{time=t,coat=Catalog.IdOf(Sculpt.FoxGirl)};
                    int x=117+256*j,y=143;
                    if(j==0)p.yaw=-.29+.18*Math.Sin(cycle*2*Math.PI);
                    if(j==1){
                        p.action=ActionKind.Trot;p.yaw=-1.11;p.run=1;
                        double v=192.44333; // Twelve complete strides per loop.
                        p.speed=v/(v+360);
                        gait.Update(p,.04,.04*v*Math.Sin(p.yaw),.04*v*Math.Cos(p.yaw),0);
                    }
                    if(j==2) {p.yaw=2*Math.PI*cycle+Math.PI-.35;x+=12;}
                    g.FillEllipse(shadow,x-53,y+94,111,12);
                    r.Render(p,sprite,1.93);
                    g.DrawImageUnscaled(sprite,x-164,y-164);
                }
                frame.Save(Path.Combine(args[0],i.ToString("000")+".png"),ImageFormat.Png);
            }
        }
    }
}
