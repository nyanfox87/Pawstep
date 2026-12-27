using System;
using System.Collections.Generic;

namespace Pawstep {
// Closed profiles and joint-local geometry shared by the live character and
// the neutral-pose model exporter. Local +Y is up and +Z is forward.
internal sealed partial class Sculpt {
    static readonly Basis Identity=new Basis(new V(1,0,0),new V(0,1,0),new V(0,0,1));
    static readonly Basis Camera=new Basis(new V(1,0,0),new V(0,-Math.Sqrt(1-Motion.Tilt*Motion.Tilt),Motion.Tilt),
        new V(0,Motion.Tilt,Math.Sqrt(1-Motion.Tilt*Motion.Tilt)));
    static readonly Basis Screen=new Basis(new V(1,0,0),new V(0,-1,0),new V(0,0,1));
    static V Curve(V a,V b,V c,V d,double u){
        double v=1-u;
        return a*(v*v*v)+b*(3*v*v*u)+c*(3*v*u*u)+d*(u*u*u);
    }
    internal delegate void TriangleSink(string part,int color,V a,V b,V c);
    TriangleSink sink;
    byte[] zones;
    string region;
    byte zone,groupId;
    string part { get {return region;} set { region=value; zone=value.StartsWith("Hair /",StringComparison.Ordinal)?(byte)250:++groupId; } }
    void OutlineSeams() {
        int w=Math.Max(1,(int)(s*.98+.5)),step=n*w;
        for(int i=step+w;i<depth.Length-step-w;i++){
            if(distance[i]!=0)continue;
            float z=depth[i]+.3f;
            byte id=zones[i];
            if((zones[i-w]!=id&&depth[i-w]>z)||(zones[i+w]!=id&&depth[i+w]>z)||
               (zones[i-step]!=id&&depth[i-step]>z)||(zones[i+step]!=id&&depth[i+step]>z)) {
                rgb[i]=Mix(rgb[i],active.Outline,id==250?92:165);
            }
        }
    }
    bool meshRendering;
    struct Row {
        public double x,y,z,w,d;
        public int color;
        public Row(double yy,double xx,double zz,double ww,double dd,int rgb) {
            x=xx;y=yy;z=zz;w=ww;d=dd;color=rgb;
        }
    }
    static Row R(double y,double x,double z,double w,double d,int color=0){return new Row(y,x,z,w,d,color);}
    static V Cross(V a,V b) {
        return new V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
    }
    static double Power(double v,double p) {
        if(Math.Abs(v)<1e-8)return 0;
        return p==1?v:Math.Sign(v)*Math.Pow(Math.Abs(v),p);
    }
    // The projected winding is reversed by the camera's downward screen Y.
    void Tri(V a,V b,V c,int color) {
        if(sink!=null){sink(part,color,a,b,c);return;}
        V normal=Cross(b-a,c-a);
        if(normal.z>=-1e-7)return;
        int col=active.Light(color,(.38*normal.x+.69*normal.y-.615*normal.z)/Math.Sqrt(normal.Dot(normal)));
        double ax=center+a.x*s-.5,ay=center+a.y*s-.5;
        double ux=(b.x-a.x)*s,uy=(b.y-a.y)*s,vx=(c.x-a.x)*s,vy=(c.y-a.y)*s;
        double inv=1/(ux*vy-uy*vx);
        int l=Math.Max(0,(int)Math.Ceiling(ax+Math.Min(0,Math.Min(ux,vx))));
        int r=Math.Min(n-1,(int)Math.Floor(ax+Math.Max(0,Math.Max(ux,vx))));
        int t=Math.Max(0,(int)Math.Ceiling(ay+Math.Min(0,Math.Min(uy,vy))));
        int btm=Math.Min(n-1,(int)Math.Floor(ay+Math.Max(0,Math.Max(uy,vy))));
        double du=vy*inv,dv=-uy*inv;
        for(int y=t;y<=btm;y++) {
            double u=((l-ax)*vy-(y-ay)*vx)*inv,v=((y-ay)*ux-(l-ax)*uy)*inv;
            int offset=y*n+l;
            for(int x=l;x<=r;x++,offset++,u+=du,v+=dv) {
                if(u<-.000001||v<-.000001||u+v>1.000001)continue;
                double z=a.z+(b.z-a.z)*u+(c.z-a.z)*v;
                if(z<=depth[offset])continue;
                depth[offset]=(float)z;
                distance[offset]=0;
                rgb[offset]=col;zones[offset]=zone;
            }
        }
    }
    readonly V[] rings=new V[64];
    readonly Dictionary<double,double[]> profiles=new Dictionary<double,double[]>();
    double[] Profile(int sides,double power) {
        double[] tab;
        double key=sides*10+power;
        if(profiles.TryGetValue(key,out tab))return tab;
        tab=new double[2*sides];
        for(int i=0;i<sides;i++) {
            double a=2*Math.PI*i/sides;
            tab[i*2]=Power(Cos(a),power);tab[i*2+1]=Power(Sin(a),power);
        }
        profiles[key]=tab;
        return tab;
    }
    // Rows are ordered from bottom to top. A row can override the band
    // immediately below it, e.g. a cuff, pleated hem, or white fur tip.
    void Loft(V o,Basis b,int color,int sides,double power,params Row[] rows) {
        double[] shape=Profile(sides,power);
        int prev=sides,cur=0;
        for(int j=0;j<rows.Length;j++){
            Row a=rows[j];
            V centerRow=o+b.At(a.x,a.y,a.z);
            int paint=a.color==0?color:a.color;
            for(int k=0;k<sides;k++)rings[cur+k]=centerRow+b.x*(shape[k*2]*a.w)+b.z*(shape[k*2+1]*a.d);
            for(int k=0;k<sides;k++){
                int h=(k+1)%sides;
                if(j==0)Tri(centerRow,rings[cur+k],rings[cur+h],paint);
                else {
                    Tri(rings[prev+k],rings[cur+k],rings[cur+h],paint);
                    Tri(rings[prev+k],rings[cur+h],rings[prev+h],paint);
                }
                if(j==rows.Length-1)Tri(centerRow,rings[cur+h],rings[cur+k],paint);
            }
            int swap=prev;prev=cur;cur=swap;
        }
    }
    void Bead(V o,Basis b,double x,double y,double z,double w,double h,double d,int color) {
        Loft(o+b.At(x,y,z),b,color,10,1,
            R(-h,0,0,.08*w,.08*d),R(-.72*h,0,0,.72*w,.72*d),
            R(0,0,0,w,d),R(.72*h,0,0,.72*w,.72*d),R(h,0,0,.08*w,.08*d));
    }
    static Basis Aligned(V vector,V reference){
        V y=vector.Unit(),x=Cross(y,reference);
        if(x.Dot(x)<.0001)x=Cross(y,new V(0,1,0));
        if(x.Dot(x)<.0001)x=Cross(y,new V(1,0,0));
        x=x.Unit();return new Basis(x,y,Cross(x,y));
    }
    void Stick(V a,V b,double r,double r2,int color) {
        V d=b-a;
        double len=Math.Sqrt(d.Dot(d));
        if(len<.001)return;
        Loft(a,Aligned(d,new V(0,0,1)),color,8,1,R(0,0,0,r,r),R(len,0,0,r2,r2));
    }
}
}
