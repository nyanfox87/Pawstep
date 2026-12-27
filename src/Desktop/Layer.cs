using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pawstep {
// One transparent, non-activating, click-through window. Only mouse input is
// registered. WM_INPUT catches wheel motion and very short button presses.
internal sealed class Layer : NativeWindow, IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct MouseDevice { public ushort page, usage; public uint flags; public IntPtr target; }
    [StructLayout(LayoutKind.Sequential)]
    struct RawMouse {
        public uint kind, size;
        public IntPtr device, param;
        public uint align;
        public ushort buttons, delta;
        public uint raw; public int lastX,lastY; public uint extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct CursorInfo {
        public int size,flags; public IntPtr cursor; public Point position;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct DibHeader {
        public uint size; public int w,h; public ushort planes, bits;
        public uint compression,imageSize,xPels,yPels,colors,important;
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Blend { public byte op,flags,alpha,format; }
    [DllImport("user32")] static extern bool RegisterRawInputDevices(ref MouseDevice device,uint count,int size);
    [DllImport("user32")] static extern uint GetRawInputData(IntPtr data,uint command,out RawMouse mouse,ref uint size,uint headerSize);
    [DllImport("user32")] static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern IntPtr MonitorFromPoint(Point pt,int flags);
    [DllImport("shcore")] static extern int GetDpiForMonitor(IntPtr monitor,int kind,out uint x,out uint y);
    [DllImport("user32",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dest, ref Point position,ref Size size,IntPtr src,ref Point zero,int key,ref Blend blend,int flags);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr window,IntPtr order,int x,int y,int width,int height,int flags);
    [DllImport("user32")] static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr dc,ref DibHeader header,uint colors,out IntPtr data,IntPtr section,uint offset);
    [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
    IntPtr dc,dib,old;
    Bitmap bitmap;
    readonly Sculpt sculpt=new Sculpt();
    bool visible, pressed;
    int scrolled;
    internal static int WheelDirection(ushort buttons,ushort delta) {
        // RI_MOUSE_WHEEL carries a signed 16-bit delta. Horizontal scroll is independent.
        return (buttons & 0x400)==0 ? 0 : Math.Sign(unchecked((short)delta));
    }
    public bool WheelAvailable {get;private set;}
    public Layer() {
        var cp = new CreateParams {
            Caption="Pawstep", Style=unchecked((int)0x80000000),
            ExStyle=0x08000000|0x80000|0x80|0x20|0x8, Width=1, Height=1
        };
        CreateHandle(cp);
        MouseDevice device=new MouseDevice{page=1,usage=2,flags=0x100,target=Handle};
        WheelAvailable=RegisterRawInputDevices(ref device,1,Marshal.SizeOf(typeof(MouseDevice)));
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x84) {m.Result=(IntPtr)(-1);return;} // HTTRANSPARENT
        if(m.Msg==0x21) {m.Result=(IntPtr)3;return;} // MA_NOACTIVATE
        if(m.Msg==0xff) {
            RawMouse mouse; uint size=(uint)(16+IntPtr.Size*2+16);
            if(GetRawInputData(m.LParam,0x10000003,out mouse,ref size,(uint)(8+IntPtr.Size*2))==size && mouse.kind==0) {
                pressed |= (mouse.buttons & 0x15)!=0;
                int direction=WheelDirection(mouse.buttons,mouse.delta);
                if(direction!=0)scrolled=direction;
            }
        }
        base.WndProc(ref m);
    }
    public bool Read(out Point point,out bool held,out bool clicked,out int wheel) {
        var ci=new CursorInfo{size=Marshal.SizeOf(typeof(CursorInfo))};
        bool ok=GetCursorInfo(ref ci);
        point=ci.position;
        held=GetAsyncKeyState(1)<0 || GetAsyncKeyState(2)<0 || GetAsyncKeyState(4)<0;
        clicked=pressed; wheel=scrolled;
        pressed=false;scrolled=0;
        return ok && ci.flags==1;
    }
    public static float DisplayScale(Point point) {
        uint x,y;
        int status=GetDpiForMonitor(MonitorFromPoint(point,2),0,out x,out y);
        return status==0?Math.Max(1f,Math.Min(4f,x/96f)):1f;
    }
    void Free() {

        if(bitmap!=null) {bitmap.Dispose(); bitmap=null;}
        if(old!=IntPtr.Zero) SelectObject(dc,old);
        if(dib!=IntPtr.Zero) DeleteObject(dib);
        if(dc!=IntPtr.Zero) DeleteDC(dc);
        dc=dib=old=IntPtr.Zero;
    }
    void Prepare(int n) {
        if(bitmap!=null && bitmap.Width==n) return;
        Free();
        dc=CreateCompatibleDC(IntPtr.Zero);
        var hdr=new DibHeader{size=40,w=n,h=-n,planes=1,bits=32};
        IntPtr pixels;
        dib=CreateDIBSection(dc,ref hdr,0,out pixels,IntPtr.Zero,0);
        if(dib==IntPtr.Zero||dc==IntPtr.Zero) throw new InvalidOperationException("無法建立繪圖緩衝區。");
        old=SelectObject(dc,dib);
        bitmap=new Bitmap(n,n,n*4,PixelFormat.Format32bppPArgb,pixels);

    }
    public void ShowFrame(Motion model,float scale,byte alpha,bool show) {
        int half=(int)Math.Ceiling(94*scale);
        Prepare(half*2);
        sculpt.Render(model.Pose,bitmap,scale);


        var dst=new Point((int)Math.Round(model.X)-half,(int)Math.Round(model.Y)-half);
        var zero=Point.Empty;
        Size size=bitmap.Size;
        var blend=new Blend{alpha=alpha,format=1};
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,dc,ref zero,0,ref blend,2))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if(!visible&&show) {
            SetWindowPos(Handle,(IntPtr)(-1),0,0,0,0,0x53);
            visible=true;
        }
    }
    public void Hide() { if(visible) ShowWindow(Handle,0); visible=false; }
    public void Dispose() {
        Hide();
        if(WheelAvailable) {
            var device=new MouseDevice{page=1,usage=2,flags=1,target=IntPtr.Zero};
            RegisterRawInputDevices(ref device,1,Marshal.SizeOf(typeof(MouseDevice)));
        }
        DestroyHandle();
        Free();
    }
}
}
