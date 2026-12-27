using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace Pawstep {
internal class Assets {
    static readonly int[] sizes={128,96,64,48,32};
    public static Bitmap Render(int size,int coat,int index,bool dot,bool icon) {
        int big=size*4;
        using(var source=new Bitmap(big,big,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(source)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            Color ink=Color.FromArgb(24,22,37);
            using (var dark=new SolidBrush(ink)) {
                if(dot) {
                    int x=size/2*4+2, r=(int)Math.Round(size*.165)*4;
                    g.FillEllipse(Brushes.White,x-r,x-r,2*r,2*r);
                    r=(int)Math.Round(size*.113)*4;
                    g.FillEllipse(dark,x-r,x-r,2*r,2*r);
                } else {
                    var f=new Frame { coat=coat, time=index*2*Math.PI/(2.8*28), gaze=-.68,lookY=-.65,action=ActionKind.Sit };
                    if(icon) Kitten.Paint(g,f,big*.5f,big*.5f,big/73f,true);
                    else {
                        float s=big/128f;
                        if(Catalog.All[coat].CursorColors==null) {
                            var pose=new Pose3D {coat=coat,action=ActionKind.Sit,time=index*2*Math.PI/(2.6*28),yaw=-.24};
                            using(var character=new Bitmap(big,big,PixelFormat.Format32bppPArgb)){
                                new Sculpt().Render(pose,character,.89*s);
                                g.DrawImageUnscaled(character,(int)(4*s),(int)(10*s));
                            }
                        }else Kitten.Paint(g,f,s*70,s*76,s*.99f,false);
                        g.ScaleTransform(s,s);
                        var points=new PointF[]{new PointF(4,4),new PointF(46,19),new PointF(25,25),new PointF(18,46)};
                        using(var p=new Pen(Color.White,8) {LineJoin=LineJoin.Round}) g.DrawPolygon(p,points);
                        g.FillPolygon(dark,points);
                        using(var p=new Pen(ink,3.5f) {LineJoin=LineJoin.Round}) g.DrawPolygon(p,points);
                        g.FillPolygon(Brushes.White,new PointF[]{new PointF(10,10),new PointF(34,19),new PointF(21,21),new PointF(18,34)});
                    }
                }
            }
            var b=new Bitmap(size,size,PixelFormat.Format32bppArgb);
            using(var output=Graphics.FromImage(b)) {
                output.InterpolationMode=InterpolationMode.HighQualityBicubic;
                output.PixelOffsetMode=PixelOffsetMode.HighQuality;
                output.DrawImage(source,new Rectangle(0,0,size,size),0,0,big,big,GraphicsUnit.Pixel);
            }
            return b;
        }
    }
    static byte[] Dib(Bitmap b) {
        int n=b.Width, stride=((n+31)/32)*4;
        using(var ms=new MemoryStream()) using(var writer=new BinaryWriter(ms)) {
            writer.Write(40);
            writer.Write(n);
            writer.Write(n*2);
            writer.Write((short)1); writer.Write((short)32);
            writer.Write(0); writer.Write(n*(4*n+stride));
            writer.Write(new byte[16]);
            byte[] mask=new byte[n*stride];
            for(int y=0;y<n;y++)
                for(int x=0;x<n;x++) {
                    Color c=b.GetPixel(x,n-1-y);
                    writer.Write(c.A==0?0:c.ToArgb());
                    if(c.A==0) mask[y*stride+x/8] |= (byte)(128>>(x%8));
                }
            writer.Write(mask);
            return ms.ToArray();
        }
    }
    static byte[] Resource(int coat,int index,bool dot,bool icon,bool animation=false) {
        int[] dims=animation?new int[]{96,64,48,32}:icon?new int[]{64,48,32,24,20,16}:sizes;
        int offset=6+16*dims.Length;
        byte[][] entries=new byte[dims.Length][];
        using(var ms=new MemoryStream()) using(var w=new BinaryWriter(ms)) {
            w.Write((short)0);
            w.Write((short)(icon?1:2));
            w.Write((short)dims.Length);
            for(int i=0;i<dims.Length;i++) {
                int n=dims[i], hotspot=dot?n/2:n/32;
                using(var b=Render(n,coat,index,dot,icon)) entries[i]=Dib(b);
                w.Write((byte)n); w.Write((byte)n); w.Write((short)0);
                w.Write((short)(icon?1:hotspot)); w.Write((short)(icon?32:hotspot));
                w.Write(entries[i].Length); w.Write(offset);
                offset+=entries[i].Length;
            }
            foreach(var entry in entries) w.Write(entry);
            return ms.ToArray();
        }
    }
    static void Tag(BinaryWriter w,string tag) {w.Write(Encoding.ASCII.GetBytes(tag));}
    static void Animate(int coat,string path) {
        const int frames=28;
        using(var w=new BinaryWriter(File.Create(path))) {
            Tag(w,"RIFF"); w.Write(0); Tag(w,"ACON");
            Tag(w,"anih"); w.Write(36); w.Write(36); w.Write(frames); w.Write(frames);
            w.Write(0); w.Write(0); w.Write(32); w.Write(1); w.Write(5); w.Write(1);
            Tag(w,"LIST"); w.Write(0); Tag(w,"fram");
            for(int i=0;i<frames;i++) {
                byte[] cur=Resource(coat,i,false,false,true);
                Tag(w,"icon"); w.Write(cur.Length); w.Write(cur);
                if((cur.Length&1)!=0) w.Write((byte)0);
            }
            int length=(int)w.BaseStream.Position;
            w.Seek(4,SeekOrigin.Begin); w.Write(length-8);
            w.Seek(60,SeekOrigin.Begin); w.Write(length-64);
        }
    }
    public static void Main() {
        Directory.CreateDirectory("Cursors");
        File.WriteAllLines("build/ModelKeys.txt",Array.ConvertAll(Catalog.All,model=>model.Key));
        File.WriteAllBytes("build/Pawstep.ico",Resource(Catalog.IdOf(Sculpt.Midnight),0,false,true));
        File.WriteAllBytes("Cursors/Dot.cur",Resource(0,0,true,false));
        for(int coat=0;coat<Catalog.All.Length;coat++) {
            string prefix="Cursors/"+Catalog.All[coat].Key;
            File.WriteAllBytes(prefix+".cur",Resource(coat,0,false,false));
            Animate(coat,prefix+".ani");
        }
    }
}
}
