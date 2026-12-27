using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Pawstep {
// Orthographic camera space. +Z points towards the viewer. Orthonormal
// bases are used for each joint, including head pitch, yaw and body roll.
internal struct V {
    internal double x,y,z;
    internal V(double x,double y,double z){this.x=x;this.y=y;this.z=z;}
    public static V operator+(V a,V b){return new V(a.x+b.x,a.y+b.y,a.z+b.z);}
    public static V operator-(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
    public static V operator*(V a,double s){return new V(a.x*s,a.y*s,a.z*s);}
    internal double Dot(V b){return x*b.x+y*b.y+z*b.z;}
    internal V Unit(){return this*(1/Math.Sqrt(Math.Max(.000001,Dot(this))));}
}
internal struct Basis {
    internal V x,y,z;
    internal Basis(V a,V b,V c) { x=a;y=b;z=c; }
    internal V At(double a,double b,double c){return x*a+y*b+z*c;}
    internal Basis Turn(double angle) {
        double s=Math.Sin(angle),c=Math.Cos(angle);
        return new Basis(x*c-z*s,y,z*c+x*s);
    }
    internal Basis Nod(double angle) {
        double s=Math.Sin(angle),c=Math.Cos(angle);
        return new Basis(x,y*c-z*s,z*c+y*s);
    }
    internal Basis Lean(double angle) {
        double s=Math.Sin(angle),c=Math.Cos(angle);
        return new Basis(x*c-y*s,y*c+x*s,z);
    }
}
// A small procedural 3-D rasterizer. Solve the front surface of each
// ellipsoid or tapered capsule per sample, then depth-test before shading.
internal sealed partial class Sculpt {
    const int Fur=0,Dark=1,Milk=2,Inner=3,Bell=4,Collar=5,Black=6,Iris=7,
              Shine=8,Peach=9,Line=10,Stars=11;
    const int Plain=0,Face=1,Back=2;
    ModelSpec active, surface;
    bool crescent {get{return surface.Crescent;}}
    readonly int[,] palette=new int[12,128];
    int n,ss,width;
    double s,center,blink,eyeShift,eyeUp,spinEye;
    float[] depth;
    int[] rgb,pixels;
    byte[] distance;
    // Interpolate nearby joint orientations in the left-handed camera frame.
    static Basis BlendBasis(Basis a,Basis b,double amount) {
        if(amount>=1)return b;
        if(amount<=0)return a;
        V x=(a.x*(1-amount)+b.x*amount).Unit();
        V y=a.y*(1-amount)+b.y*amount;
        y=(y-x*x.Dot(y)).Unit();
        return new Basis(x,y,Cross(y,x));
    }
    static double Sin(double a){return Math.Sin(a);}
    static double Cos(double a){return Math.Cos(a);}
    static double Lerp(double a,double b,double t){return a+(b-a)*t;}
    static double Sat(double x){return x<=0?0:x>=1?1:x;}
    static double Ease(double a,double b,double x){double u=Sat((x-a)/(b-a));return u*u*(3-2*u);}
    static int Mix(int a,int b,int t) {
        int v=256-t;
        return ((((a&0xff00ff)*v+(b&0xff00ff)*t)&unchecked((int)0xff00ff00))|(((a&0xff00)*v+(b&0xff00)*t)&0xff0000))>>8 & 0xffffff;
    }
    void SelectModel(int index){
        active=Catalog.All[index];
        meshRendering=active.Light!=null;
        // Mesh models also use the shared primitive palette for stars and sleep marks.
        var model=active.Colors==null?Midnight:active;
        if(surface==model)return;
        surface=model;
        for(int i=0;i<12;i++)for(int k=0;k<128;k++){
            int albedo=surface.Colors[i];
            double l=k/127.0;
            int shadow=crescent?0x0b081e:0x553e64;
            int a=Mix(albedo,shadow,(int)(Sat((.62-l)*1.22)*(crescent?205:150)));
            if(l>.62) a=Mix(a,0xfff8ff,(int)((l-.62)*(crescent?105:94)));
            if(i==Iris||i==Shine||i==Peach||i==Black||i==Stars||i==Line)a=albedo;
            palette[i,k]=a;
        }
    }
    void Prepare(double scale,int size) {
        width=size;
        ss=size<95?3:size<240?2:1;
        if(n!=size*ss) {
            n=size*ss;
            depth=new float[n*n]; rgb=new int[n*n]; distance=new byte[n*n];
        }
        if(pixels==null||pixels.Length!=width*width)pixels=new int[width*width];
        center=n*.5;
        s=scale*ss;
        for(int i=0;i<depth.Length;i++) {depth[i]=-10000;distance[i]=255;}
    }
    int Shade(int material,double light) {
        int i=(int)(71+light*55);
        return palette[material,i<0?0:i>127?127:i];
    }
    static double Sq(double x){return x*x;}
    // Local coordinates on the skull, so markings follow the head in depth.
    int PaintFace(double x,double y,double z) {
        double ax=Math.Abs(x);
        if(z<.13 || ax>.91) return Fur;
        if(y>.33) {
            if(crescent) {
                if(Sq(x)+Sq((y-.568)*.79)<.025 && Sq(x-.071)+Sq((y-.646)*.79)>.016)return Iris;
            } else if((ax<.069&&y>.46)|| (Math.Abs(ax-.245)<.057&&y>.565))return Dark;
            return Fur;
        }
        double ex=(ax-.453)/.252,ey=(y+.062)/.355;
        if(Math.Abs(ex)<1.12&&Math.Abs(ey)<1.18) {
            if(spinEye>0) {
                double r=Math.Sqrt(ex*ex+ey*ey);
                if(r<1.1&&(r<.17||Math.Abs(Math.Sin(.5*Math.Atan2(ey,ex)-r*5.1+spinEye))<.54))return crescent?Iris:Black;
                return Fur;
            }
            if(blink>.81) {
                if(Math.Abs(ey+.23-.30*ex*ex)<.175&&Math.Abs(ex)<.94)return crescent?Iris:Black;
            } else {
                ey/=(1-blink);
                if(ex*ex+ey*ey<1) {
                    double dx=ex*(x<0?-1:1)-eyeShift,dy=ey-eyeUp;
                    if(Sq(dx+.21)+Sq(dy-.36)<.068)return Shine;
                    if(Sq(dx-.22)+Sq(dy+.36)<.014)return Shine;
                    if(Sq(dx/(crescent?.555:.8))+Sq(dy/.775)<1)return Black;
                    return Iris;
                }
            }
        }
        if(Sq((ax-.726)/.137)+Sq((y+.372)/.073)<1)return Peach;
        if(ax<.092&&y>-.303+ax*.85&&y<-.18-ax*ax*3)return Peach;
        if(ax<.19&&Math.Abs((y+.372)-Sq(ax-.092)*8)<.035)return crescent?Milk:Black;
        if(!crescent&&y<-.12&&ax<.36*Sat((-.115-y)*3.2))return Milk;
        return Fur;
    }
    int SurfaceColor(int mat,int detail,double u,double v,double w) {
        if(detail==Face)return PaintFace(u,v,w);
        if(detail==Back) {
            if(v>.04 && (Math.Abs(w+.37-.13*v)<.088*v+.024 || Math.Abs(w+.035-.13*v)<.09*v+.02 ||
                          Math.Abs(w-.32-.13*v)<.075*v+.02))return Dark;
            if(v<-.55&&!crescent)return Milk;
        }
        return mat;
    }
    partial void ExportOval(V p,Basis b,double a,double h,double d,int mat,int detail);
    partial void ExportRod(V p,V q,double r,double r2,int mat);
    void Oval(V p,Basis b,double a,double h,double d,int mat,int detail=0) {
        if(sink!=null){ExportOval(p,b,a,h,d,mat,detail);return;}
        double rx=Math.Sqrt(Sq(a*b.x.x)+Sq(h*b.y.x)+Sq(d*b.z.x));
        double ry=Math.Sqrt(Sq(a*b.x.y)+Sq(h*b.y.y)+Sq(d*b.z.y));
        int left=Math.Max(0,(int)(center+(p.x-rx)*s)),right=Math.Min(n-1,(int)(center+(p.x+rx)*s));
        int top=Math.Max(0,(int)(center+(p.y-ry)*s)),bottom=Math.Min(n-1,(int)(center+(p.y+ry)*s));
        V ux=b.x*(1/a),uy=b.y*(1/h),uz=b.z*(1/d);
        double aa=ux.z*ux.z+uy.z*uy.z+uz.z*uz.z;
        double lx=-.43,ly=-.76,lz=.49;
        for(int j=top;j<=bottom;j++) {
            double y=(j+.5-center)/s-p.y;
            int idx=j*n+left;
            for(int i=left;i<=right;i++,idx++) {
                double x=(i+.5-center)/s-p.x;
                double u=x*ux.x+y*ux.y,v=x*uy.x+y*uy.y,w=x*uz.x+y*uz.y;
                double bb=u*ux.z+v*uy.z+w*uz.z;
                double dd=bb*bb-aa*(u*u+v*v+w*w-1);
                if(dd<0)continue;
                double z=(Math.Sqrt(dd)-bb)/aa;
                if(p.z+z<=depth[idx])continue;
                u+=ux.z*z;v+=uy.z*z;w+=uz.z*z;
                int material=SurfaceColor(mat,detail,u,v,w);
                double nx=u*ux.x+v*uy.x+w*uz.x,ny=u*ux.y+v*uy.y+w*uz.y,nz=u*ux.z+v*uy.z+w*uz.z;
                double intensity=(lx*nx+ly*ny+lz*nz)/Math.Sqrt(nx*nx+ny*ny+nz*nz);
                depth[idx]=(float)(p.z+z);
                rgb[idx]=Shade(material,intensity);
                distance[idx]=0;
            }
        }
    }
    void Rod(V p,V q,double r,double r2,int mat) {
        if(sink!=null){ExportRod(p,q,r,r2,mat);return;}
        double dx=q.x-p.x,dy=q.y-p.y,dz=q.z-p.z,dr=r2-r;
        double a=dx*dx+dy*dy-dr*dr;
        int l=Math.Max(0,(int)(center+Math.Min(p.x-r,q.x-r2)*s)),rt=Math.Min(n-1,(int)(center+Math.Max(p.x+r,q.x+r2)*s));
        int t=Math.Max(0,(int)(center+Math.Min(p.y-r,q.y-r2)*s)),bt=Math.Min(n-1,(int)(center+Math.Max(p.y+r,q.y+r2)*s));
        for(int j=t;j<=bt;j++) {
            double y=(j+.5-center)/s-p.y;
            int idx=j*n+l;
            for(int i=l;i<=rt;i++,idx++) {
                double x=(i+.5-center)/s-p.x;
                double k=r*r-x*x-y*y;
                double b=x*dx+y*dy+r*dr;
                double u;
                if(a<.00001) {
                    double end=k+2*b-a;
                    if(k<0&&end<0)continue;
                    u=end>=0&&(k<0||dz+Math.Sqrt(end)>Math.Sqrt(k))?1:0;
                } else {
                    double disc=b*b+a*k;
                    if(disc<0)continue;
                    u=Sat((b+dz*Math.Sqrt(disc/(a+dz*dz)))/a);
                }
                double f=k+(2*b-a*u)*u;
                if(f<0)continue;
                double nz=Math.Sqrt(f),z=p.z+dz*u+nz;
                if(z<=depth[idx])continue;
                depth[idx]=(float)z;
                rgb[idx]=Shade(mat,(-.43*(x-u*dx)-.76*(y-u*dy)+.49*nz)/(r+u*dr));
                if(meshRendering)zones[idx]=254;
                distance[idx]=0;
            }
        }
    }
    // Signed edge distances on the supersampled mask keep the silhouette
    // legible over light windows and over dark desktop content.
    void Finish() {
        int line=Math.Max((int)(s*1.38+.5),ss),outer=line+Math.Max((int)(s*2.55+.5),ss);
        int inside=meshRendering?active.Outline:surface.Colors[Line],white=0xfffcf5;
        if(meshRendering)outer=line+Math.Max(ss,(int)(s*1.65+.5));
        for(int i=n+1;i<distance.Length-n-1;i++) {
            if(distance[i]==0)continue;
            int k=Math.Min(Math.Min(distance[i-n],distance[i-1])+3,
                Math.Min(distance[i-n-1],distance[i-n+1])+4);
            if(k<255)distance[i]=(byte)k;
        }
        for(int i=distance.Length-n-2;i>=n+1;i--) {
            if(distance[i]!=0) {
                int k=Math.Min(Math.Min(distance[i+n],distance[i+1])+3,
                  Math.Min(distance[i+n-1],distance[i+n+1])+4);
                if(k<distance[i])distance[i]=(byte)k;
            } else {
                float z=depth[i];
                if(depth[i-n]>z+6||depth[i-1]>z+6||depth[i+n]>z+6||depth[i+1]>z+6)rgb[i]=Mix(rgb[i],inside,160);
            }
        }
        int samples=ss*ss;
        for(int y=0;y<width;y++)for(int x=0;x<width;x++){
            int aa=0,rr=0,gg=0,bb=0;
            int baseIndex=(y*n+x)*ss;
            for(int j=0;j<ss;j++)for(int k=baseIndex+n*j;k<baseIndex+n*j+ss;k++) {
                int edge=distance[k];if(edge>outer*3)continue;
                int color=edge==0?rgb[k]:edge<=3*line?inside:white;
                aa+=255;rr+=color>>16;gg+=(color>>8)&255;bb+=color&255;
            }
            pixels[y*width+x]=((aa/samples)<<24)|((rr/samples)<<16)|((gg/samples)<<8)|(bb/samples);
        }
    }
    internal void Render(Pose3D p,Bitmap target,double scale) {
        SelectModel(p.coat);
        Prepare(scale,target.Width);
        if(meshRendering && (zones==null || zones.Length!=depth.Length))zones=new byte[depth.Length];
        groupId=0;
        active.Draw(this,p,false);
        if(meshRendering)OutlineSeams();
        Finish();
        var data=target.LockBits(new Rectangle(0,0,width,width),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try{ Marshal.Copy(pixels,0,data.Scan0,pixels.Length); }
        finally{ target.UnlockBits(data); }
    }
}
}
