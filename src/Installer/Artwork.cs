using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Pawstep;

// Draw the installer artwork from the project's own rigs at twice the display size.
class Artwork {
    static readonly Sculpt Renderer=new Sculpt();
    static void Actor(Graphics g,ModelSpec model,int x,int y,double scale,double yaw) {
        var p=new Pose3D{coat=Catalog.IdOf(model),yaw=yaw,time=1.45};
        int radius=(int)Math.Ceiling(90*scale);
        using(var image=new Bitmap(2*radius,2*radius,PixelFormat.Format32bppPArgb))
        using(var shade=new SolidBrush(Color.FromArgb(40,94,46,33))) {
            Renderer.Render(p,image,scale);
            int w=(int)(29*scale), h=(int)((model.Biped?50:40)*scale);
            g.FillEllipse(shade,x-w,y+h-5,w*2,11);
            g.DrawImageUnscaled(image,x-radius,y-radius);
        }
    }
    static void Spark(Graphics g,Brush brush,int x,int y,int r) {
        g.FillPolygon(brush,new[]{new Point(x,y-r),new Point(x+3,y-3),new Point(x+r,y),
            new Point(x+3,y+3),new Point(x,y+r),new Point(x-3,y+3),new Point(x-r,y),new Point(x-3,y-3)});
    }
    static void Main() {
        using(var panel=new Bitmap(328,628,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(panel))
        using(var name=new Font("Georgia",54,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var dark=new SolidBrush(Color.FromArgb(65,37,43)))
        using(var light=new SolidBrush(Color.FromArgb(255,245,222)))
        using(var moss=new SolidBrush(Color.FromArgb(219,229,206)))
        using(var apricot=new SolidBrush(Color.FromArgb(233,132,83))) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(255,224,186));
            g.FillEllipse(light,-220,-180,700,630);
            g.FillEllipse(moss,-165,491,840,385);
            g.DrawString("Pawstep",name,dark,(328-g.MeasureString("Pawstep",name).Width)*.5f,52);
            Spark(g,apricot,248,177,14);
            Spark(g,apricot,60,264,11);
            Spark(g,light,290,455,13);
            using(var path=new Pen(Color.FromArgb(212,148,101),4)) {
                path.DashStyle=DashStyle.Dot;
                path.DashCap=DashCap.Round;
                g.DrawBezier(path,330,314,257,409,120,345,51,449);
            }
            Actor(g,Sculpt.FoxGirl,155,266,2.24,-.37);
            Actor(g,Sculpt.Midnight,160,498,2.23,-.72);
            g.FillEllipse(Brushes.White,36,434,30,30);
            g.FillEllipse(dark,41,439,20,20);
            panel.Save("build/Wizard.bmp",ImageFormat.Bmp);
        }
    }
}
