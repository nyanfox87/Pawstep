using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Use actual recovery motion, with a close view of the last strides and stop.
class BrakePreview {
    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        int cat=args.Length>1?int.Parse(args[1]):Catalog.IdOf(Sculpt.Marmalade);
        var r=new Sculpt();
        var area=new Rectangle(-5000,-5000,10000,10000);
        var actors=new[]{new Motion{Coat=Catalog.IdOf(Sculpt.FoxGirl)},new Motion{Coat=cat}};
        var target=new Point[2];
        double start=-1;
        const double scale=1.53;
        using(var frame=new Bitmap(620,392,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(300,300,PixelFormat.Format32bppPArgb))
        using(var shadow=new SolidBrush(Color.FromArgb(40,94,46,33)))
        using(var dot=new SolidBrush(Color.FromArgb(31,29,48))) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color[] back={Color.FromArgb(255,235,207),Color.FromArgb(225,234,215)};
            int n=0;
            for(int i=0;i<660;i++) {
                double t=i/60.0;
                for(int j=0;j<2;j++) {
                    double a=t*Math.PI*2/.75;
                    Point pt=start<0?new Point((int)Math.Round(215*Math.Cos(a)),(int)Math.Round(215*Math.Sin(a))):target[j];
                    actors[j].Step(t,pt,area,scale,false,false,0);
                }
                if(start<0&&actors[0].Pose.action==ActionKind.Dizzy) {
                    start=t;
                    for(int j=0;j<2;j++)target[j]=new Point((int)Math.Round(actors[j].X+scale*1540),(int)Math.Round(actors[j].Y));
                }
                if(start<0||i%2!=0)continue;
                var fox=actors[0];
                if(target[0].X-fox.X>671)continue;
                if(n>=55)break;
                for(int j=0;j<2;j++) {
                    var m=actors[j];
                    g.SetClip(new Rectangle(0,j*196,620,196));
                    using(var brush=new SolidBrush(back[j]))g.FillRectangle(brush,0,196*j,620,196);
                    int x=553+(int)Math.Round(m.X-target[j].X);
                    int y=j==0?105:312;
                    g.FillEllipse(shadow,x-48,y+(j==0?73:43),96,10);
                    r.Render(m.Pose,sprite,scale);
                    g.DrawImageUnscaled(sprite,x-150,y-150);
                    g.FillEllipse(Brushes.White,545,y-8,16,16);
                    g.FillEllipse(dot,548,y-5,10,10);
                }
                if(n<29)Console.WriteLine("{0} {1} phase={2:F2} remaining={3:F1}",n,fox.Pose.action,fox.Pose.progress,(target[0].X-fox.X)/scale-56);
                frame.Save(Path.Combine(args[0],n.ToString("000")+".png"),ImageFormat.Png);
                n++;
            }
            if(n!=55)throw new Exception("Preview never completed");
        }
    }
}
