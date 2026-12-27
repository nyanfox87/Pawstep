using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.IO;

class CheckCursors {
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public int Icon, X,Y; public IntPtr Mask, Color; }
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr LoadCursorFromFile(string path);
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr LoadImage(IntPtr module, string file, int type,int w,int h,uint flags);
    [DllImport("user32")] static extern bool GetIconInfo(IntPtr cursor,out Info info);
    [DllImport("user32")] static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32")] static extern bool DrawIconEx(IntPtr hdc,int x,int y,IntPtr cursor,int w,int h,int frame,IntPtr brush,uint flags);
    static void Assert(bool condition, string check) { if(!condition) { Console.WriteLine("Failed: "+check); Environment.Exit(1); } }
    static void Main(string[] args) {
        var variants=new string[Pawstep.Catalog.All.Length+1];
        for(int i=0;i<variants.Length-1;i++) variants[i]=Pawstep.Catalog.All[i].Key;
        variants[variants.Length-1]="Dot";
        using(var sheet=new Bitmap(990,129*variants.Length,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(sheet)) {
            g.Clear(Color.FromArgb(251,246,231));
            g.FillRectangle(Brushes.SlateGray,494,0,496,sheet.Height);
            for(int i=0;i<variants.Length;i++) {
                string name=variants[i];
                foreach(string ext in new[]{".cur",".ani"}) {
                    bool ani=ext==".ani", dot=name=="Dot";
                    if(dot && ani) continue;
                    string file=Path.GetFullPath("Cursors/"+name+ext);
                    IntPtr systemSize=LoadCursorFromFile(file);
                    Assert(systemSize!=IntPtr.Zero,file+" default load");
                    DestroyCursor(systemSize);
                    int x=ani?509:15;
                    foreach(int size in new[]{32,48,64,96,128}) {
                        IntPtr cursor=LoadImage(IntPtr.Zero,file,2,size,size,16);
                        Assert(cursor!=IntPtr.Zero,file+" load "+Marshal.GetLastWin32Error());
                        if(dot) {
                            IntPtr embedded=Pawstep.DotLauncher.LoadDot(size);
                            Assert(embedded!=IntPtr.Zero,"Embedded Dot.cur "+size);
                            int a,b;
                            try {
                                Assert(Pawstep.DotLauncher.Inspect(cursor,out a)==Pawstep.DotLauncher.Inspect(embedded,out b),
                                       "Dot.cur resource differs at "+size);
                            } finally {DestroyCursor(embedded);}
                        }
                        Info info;
                        Assert(GetIconInfo(cursor,out info),file+" info");
                        int spot=dot?size/2:size/32;
                        Assert(info.Icon==0 && info.X==spot && info.Y==spot,file+" hotspot "+info.X+","+info.Y+" wanted "+spot);
                        DeleteObject(info.Mask); DeleteObject(info.Color);
                        IntPtr dc=g.GetHdc();
                        try{
                            Assert(DrawIconEx(dc,x,i*129,cursor,size,size,ani?11:0,IntPtr.Zero,3),file+" draw");
                            if(ani) {
                                Assert(DrawIconEx(dc,x,129*(variants.Length-1),cursor,size,size,27,IntPtr.Zero,3),file+" frame 27");
                            }
                        } finally { g.ReleaseHdc(dc); DestroyCursor(cursor); }
                        x+=size+19;
                    }
                    Console.WriteLine("OK  {0}{1}   32 / 48 / 64 / 96 / 128 px",name,ext);
                }
            }
            if(args.Length==1) sheet.Save(args[0],ImageFormat.Png);
        }
    }
}
