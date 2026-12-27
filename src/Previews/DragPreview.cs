using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Use one continuous held button and feed the normal desktop motion controller.
class DragPreview {
    static Point Position(int i){
        double t=i/60.0;
        double u=t<1.3?t:t<1.62?1.3:t-.32;
        double a=2*Math.PI*u/4.0;
        return new Point((int)Math.Round(336+220*Math.Sin(a)),(int)Math.Round(192-98*Math.Cos(a)));
    }
    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        var m=new Motion{Coat=Catalog.IdOf(Sculpt.FoxGirl)};
        var r=new Sculpt();
        var field=new Rectangle(-1000,-1000,3000,3000);
        using(var frame=new Bitmap(672,384,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(228,228,PixelFormat.Format32bppPArgb))
        using(var ink=new SolidBrush(Color.FromArgb(31,29,48)))
        using(var grid=new SolidBrush(Color.FromArgb(222,210,187))) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(int i=-65;i<260;i++){
                Point mouse=Position(i);
                m.Step((i+65)/60.0,mouse,field,1.19,i>=-60,i==-60,0);
                if(i<0||i%2!=0)continue;
                g.Clear(Color.FromArgb(255,241,213));
                for(int x=12;x<672;x+=28)for(int y=10;y<384;y+=28)g.FillEllipse(grid,x,y,2,2);
                r.Render(m.Pose,sprite,1.19);
                g.DrawImageUnscaled(sprite,(int)Math.Round(m.X)-114,(int)Math.Round(m.Y)-114);
                g.FillEllipse(Brushes.White,mouse.X-7,mouse.Y-7,14,14);
                g.FillEllipse(ink,mouse.X-5,mouse.Y-5,10,10);
                frame.Save(Path.Combine(args[0],(i/2).ToString("000")+".png"),ImageFormat.Png);
            }
        }
    }
}
