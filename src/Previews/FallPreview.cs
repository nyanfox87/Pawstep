using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Capture real spins and recoveries with a fixed camera on each character.
class FallPreview {
    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        var r=new Sculpt();
        var area=new Rectangle(-1800,-1800,3600,3600);
        var actors=new[]{new Motion{Coat=Catalog.IdOf(Sculpt.FoxGirl)},new Motion{Coat=args.Length>1?Int32.Parse(args[1]):Catalog.IdOf(Sculpt.Marmalade)}};
        int onset=-1;
        using(var frame=new Bitmap(600,312,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(388,388,PixelFormat.Format32bppPArgb))
        using(var shadow=new SolidBrush(Color.FromArgb(39,94,46,33))) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color[] back={Color.FromArgb(255,235,207),Color.FromArgb(225,234,215)};
            for(int i=0;i<360;i++) {
                double t=i/60.0;
                for(int j=0;j<2;j++) {
                    double a=j==0?t*Math.PI*2/.75:Math.PI-t*Math.PI*2/.75;
                    var pt=new Point((int)Math.Round(112*Math.Cos(a)),(int)Math.Round(112*Math.Sin(a)));
                    actors[j].Step(t,pt,area,.73,false,false,0);
                    if(onset<0&&actors[j].Pose.action==ActionKind.Dizzy)onset=i;
                }
                if(i<48||i%2!=0)continue;
                for(int j=0;j<2;j++){
                    var clip=new Rectangle(300*j,0,300,312);
                    g.SetClip(clip);
                    using(var brush=new SolidBrush(back[j]))g.FillRectangle(brush,clip);
                    var p=actors[j].Pose;
                    int x=150+300*j,y=161;
                    double u=p.action==ActionKind.Dizzy?p.progress:0;
                    float w=(float)(57+18*Math.Min(1,Math.Min(u*3.2,(1-u)*5)));
                    g.FillEllipse(shadow,x-w,y+(j==0?95:57),2*w,12);
                    r.Render(p,sprite,1.98);
                    g.DrawImageUnscaled(sprite,x-194,y-194);
                }
                frame.Save(Path.Combine(args[0],((i-48)/2).ToString("000")+".png"),ImageFormat.Png);
                if(i>=286)break;
            }
        }
        Console.WriteLine("Dizzy onset at frame "+(onset-48)/2.0);
    }
}
