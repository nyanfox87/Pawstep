using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Captures the same motion controller and renderer used by the desktop layer.
class Preview3D {
    static int Round(double x){return (int)Math.Round(x);}
    static Point Position(int i){
        double t=i/60.0;
        if(t<.78)return new Point(129,204);
        t-=.78;
        if(t<1.7)return new Point(Round(129+100*t+142.2*t*t),204);
        if(t<4.6){
            double a=(t-1.7)*Math.PI/1.45;
            return new Point(Round(710-478*(.5-.5*Math.Cos(a))),Round(204+94*Math.Sin(a)));
        }
        if(t<6.85){
            double a=(t-4.6)*Math.PI*2/.75;
            return new Point(Round(600+110*Math.Cos(a)),Round(204+93*Math.Sin(a)));
        }
        if(t<7.2)return new Point(710,204);
        return new Point(Round(710-581*.5*(1-Math.Cos(Math.PI*Math.Min(1,(t-7.2)/.85)))),204);
    }
    public static void Main(string[] args) {
        var m=new Motion{Coat=Catalog.IdOf(Sculpt.FoxGirl)};
        var r=new Sculpt();
        var area=new Rectangle(-600,-600,2200,2000);
        Directory.CreateDirectory(args[0]);
        using(var background=new Bitmap(856,408))
        using(var g=Graphics.FromImage(background))
        using(var sprite=new Bitmap(214,214,PixelFormat.Format32bppPArgb))
        using(var b=new SolidBrush(Color.FromArgb(222,210,187)))
        using(var ink=new SolidBrush(Color.FromArgb(31,29,48))){
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(int i=0;i<776;i++) {
                Point mouse=Position(i);
                m.Step(i/60.0,mouse,area,1.12,false,i==21,0);
                if(i%2!=0)continue;
                g.Clear(Color.FromArgb(255,241,213));
                for(int x=8;x<856;x+=28)for(int y=7;y<408;y+=28)g.FillEllipse(b,x,y,2,2);
                r.Render(m.Pose,sprite,1.12);
                g.DrawImageUnscaled(sprite,Round(m.X)-107,Round(m.Y)-107);
                g.FillEllipse(Brushes.White,mouse.X-7,mouse.Y-7,14,14);
                g.FillEllipse(ink,mouse.X-5,mouse.Y-5,10,10);
                background.Save(Path.Combine(args[0],(i/2).ToString("000")+".png"),ImageFormat.Png);
            }
        }
    }
}
