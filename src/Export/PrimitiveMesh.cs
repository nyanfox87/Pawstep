using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    internal void ExportModel(int index, TriangleSink writer) {
        SelectModel(index);
        sink=writer;
        try {
            part="Torso";
            active.Draw(this,new Pose3D{coat=index,time=.6},true);
        } finally {sink=null;}
    }

    // Sample the very same surface markings as the desktop rasterizer.
    static V Sphere(double u, double v) {
        return new V(Cos(v)*Sin(u), Sin(v), Cos(v)*Cos(u));
    }
    void OvalTriangle(V p, Basis b, V a, V c, V d, int mat, int detail) {
        V mid=(a+c+d).Unit();
        int color=surface.Colors[SurfaceColor(mat,detail,mid.x,mid.y,mid.z)];
        sink(part,color,p+b.At(a.x,a.y,a.z),p+b.At(c.x,c.y,c.z),p+b.At(d.x,d.y,d.z));
    }
    partial void ExportOval(V p, Basis b, double a, double h, double d, int mat, int detail) {
        int steps=detail==Face?80:detail==Back?28:10;
        Basis scaled=new Basis(b.x*a,b.y*h,b.z*d);
        double delta=Math.PI/steps;
        for(int j=0;j<steps;j++){
            double v=j*delta-Math.PI/2;
            V left=Sphere(0,v), top=Sphere(0,v+delta);
            for(int i=1;i<=2*steps;i++) {
                V right=Sphere(i*delta,v), next=Sphere(i*delta,v+delta);
                if(j>0)OvalTriangle(p,scaled,left,right,next,mat,detail);
                if(j+1<steps)OvalTriangle(p,scaled,left,next,top,mat,detail);
                left=right;top=next;
            }
        }
    }

    // Connect the two spherical caps along their common external tangent.
    partial void ExportRod(V p, V q, double r, double r2, int mat) {
        const int sides=16, steps=4;
        V segment=q-p;
        double length=Math.Sqrt(segment.Dot(segment));
        if(length<=Math.Abs(r-r2)+.0001) {
            double radius=Math.Max(r,r2);
            ExportOval(r>r2?p:q,Identity,radius,radius,radius,mat,Plain);
            return;
        }
        Basis b=Aligned(segment,new V(0,0,1));
        double tangent=Math.Asin((r-r2)/length);
        var prev=new V[sides];
        var ring=new V[sides];
        int color=surface.Colors[mat];
        for(int j=0;j<=2*steps+1;j++) {
            bool end=j>steps;
            double v=end?Lerp(tangent,Math.PI/2,(j-steps-1)/(double)steps)
                        :Lerp(-Math.PI/2,tangent,j/(double)steps);
            for(int k=0;k<sides;k++) {
                V pos=Sphere(2*Math.PI*k/sides,v);
                ring[k]=(end?q:p)+b.At(pos.x,pos.y,pos.z)*(end?r2:r);
            }
            if(j>0)for(int k=0;k<sides;k++) {
                int next=(k+1)%sides;
                if(j>1)sink(part,color,prev[k],prev[next],ring[next]);
                if(j<=2*steps)sink(part,color,prev[k],ring[next],ring[k]);
            }
            var swap=ring;ring=prev;prev=swap;
        }
    }
}
}
