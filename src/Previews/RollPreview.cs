using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Apply the same wheel events to two opposite headings through the live motion controller.
class RollPreview {
    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        int coat=args.Length>1?Int32.Parse(args[1]):Catalog.IdOf(Sculpt.FoxGirl);
        double yaw=args.Length>2?Double.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture):-.63;
        var r=new Sculpt();
        var field=new Rectangle(0,0,1600,900);
        var pos=new Point(700,450);
        var actors=new[]{new Motion{Coat=coat},new Motion{Coat=coat}};
        for(int j=0;j<2;j++){
            actors[j].Step(0,pos,field,.73,false,false,0);
            actors[j].Pose.yaw=j==0?yaw:Motion.Wrap(Math.PI-yaw);
        }
        using(var frame=new Bitmap(600,304,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(344,344,PixelFormat.Format32bppPArgb))
        using(var ink=new SolidBrush(Color.FromArgb(90,53,42)))
        using(var font=new Font("Microsoft JhengHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var shadow=new SolidBrush(Color.FromArgb(39,94,46,33))) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Color[] back={Color.FromArgb(255,232,203),Color.FromArgb(226,232,209)};
            for(int i=0;i<120;i++) {
                double t=i/40.0;
                int wheel=i<60?-1:1;
                for(int j=0;j<2;j++){
                    actors[j].Step(1+t,pos,field,.73,false,false,i%60==0?wheel:0);
                    var p=actors[j].Pose;
                    p.time=1.18+.27*Math.Sin(2*Math.PI*i/120);
                    var clip=new Rectangle(300*j,0,300,304);
                    g.SetClip(clip);
                    using(var brush=new SolidBrush(back[j]))g.FillRectangle(brush,clip);
                    string label=(j==0?"面向你　":"朝螢幕內　")+(wheel<0?"↓  ":"↑  ")+(p.rollDirection>0?"前滾翻":"後滾翻");
                    float x=150+300*j;
                    g.DrawString(label,font,ink,x-g.MeasureString(label,font).Width*.5f,14);
                    int y=171;
                    g.FillEllipse(shadow,x-55,y+(Catalog.All[coat].Biped?87:54),110,10);
                    r.Render(p,sprite,1.80);
                    g.DrawImageUnscaled(sprite,(int)x-172,y-172);
                }
                frame.Save(Path.Combine(args[0],i.ToString("000")+".png"),ImageFormat.Png);
            }
        }
    }
}
