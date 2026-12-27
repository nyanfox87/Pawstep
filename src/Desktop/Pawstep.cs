using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("Pawstep")]
[assembly: AssemblyDescription("Pawstep · 互動滑鼠夥伴")]
[assembly: AssemblyProduct("Pawstep")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyCopyright("Copyright (c) 2026 nyanfox87")]

namespace Pawstep {
internal sealed class Desktop : ApplicationContext {
    readonly Layer layer;
    readonly Motion motion = new Motion();
    readonly Timer timer = new Timer();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly NotifyIcon tray;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly Icon icon;
    readonly ToolStripMenuItem pause = new ToolStripMenuItem("暫停跟隨");
    readonly float[] scales={.5f,.73f,.96f,1.2f};
    int size=1;
    bool paused, fade=true;
    double lastPaint=-10, lastDisplay=-10;
    float dpi=1,paintScale;
    Rectangle bounds;
    Point lastPoint;
    ActionKind lastPose;
    ToolStripMenuItem Pick(string name,string[] items,int initial,Action<int> update) {
        var root=new ToolStripMenuItem(name);
        for(int i=0;i<items.Length;i++) {
            int id=i;
            var child=new ToolStripMenuItem(items[i]){Checked=i==initial};
            child.Click+=delegate{
                foreach(ToolStripMenuItem other in root.DropDownItems) other.Checked=other==child;
                update(id);
                motion.Reset(); lastPaint=-10;
            };
            root.DropDownItems.Add(child);
        }
        return root;
    }
    ToolStripMenuItem Switch(string label,bool on,Action<bool> update) {
        var item=new ToolStripMenuItem(label){Checked=on,CheckOnClick=true};
        item.CheckedChanged+=delegate{ update(item.Checked); lastPaint=-10; };
        return item;
    }
    public Desktop() {
        layer=new Layer();
        icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        menu.ShowImageMargin=false;
        menu.ShowCheckMargin=true;
        menu.Items.Add(new ToolStripMenuItem("Pawstep   角色設定") {Enabled=false});
        menu.Items.Add(new ToolStripSeparator());
        motion.Coat=Catalog.Default;
        menu.Items.Add(Pick("角色",Catalog.Names,motion.Coat,delegate(int value){motion.Coat=value;}));
        menu.Items.Add(Pick("大小",new[]{"小","中","大","特大"},size,delegate(int value){size=value;}));
        menu.Items.Add(Pick("速度",Motion.SpeedNames,(int)motion.Speed,delegate(int value){motion.Speed=(FollowSpeed)value;}));
        menu.Items.Add(Pick("急煞靈敏度",new[]{"標準","高","最高"},(int)motion.Sensitivity,
            delegate(int value){motion.Sensitivity=(BrakeSensitivity)value;}));
        var moves=new ToolStripMenuItem("動作");
        moves.DropDownItems.Add(Switch("點擊揮手或拍爪、拖曳抓住",true,delegate(bool v){motion.Clicks=v;}));
        var wheel=Switch("滾輪翻滾（依角色朝向）",layer.WheelAvailable,delegate(bool v){motion.Rolls=v;});
        wheel.Enabled=layer.WheelAvailable;
        moves.DropDownItems.Add(wheel);
        moves.DropDownItems.Add(Switch("連續快速繞圈或甩動會頭暈",true,delegate(bool v){motion.Shakes=v;}));
        moves.DropDownItems.Add(Switch("靜止五秒後睡覺",true,delegate(bool v){motion.Sleeps=v;}));
        menu.Items.Add(moves);
        menu.Items.Add(Switch("睡著時半透明",true,delegate(bool v){fade=v;}));
        menu.Items.Add(new ToolStripSeparator());
        pause.Click+=delegate{Toggle();};
        menu.Items.Add(pause);
        menu.Items.Add("關於與授權",null,delegate{About.Show();});
        menu.Items.Add("結束 Pawstep",null,delegate{ExitThread();});
        tray=new NotifyIcon {Icon=icon,Text="Pawstep · 右鍵設定，按兩下暫停",ContextMenuStrip=menu,Visible=true};
        tray.DoubleClick+=delegate{Toggle();};
        timer.Interval=10;
        timer.Tick+=Tick;
        timer.Start();
    }
    internal void Toggle() {
        paused=!paused;
        pause.Text=paused?"繼續跟隨":"暫停跟隨";
        tray.Text=paused?"Pawstep · 已暫停，按兩下繼續":"Pawstep · 右鍵設定，按兩下暫停";
        if(paused) {timer.Stop(); layer.Hide();}
        else {Point pos;bool held,click;int wheel;layer.Read(out pos,out held,out click,out wheel);motion.Reset(); timer.Start();}
    }
    void Tick(object sender,EventArgs ev) {
        Point point;
        bool held,click;int wheel;
        bool visible=layer.Read(out point,out held,out click,out wheel);
        if(!visible||menu.Visible) {layer.Hide(); motion.Reset(); lastPaint=-10;return;}
        double now=clock.Elapsed.TotalSeconds;
        if(!bounds.Contains(point)||now-lastDisplay>1) {
            bounds=Screen.FromPoint(point).Bounds;
            dpi=Layer.DisplayScale(point);
            lastDisplay=now;
        }
        float scale=scales[size]*dpi;
        motion.Step(now,point,bounds,scale,held,click,wheel,dpi);
        ActionKind pose=motion.Pose.action;
        bool nap=pose==ActionKind.Nap;
        if(pose==lastPose && point==lastPoint && now-lastPaint<(nap?.060:pose==ActionKind.Sit?.032:.008)) return;
        lastPoint=point;
        lastPose=pose;
        lastPaint=now;
        if(pose!=ActionKind.Dizzy || paintScale<=0)paintScale=scale;
        layer.ShowFrame(motion,paintScale,(byte)(nap&&fade?140:255),true);
    }
    protected override void Dispose(bool disposing) {
        if(disposing) {
            timer.Stop(); timer.Dispose();
            tray.Visible=false; tray.Dispose();
            icon.Dispose(); menu.Dispose(); layer.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal class Program {
    [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("shcore")] static extern int SetProcessDpiAwareness(int value);
    [STAThread] public static void Main(string[] args) {
        try {if(!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDpiAwareness(2);}
        catch(EntryPointNotFoundException) { SetProcessDpiAwareness(2); }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length==1 && args[0]=="--license"){About.Show();return;}
        if(args.Length!=1 || args[0]!="--keep-cursor") {
            DotLauncher.Run(args.Length==1 && args[0]=="--verify");
            return;
        }
        bool owner;
        using(var mutex=new System.Threading.Mutex(true,DotLauncher.InstanceName,out owner)) {
            if(!owner) {
                MessageBox.Show("Pawstep 已經在執行。請在工作列通知區域找到 Pawstep 的貓臉圖示，按右鍵開啟選單。","Pawstep");
                return;
            }
            using(var app=new Desktop()) Application.Run(app);
            mutex.ReleaseMutex();
        }
    }
}
}
