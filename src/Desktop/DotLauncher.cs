using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using Microsoft.Win32;

namespace Pawstep {
internal static class DotLauncher {
    internal const string InstanceName=@"Local\Pawstep.2ea63ef8-47c1-4a44-b40e-84673e45e483";
    const int Normal=32512;
    [StructLayout(LayoutKind.Sequential)]
    struct Info {public int isIcon,x,y;public IntPtr mask,color;}
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr LoadCursor(IntPtr instance,IntPtr id);
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadImage(IntPtr instance,string name,int type,int w,int h,uint flags);
    [DllImport("user32")] static extern bool GetIconInfo(IntPtr h,out Info i);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32")] static extern bool DestroyCursor(IntPtr h);
    [DllImport("user32",SetLastError=true)] static extern bool SetSystemCursor(IntPtr h,int id);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool SystemParametersInfo(uint action,uint p,IntPtr data,uint flags);
    [DllImport("user32",SetLastError=true)]
    static extern IntPtr CreateIconFromResourceEx(byte[] data, int length, bool icon, int version, int width, int height, uint flags);

    // A CUR file has a directory of sizes. Win32 expects one RT_CURSOR
    // resource with its four hotspot bytes immediately before the DIB.
    internal static IntPtr LoadDot(int width) {
        using(var stream=typeof(DotLauncher).Assembly.GetManifestResourceStream("Pawstep.Dot.cur"))
        using(var reader=new BinaryReader(stream)) {
            if(reader.ReadUInt16()!=0 || reader.ReadUInt16()!=2) throw new InvalidDataException("Invalid Dot.cur");
            int count=reader.ReadUInt16(), best=int.MaxValue, offset=0, length=0;
            uint hotspot=0;
            for(int i=0;i<count;i++) {
                int size=reader.ReadByte();
                if(size==0)size=256;
                reader.ReadBytes(3);
                uint center=reader.ReadUInt32();
                int bytes=reader.ReadInt32(), start=reader.ReadInt32();
                int difference=Math.Abs(width-size);
                if(difference>=best)continue;
                best=difference;
                hotspot=center; offset=start; length=bytes;
            }
            if(offset<6+16*count || length<40 || length>stream.Length-offset)
                throw new InvalidDataException("Missing Dot.cur image");
            stream.Position=offset;
            var data=new byte[length+4];
            Buffer.BlockCopy(BitConverter.GetBytes(hotspot),0,data,0,4);
            if(reader.Read(data,4,length)!=length)throw new EndOfStreamException();
            return CreateIconFromResourceEx(data,data.Length,false,0x30000,width,width,0);
        }
    }
    static string log;
    static void Note(string s){if(log==null)return;try{File.AppendAllText(log,s+Environment.NewLine);}catch{}}
    static string Saved(){return Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Cursors","Arrow","") as string;}
    internal static string Inspect(IntPtr h,out int w){
        Info i;
        if(!GetIconInfo(h,out i)) throw new InvalidOperationException("Cursor unavailable");
        try {
            using(var img=Bitmap.FromHbitmap(i.color!=IntPtr.Zero?i.color:i.mask)) {
                w=img.Width;
                long sum=0;
                for(int y=0;y<img.Height;y++) for(int x=0;x<img.Width;x++) sum=unchecked(sum*31+img.GetPixel(x,y).ToArgb());
                return w+"px hotspot="+i.x+","+i.y+" image="+sum.ToString("X");
            }
        }finally{DeleteObject(i.mask);if(i.color!=IntPtr.Zero)DeleteObject(i.color);}
    }
    static string Current(out int w){return Inspect(LoadCursor(IntPtr.Zero,(IntPtr)Normal),out w);}
    // Keep the parent alive to restore the cursor even if the desktop process exits unexpectedly.
    internal static void Run(bool verify){
        bool changed=false;
        string dot="",prior="";
        int w=0,unused;
        IntPtr h=IntPtr.Zero;
        try {
            if(verify) {
                log=Path.Combine(Path.GetTempPath(),"Pawstep-dot-"+Process.GetCurrentProcess().Id+".txt");
                File.WriteAllText(log,"");
            }
            System.Threading.Mutex existing;
            if(System.Threading.Mutex.TryOpenExisting(InstanceName,out existing)){
                existing.Dispose();
                System.Windows.Forms.MessageBox.Show("請先從通知區域結束已開啟的 Pawstep，再啟動圓點版。","Pawstep");
                return;
            }
            prior=Saved();
            Note("Original: "+Current(out w)+" "+Path.GetFileName(prior));
            h=LoadDot(w);
            if(h==IntPtr.Zero)throw new Exception("Dot load failed");
            dot=Inspect(h,out unused);
            Note("Expected: "+dot);
            string path=System.Windows.Forms.Application.ExecutablePath;
            using(var app=Process.Start(new ProcessStartInfo(path,"--keep-cursor"){UseShellExecute=false})){
                if(!app.WaitForInputIdle(5000)||app.HasExited)throw new Exception("Application not ready");
                if(!SetSystemCursor(h,Normal))throw new Exception("SetSystemCursor "+Marshal.GetLastWin32Error());
                h=IntPtr.Zero;changed=true;
                Note("Active: "+Current(out unused)+" Pawstep PID="+app.Id);
                app.WaitForExit();
            }
        }catch(Exception e){
            Note(e.ToString());
            if(log==null)System.Windows.Forms.MessageBox.Show("無法啟動圓點模式。請使用 --keep-cursor 選項保留原本的游標。","Pawstep");
        }
        finally {
            if(h!=IntPtr.Zero)DestroyCursor(h);
            if(changed){
                try {
                    if(Current(out unused)==dot && Saved()==prior){
                        IntPtr back=String.IsNullOrEmpty(prior)?IntPtr.Zero:LoadImage(IntPtr.Zero,prior,2,w,w,16);
                        if(back==IntPtr.Zero || !SetSystemCursor(back,Normal))SystemParametersInfo(0x57,0,IntPtr.Zero,0);
                        Note("Restored: "+Current(out unused));
                    } else Note("User changed the pointer, left as is.");
                }catch(Exception e){Note(e.Message);SystemParametersInfo(0x57,0,IntPtr.Zero,0);}
            }
        }
    }
}
}
