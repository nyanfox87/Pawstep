using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Pawstep;

// Close-ups driven by the same click and inactivity timers as the desktop.
class ActionPreview {
    static readonly Color[] Paper={
        Color.FromArgb(255,232,203), Color.FromArgb(226,232,209),
        Color.FromArgb(255,239,208), Color.FromArgb(221,231,239)
    };

    static void Pointer(Graphics g,int x,int y,double age) {
        if(age>=0 && age<.44) {
            double u=age/.44;
            float radius=(float)(8+26*(1-(1-u)*(1-u)));
            using(var pen=new Pen(Color.FromArgb((int)(255*(1-u)),190,83,54),3))
                g.DrawEllipse(pen,x-radius,y-radius,2*radius,2*radius);
        }
        g.FillEllipse(Brushes.White,x-10,y-10,20,20);
        using(var ink=new SolidBrush(Color.FromArgb(31,29,48)))g.FillEllipse(ink,x-7,y-7,14,14);
    }

    static void Main(string[] args) {
        Directory.CreateDirectory(args[0]);
        bool front=args[1]=="Tail", click=args[1]=="Click", sleep=args[1]=="Sleep";
        if(!front&&!click&&!sleep)throw new ArgumentException("Unknown action");
        var models=front?new[]{Sculpt.FoxGirl,Sculpt.Midnight,Sculpt.Marmalade,Sculpt.Snow}:
                          new[]{Sculpt.FoxGirl,sleep?Sculpt.Midnight:Sculpt.Marmalade};
        var actors=Array.ConvertAll(models,model=>new Motion{Coat=Catalog.IdOf(model)});
        var field=new Rectangle(-1200,-900,2400,1800);
        Point mouse=Point.Empty;
        var renderer=new Sculpt();
        int w=front?240:300,h=front?258:312;
        const int extent=416;
        int length=front?84:click?78:120;
        for(int j=0;j<actors.Length;j++) {
            var m=actors[j];
            m.Step(0,mouse,field,.73,false,false,0);
            m.Pose.yaw=front?0:click?(j==0?.89:-.89):(j==0?-.3:.32);
        }
        using(var frame=new Bitmap(w*actors.Length,h,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var sprite=new Bitmap(extent,extent,PixelFormat.Format32bppPArgb))
        using(var shadow=new SolidBrush(Color.FromArgb(38,94,46,33))) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<length;i++) {
                g.ResetClip();
                g.Clear(Paper[0]);
                double t=i/30.0;
                for(int j=0;j<actors.Length;j++) {
                    int tap=12+j*5;
                    bool pressed=click&&(i==tap||i==tap+36);
                    bool wake=sleep&&i==104;
                    var m=actors[j];
                    m.Step((sleep?4.35:.04)+t,mouse,field,.73,false,pressed||wake,0);
                    var p=m.Pose;
                    if(front)p.time+=.48*j;
                    var panel=new Rectangle(w*j,0,w,h);
                    g.SetClip(panel);
                    using(var brush=new SolidBrush(Paper[j]))g.FillRectangle(brush,panel.Left-1,-1,panel.Width+2,h+2);
                    bool biped=models[j].Biped;
                    double scale=front?(biped?1.74:1.96):sleep?(biped?1.75:1.90):(biped?1.90:2.00);
                    int x=w*j+w/2+(click?(j==0?-34:34):front?-10:-13);
                    int ground=front?224:click?250:250;
                    int y=ground-(int)Math.Round((biped?51:41+9*p.nap)*scale);
                    float radius=(float)(scale*(biped?24:27)+p.nap*12);
                    g.FillEllipse(shadow,x-radius,ground-6,2*radius,12);
                    renderer.Render(p,sprite,scale);
                    g.DrawImageUnscaled(sprite,x-extent/2,y-extent/2);
                    if(click)Pointer(g,x+(j==0?75:-95),ground-(j==0?55:25),
                        (i-tap-(i>=tap+36?36:0))/30.0);
                }
                frame.Save(Path.Combine(args[0],i.ToString("000")+".png"),ImageFormat.Png);
            }
        }
    }
}
