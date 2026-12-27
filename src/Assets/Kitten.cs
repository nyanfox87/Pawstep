using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Pawstep {


internal struct Frame {
    public ActionKind action;
    public double time, stride, progress, gaze, lookY;
    public int coat;
    public bool right;
}

// Vector art in local coordinates. The ground is y = 90, the nose faces left.
// Separate outlines and fills preserve a single sticker edge around moving parts.
internal sealed class Kitten {
    readonly Graphics g;
    readonly Frame f;
    int pass;
    readonly Color rim = C("FFFCF4"), ink = C("171626"), sock = C("FFF2D8");
    readonly Color gold = C("FFC94F"), salmon = C("FF928C");
    readonly Color fur, shade, light, stripe, line, eye;
    readonly bool dark;
    static Color C(int rgb) { return Color.FromArgb(rgb | unchecked((int)0xff000000)); }
    static Color C(string rgb) { return Color.FromArgb(Convert.ToInt32(rgb,16) | unchecked((int)0xff000000)); }
    static float Sin(double x) { return (float)Math.Sin(x); }
    static float Cos(double x) { return (float)Math.Cos(x); }

    Kitten(Graphics graph, Frame frame) {
        g = graph;
        f = frame;
        var model = Catalog.All[f.coat];
        dark = model.Crescent;
        var c = model.CursorColors;
        fur = C(c[0]);
        shade = C(c[1]);
        light = C(c[2]);
        stripe = C(c[3]);
        line = C(c[4]);
        eye = C(c[5]);
    }

    static GraphicsPath Curve(params float[] v) {
        GraphicsPath p = new GraphicsPath();
        for(int i=0;i+7<v.Length;i+=6)
            p.AddBezier(v[i],v[i+1],v[i+2],v[i+3],v[i+4],v[i+5],v[i+6],v[i+7]);
        return p;
    }
    static Pen Round(Color c, float w) {
        Pen p = new Pen(c,w);
        p.StartCap = p.EndCap = LineCap.Round;
        p.LineJoin = LineJoin.Round;
        return p;
    }
    void Line(Color c, float w, params float[] xy) {
        using(Pen p = Round(c,w)) g.DrawLines(p,Pairs(xy));
    }
    static PointF[] Pairs(float[] xy) {
        var points = new PointF[xy.Length/2];
        for(int i=0;i<points.Length;i++) points[i]=new PointF(xy[i*2],xy[i*2+1]);
        return points;
    }
    void Stroke(Color c, float w, params float[] points) {
        using(var path=Curve(points)) using(Pen p=Round(c,w)) g.DrawPath(p,path);
    }
    void Fill(Color c, params float[] points) {
        using(var path=Curve(points)) using(var b=new SolidBrush(c)) g.FillPath(b,path);
    }
    void Oval(Color c, float x, float y, float rx, float ry) {
        using(var b=new SolidBrush(c)) g.FillEllipse(b,x-rx,y-ry,2*rx,2*ry);
    }
    void Solid(GraphicsPath p, Color c, float border) {
        p.CloseFigure();
        Color color = pass==0 ? rim : pass==1 ? line : c;
        using(var b=new SolidBrush(color)) g.FillPath(b,p);
        if(pass<2 || border>0)
            using(var pen=Round(pass==0 ? rim : line,pass==0?10f:pass==1?4f:border)) g.DrawPath(pen,p);
    }
    void Blob(Color c, float x, float y, float rx, float ry, float border) {
        using(var p=new GraphicsPath()) {
            p.AddEllipse(x-rx,y-ry,2*rx,2*ry);
            Solid(p,c,border);
        }
    }
    void Limb(Color c, float w, params float[] points) {
        if(pass==0) Stroke(rim,w+10,points);
        else if(pass==1) Stroke(line,w+4,points);
        else Stroke(c,w,points);
    }
    void Star(float x, float y, float r, Color color) {
        var pts=Pairs(new[]{x,y-r,x+.31f*r,y-.31f*r,x+r,y,x+.31f*r,y+.31f*r,x,y+r,
                        x-.31f*r,y+.31f*r,x-r,y,x-.31f*r,y-.31f*r});
        using(var pen=Round(rim,3.5f)) g.DrawPolygon(pen,pts);
        using(var b=new SolidBrush(color)) g.FillPolygon(b,pts);
    }

    void Head(float x,float y,float rotation,float scale, float closed, bool dizzy, bool excited) {
        var state = g.Save();
        g.TranslateTransform(x,y);
        g.RotateTransform(rotation);
        g.ScaleTransform(scale,scale);
        // Rounded triangular ears and soft cheek tufts.
        using(var p=Curve(-28,-5, -29,-14,-27,-28,-24,-29,
              -21,-30,-13,-24,-9,-20, -3,-21,3,-21,9,-20,
               15,-25,22,-31,25,-29, 28,-28,29,-13,28,-6,
               36,13,22,23,1,23, -22,23,-35,15,-28,-5)) Solid(p,fur,2.25f);
        if(pass==2) {
            Fill(shade,-29,3, -23,20,15,24,29,3, 29,28,-29,29,-29,3);
            Fill(light,-15,-16,-12,-20,4,-21,10,-17, 4,-18,-5,-17,-15,-16);
            Fill(salmon,-24,-12, -24,-16,-24,-22,-22,-23,
                 -21,-24,-16,-19,-15,-17, -19,-16,-21,-15,-24,-12);
            Fill(salmon,15,-17, 17,-19,22,-24,23,-23, 24,-22,25,-16,24,-12,
                 21,-15,19,-16,15,-17);
            float gx=(float)f.gaze, gy=(float)f.lookY;
            g.TranslateTransform(gx*3,gy*2);
            if(dark) {
                // A little crescent between the ears.
                Fill(gold,1,-16, -6,-16,-6,-7,0,-7, 3,-7,4.6f,-9,4.6f,-10,
                    0,-8,-2,-13,1,-16);
            } else {
                Line(stripe,3.5f,-7,-17,-6,-13);
                Line(stripe,4,0,-18,0,-11);
                Line(stripe,3.5f,7,-17,6,-13);
                Fill(sock,-15,15, -8,11,-7,4,0,4, 7,4,8,11,15,15, 10,21,-10,21,-15,15);
            }
            for(int i=-1;i<=1;i+=2) {
                float ex=i*12.5f;
                if(dizzy) {
                    Line(eye,3.3f,ex-4,-2,ex+4,6);
                    Line(eye,3.3f,ex-4,6,ex+4,-2);
                } else if(closed>.82f) {
                    Stroke(eye,3.1f,ex-5,2,ex-3,6,ex+3,6,ex+5,2);
                } else {
                    float h=(excited?9.5f:8.4f)*(1-closed);
                    float w=excited?8:7;
                    Oval(eye,ex,2,w,h);
                    Oval(ink,ex+gx*1.5f,2+gy, dark?w*.59f:w*.88f,h*.79f);
                    if(h>3) Oval(Color.White,ex-1.6f+gx,2-h*.43f,1.65f,1.85f);
                }
                Oval(dark ? C("E18489") : C("FA867F"),i*20,10,3.15f,1.62f);
            }
            Color mouth = dark ? sock : line;
            Stroke(mouth,1.65f,-4,10,-3,12,-1,12,0,9.4f, 1,12,3,12,4,10);
            Fill(salmon,-2.4f,7.1f,-2.5f,5.5f,2.5f,5.5f,2.4f,7.1f, 2.3f,8.3f,.7f,9.6f,0,9.6f, -.7f,9.6f,-2.3f,8.3f,-2.4f,7.1f);
        }
        g.Restore(state);
    }
    void Paw(float x,float y,bool showPads) {
        Blob(sock,x,y,showPads?8:7,showPads?7.6f:5.25f,1.8f);
        if(pass!=2) return;
        if(showPads) {
            Oval(salmon,x,y+2,3.7f,2.7f);
            for(int i=-1;i<=1;i++) Oval(salmon,x+4*i,y-3+Math.Abs(i),1.35f,1.6f);
        } else {
            Line(C("C99F8B"),1.2f,x-2,y+1,x-2,y+4);
            Line(C("C99F8B"),1.2f,x+1.6f,y+1,x+1.6f,y+4);
        }
    }
    void Tail(float x,float y,float tilt,float bob) {
        float tx=89+tilt, ty=14+bob;
        Limb(fur,10,x,y,101,y-4,83+tilt,ty+16,tx,ty+7,tx+3,ty+2,tx+7,ty+1,tx+9,ty+3);
        if(pass==2) {
            Stroke(stripe,10.4f,tx-1.65f,ty+14,tx-1.7f,ty+13,tx-1.6f,ty+12,tx-1.2f,ty+11);
            Stroke(sock,10.25f,tx+2,ty+4,tx+5,ty+.8f,tx+7,ty+1,tx+9,ty+3);
        }
    }
    void Collar(float x,float y) {
        if(pass!=2) return;
        Stroke(C("43D4BF"),5,x-11,y-2,x-5,y+1,x+8,y+1,x+14,y-5);
        Blob(gold,x-2,y+3,4,4,1.3f);
        Oval(rim,x-3.2f,y+1.8f,1.15f,1.05f);
    }
    void DrawPose() {
        double t=f.time;
        float breath=Sin(t*3.5), wave=Sin(t*2.8), phase=(float)f.stride;
        float blink=Math.Max(0,1-Math.Abs((float)((t+1.03)%3.8)-1.9f)*9.5f);
        bool walking=f.action==ActionKind.Trot, swat=f.action==ActionKind.Swat, grip=f.action==ActionKind.Grip;
        bool nap=f.action==ActionKind.Nap, roll=f.action==ActionKind.Roll, dizzy=f.action==ActionKind.Dizzy;
        if(nap||roll) {
            float rise=nap ? breath*1.25f : -6;
            Blob(fur,65,68+rise/2,29,20-rise/2,1.6f);
            if(pass==2) {
                Stroke(stripe,4.4f,68,50+rise,72,53+rise,73,55,73,58);
                Stroke(stripe,4,78,52+rise,81,54+rise,82,57,82,59);
            }
            Paw(26,84,false);
            Head(37,64+rise,-9,.91f,1,false,false);
            Limb(line,14,88,67,101,81,84,90,54,83);
            if(pass==2) {
                Stroke(fur,12,88,67,101,81,84,90,54,83);
                Stroke(sock,12,60,84,58,83.8f,56,83.4f,54,83);
            }
            if(nap&&pass==2) for(int i=0;i<2;i++) {
                float z=(float)((t*.54+i*.5)%1);
                float xx=61+z*19, yy=35-z*28, s=3+3*z;
                float[] pts={xx-s,yy-s,xx+s,yy-s,xx-s,yy+s,xx+s,yy+s};
                Line(rim,5,pts); Line(C("55517E"),2.6f,pts);
            }
            return;
        }

        if(walking||grip) {
            float lift=grip?0:-3.7f*Math.Abs(Cos(phase));
            float sway=grip?0:Sin(phase);
            Tail(75,59+lift,5*Sin(phase-.6f),6+4*Cos(phase));
            for(int i=0;i<2;i++) {
                float start=i==0?39:71, side=i==0?1:-1;
                float px=start-4+side*11*sway, py=81-9*Math.Max(0,side*Cos(phase));
                Limb(shade,11,start,62+lift,start,71,px,py-3,px,py);
                Blob(shade,px,py,6.4f,4.7f,1.7f);
            }
            Blob(fur,58,56+lift,29,18,0);
            if(pass==2) {
                Stroke(stripe,4,59,40+lift,63,43+lift,64,46+lift,64,49+lift);
                Stroke(stripe,4,69,41+lift,73,45+lift,73,47+lift,73,49+lift);
            }
            for(int i=0;i<2;i++) {
                float start=i==0?43:75, side=i==0?-1:1;
                float px=start-4+side*13*sway, py=85-10*Math.Max(0,side*Cos(phase));
                if(grip&&i==0) {px=11;py=88;}
                Limb(fur,12,start,61+lift,start,70,px+1,py-6,px,py);
                Paw(px,py,grip&&i==0);
            }
            Collar(38,65+lift);
            Head(33,44+lift,grip?-11:4*sway,.94f,0,false,grip);
        } else {
            float lean=swat ? Sin(Math.Min(1,f.progress)*Math.PI) : 0;
            float rise=dizzy?7:breath*1.45f;
            Tail(73,68,5*wave,6+6*Cos(t*2.8));
            Blob(fur,56,62+rise/2,25,24-rise/2,0);
            Blob(fur,69,71,15,15,0);
            if(pass==2) {
                Stroke(stripe,4,74,60,72,62,69,63,68,65);
                Stroke(stripe,4,80,67,76,68,74,70,73,71);
            }
            Paw(65,84,false);
            for(int i=0;i<2;i++) {
                float x=34+18*i;
                if(swat&&i==0) continue;
                Limb(fur,12,x+3,59,x+2,73,x,72,x,83);
                Paw(x,85,false);
            }
            Collar(43,65+rise);
            Head(42-7*lean,43+rise+3*lean,dizzy?14*wave:2*wave-10*lean,1.02f,swat?0:blink,dizzy,swat);
            if(swat) {
                float px=32-23*lean, py=78+10*lean-9*Sin(f.progress*2*Math.PI);
                Limb(line,14,35,70,32,77,px,py-5,px,py);
                if(pass==2) Stroke(fur,11,35,70,32,77,px,py-5,px,py);
                Paw(px,py,true);
                if(pass==2&&lean>.63f) Star(px-6,py-14,5*lean,gold);
            }
            if(dizzy&&pass==2) {
                for(int i=0;i<3;i++) Star(41+27*Sin(6*t+2.1*i),12+7*Cos(6*t+2.1*i),5,gold);
            }
        }
    }
    public static void Paint(Graphics g, Frame f, float centerX, float centerY, float scale, bool faceOnly) {
        var old=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.TranslateTransform(centerX,centerY);
        g.ScaleTransform(f.right?-scale:scale,scale);
        if(f.action==ActionKind.Roll) {
            g.TranslateTransform(0,5-13*Sin(f.progress*Math.PI));
            g.RotateTransform((float)(-360*f.progress));
            g.TranslateTransform(-55,-61);
        } else g.TranslateTransform(-56,-49);
        Kitten art=new Kitten(g,f);
        for(art.pass=0;art.pass<3;art.pass++) {
            if(faceOnly) art.Head(56,52,0,1,0,false,false);
            else art.DrawPose();
        }
        g.Restore(old);
    }
}
}
