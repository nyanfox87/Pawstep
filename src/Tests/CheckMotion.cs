using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Pawstep {
internal class CheckMotion {
    static readonly int FoxId=Catalog.IdOf(Sculpt.FoxGirl);
    static System.Collections.Generic.IEnumerable<int> ModelIds() {
        for(int index=0;index<Catalog.All.Length;index++)yield return index;
    }
    [DllImport("user32")] static extern int GetGuiResources(IntPtr process,int flag);
    static int Objects() { using(var p=Process.GetCurrentProcess()) return GetGuiResources(p.Handle,0); }
    static void Test(bool ok, string message) {
        if(!ok) { Console.WriteLine("FAIL: "+message); Environment.Exit(1); }
        Console.WriteLine("OK: "+message);
    }
    static void VerifySpeed(int character=0) {
        int legs=Catalog.All[character].Biped?2:4;
        string who=Catalog.All[character].Key+" ";
        double priorStride=0,priorHz=0,priorSweep=0;
        foreach(int px in new[]{70,180,350,600,950,1500,2400,3600}) {
            // Keep integer cursor movement at low speeds. Sample short sprint
            // contacts more often so consecutive planted frames can be checked.
            int sampleHz=px>=1500?240:60;
            var m=new Motion{Coat=character};
            var rect=new Rectangle(-40000,-40000,80000,80000);
            double sumStride=0,sumHz=0,drift=0,sweep=0;
            int cycles=0,anchors=0,count=0;
            double[] low=new double[4],high=new double[4];
            for(int i=0;i<6*sampleHz;i++){
                double time=i/(double)sampleHz;
                double x=m.X,y=m.Y;
                var was=(Paw[])m.Pose.paws.Clone();
                double angle=m.Pose.yaw,phase=m.Pose.step;
                m.Step(time,new Point(200+(int)Math.Round(px*time),500),rect,.73,false,false,0);
                if(i<2*sampleHz)continue;
                var p=m.Pose;
                sumStride+=p.stride;sumHz+=p.cadence;count++;
                if(p.step<phase)cycles++;
                for(int k=0;k<legs;k++){
                    Paw a=was[k],b=p.paws[k];
                    double home=legs==2?0:k<2?19:-17;
                    low[k]=Math.Min(low[k],b.z-home);high[k]=Math.Max(high[k],b.z-home);
                    if(a.planted&&b.planted) {
                        double dx=m.X-x+.73*(b.x*Math.Cos(p.yaw)+b.z*Math.Sin(p.yaw)-a.x*Math.Cos(angle)-a.z*Math.Sin(angle));
                        double dy=m.Y-y+.73*Motion.Tilt*(b.z*Math.Cos(p.yaw)-b.x*Math.Sin(p.yaw)-a.z*Math.Cos(angle)+a.x*Math.Sin(angle));
                        drift=Math.Max(drift,Math.Abs(dx)+Math.Abs(dy));anchors++;
                    }
                }
            }
            for(int k=0;k<legs;k++)sweep+=(high[k]-low[k])/legs;
            double hz=sumHz/count,stride=sumStride/count;
            Test(stride>priorStride&&hz>priorHz&&sweep>priorSweep-.3&&drift<.00001&&
                 Math.Abs(cycles/4.0-hz)<.26 && anchors>10,
                 String.Format(who+"{0} px/s: cycle distance {1:F1}px, {2:F2} Hz, paw range {3:F2}px, {4} consecutive contacts, drift {5:F6}px",
                 px,stride*.73,hz,sweep*.73,anchors,drift));
            priorStride=stride;priorHz=hz;priorSweep=sweep;
        }
        foreach(int hz in new[]{30,60,120}){
            var g=new Gait();
            var p=new Pose3D{yaw=0,run=1,coat=character};
            double drift=0;
            int n=0;
            for(int i=0;i<5*hz;i++) {
                double v=1500*(1-Math.Cos(i*Math.PI/hz));
                var was=(Paw[])p.paws.Clone();
                g.Update(p,1.0/hz,0,v/hz,0);
                for(int k=0;k<legs;k++) {
                    Paw a=was[k],b=p.paws[k];
                    if(a.planted&&b.planted){n++;drift=Math.Max(drift,Math.Abs(b.z-a.z+v/hz));}
                    if(Math.Abs(b.z)>53||Double.IsNaN(b.z))throw new Exception("paw limits");
                }
            }
            Test(n>0&&drift<.00001,who+"sprint/brake contact lock at "+hz+" Hz");
        }
    }
    static void VerifyStop(int hz,int character=0) {
        var bounds=new Rectangle(0,0,1920,1080);
        foreach(FollowSpeed mode in Enum.GetValues(typeof(FollowSpeed)))
        for(int dir=0;dir<8;dir++) {
            var m=new Motion{Coat=character,Speed=mode};
            double angle=dir*Math.PI/4;
            Point cursor=Point.Empty;
            for(int i=0;i<=hz;i++) {
                double r=390.0*i/hz;
                cursor=new Point(960+(int)Math.Round(r*Math.Sin(angle)),540+(int)Math.Round(r*Math.Cos(angle)));
                m.Step((double)i/hz,cursor,bounds,.73,false,false,0);
            }
            double x=m.X,y=m.Y,yaw=m.Pose.yaw,look=m.Pose.look;
            // Slow can still be chasing at the moment the pointer stops.
            // An ordinary, unbraked arrival should close only the remaining gap.
            if(mode==FollowSpeed.Slow) {
                for(int k=1;k<=hz/2;k++) {
                    double d0=Math.Pow(x-cursor.X,2)+Math.Pow(y-cursor.Y,2);
                    m.Step(1+(double)k/hz,cursor,bounds,.73,false,false,0);
                    x=m.X;y=m.Y;yaw=m.Pose.yaw;look=m.Pose.look;
                    double d1=Math.Pow(x-cursor.X,2)+Math.Pow(y-cursor.Y,2);
                    if(d1>d0+1e-5||d1<Math.Pow(56*.73,2)-1e-5||m.Pose.action==ActionKind.Brake)
                        throw new Exception("Bad slow approach");
                }
                if(Math.Abs(Math.Sqrt(Math.Pow(x-cursor.X,2)+Math.Pow(y-cursor.Y,2))-56*.73)>.1)
                    throw new Exception("Slow stopped before arrival");
            }
            for(int i=(mode==FollowSpeed.Slow?hz/2:0)+1;i<hz*7;i++) {
                m.Step(1+(double)i/hz,cursor,bounds,.73,false,false,0);
                if(m.X!=x||m.Y!=y||m.Pose.yaw!=yaw||m.Pose.look!=look)
                    throw new Exception("idle position or heading changed");
                if(i==hz&&m.Pose.action!=ActionKind.Sit)throw new Exception("did not settle");
            }
            if(m.Pose.action!=ActionKind.Nap)throw new Exception("did not nap");
            m.Step(8.01,new Point(cursor.X+150,cursor.Y),bounds,.73,false,false,0);
            if(m.Pose.action!=ActionKind.Trot)throw new Exception("did not resume");
        }
        Test(true,"8 directions: hold position and heading after arrival through nap, then resume at "+hz+" Hz");
    }
    static void VerifyFall(int hz,int character=0) {
        var m=new Motion{Coat=character};
        var area=new Rectangle(0,0,1920,1080);
        var other=new Rectangle(-1920,0,1920,1080);
        double t=0;
        for(int i=0;i<165;i++) {
            t=i/60.0;
            double a=t*Math.PI*2/.75;
            double px=m.X,py=m.Y;
            m.Step(t,new Point(900+(int)(115*Math.Cos(a)),460+(int)(115*Math.Sin(a))),area,.73,false,false,0);
            if(m.Pose.action==ActionKind.Dizzy) {
                Test(px==m.X && py==m.Y,"lock on first dizzy frame");
                break;
            }
        }
        Test(m.Pose.action==ActionKind.Dizzy,"fall begins");
        double x=m.X,y=m.Y;
        Point target=new Point(-1450,850);
        for(int i=1;i<hz*3;i++) {
            bool across=i>hz;
            m.Step(t+(double)i/hz,across?target:new Point(1900,20),across?other:area,across?1.1:.73,
                   i>10&&i<30,i==12,i==43?-1:0);
            if(m.X!=x||m.Y!=y||m.Pose.action!=ActionKind.Dizzy)throw new Exception("drift during fall at "+i);
        }
        Test(true,"position locked for 3 seconds including clicks, drag, wheel and monitor changes");
        double[] speed=new double[6];
        double peak=0;
        for(int i=0;i<hz*4;i++) {
            double ox=m.X,oy=m.Y;
            m.Step(t+3+(double)i/hz,target,other,1.1,false,false,0);
            double vx=m.X-ox,vy=m.Y-oy;
            double v=hz*Math.Sqrt(vx*vx+vy*vy);
            if(i==1)Test(m.Pose.action==ActionKind.Trot&&m.X<x&&x-m.X<2.0,"small first step");
            if(i%(hz/5)==0&&i/(hz/5)<6)speed[i/(hz/5)]=v;
            peak=Math.Max(peak,v);
            if(v>1650.01)throw new Exception("speed spike");
        }
        Test(speed[0]<1&&speed[1]<speed[2]&&speed[2]<speed[3]&&speed[3]<speed[4]&&speed[4]<speed[5]&&peak>1500,
             String.Format("return at {0} Hz, speeds at 0.2, 0.6, 1.0 seconds: {1:F1}, {2:F1}, {3:F1} px/s",hz,speed[1],speed[3],speed[5]));
        Test(m.Pose.action==ActionKind.Sit && Math.Abs(m.X-target.X)<70 && Math.Abs(m.Y-target.Y)<70,"catch up and sit");
    }
    static void Verify3D() {
        var rect=new Rectangle(0,0,1920,1080);
        foreach(int hz in new[]{30,60,120}) {
            foreach(int direction in new[]{-1,1}) {
                var m=new Motion();
                double fastTurn=0, high=0, low=0, spin=0, last=0;
                bool front=false,rear=false;
                for(int i=0;i<=hz*7;i++) {
                    double t=(double)i/hz;
                    double a=(direction==1?0:Math.PI)+direction*Math.PI*2*Math.Min(t/.75,3);
                    m.Step(t,new Point(800+(int)Math.Round(105*Math.Cos(a)),450+(int)Math.Round(105*Math.Sin(a))),rect,.73,false,false,0);
                    if(i>0) {
                        double angle=Motion.Wrap(m.Pose.yaw-last);
                        if(Math.Abs(angle)>17.01/hz)throw new Exception("Abrupt yaw");
                        spin+=Math.Abs(angle);
                    }
                    last=m.Pose.yaw;
                    if(m.Pose.action==ActionKind.Dizzy) {
                        if(fastTurn==0)fastTurn=t;
                    } else if(fastTurn==0) {
                        high=Math.Max(high,Math.Sin(last));low=Math.Min(low,Math.Sin(last));
                        front|=Math.Cos(last)>.82;rear|=Math.Cos(last)<-.82;
                    }
                }
                Test(fastTurn>1.74 && fastTurn<2.1 && m.Pose.action==ActionKind.Sit,
                     "spin and recover, direction="+direction+", "+hz+" Hz, dizzy at "+fastTurn.ToString("0.00")+"s");
                Test(spin>5 && front && rear && (high-low)>1.3,"continuous turn, front and rear visible");
            }
        }
        foreach(int loops in new[]{1,2}) {
            var m=new Motion();
            int hits=0;
            for(int i=0;i<=120;i++) {
                double a=2*Math.PI*Math.Min(i/35.0,loops);
                m.Step(i/60.0,new Point(800+(int)(103*Math.Cos(a)),500+(int)(103*Math.Sin(a))),rect,.73,false,false,0);
                if(m.Pose.action==ActionKind.Dizzy)hits++;
            }
            Test(hits==0,loops+" quick circle(s) do not trigger dizziness");
        }
        var slow=new Motion();
        int triggers=0;
        for(int i=0;i<=640;i++){
            double a=i*Math.PI/180;
            var pt=new Point(800+(int)Math.Round(100*Math.Cos(a)),450+(int)Math.Round(100*Math.Sin(a)));
            slow.Step(i/60.0,pt,rect,.73,false,false,0);
            if(slow.Pose.action==ActionKind.Dizzy)triggers++;
        }
        Test(triggers==0,"slow circles do not trigger dizziness");
        var turn=new Motion();
        for(int i=0;i<82;i++){
            turn.Step(i/60.0,new Point(500+Math.Abs(41-i)*6,550),rect,.73,false,false,0);
            if(turn.Pose.action==ActionKind.Dizzy)triggers++;
        }
        Test(triggers==0,"one reversal does not trigger dizziness");
        foreach(double yaw in new double[]{-Math.PI/2,Math.PI/2,0,Math.PI,1.01}) {
            Gait g=new Gait();
            var p=new Pose3D{yaw=yaw,speed=.45,run=1};
            int[] strides=new int[4],swings=new int[4];
            double drift=0;
            for(int i=0;i<150;i++){
                var was=(Paw[])p.paws.Clone();
                double dz=1.6;
                g.Update(p,1.0/60,dz*Math.Sin(yaw),dz*Math.Cos(yaw),0);
                for(int k=0;k<4;k++){
                    Paw a=was[k],b=p.paws[k];
                    if(a.planted&&b.planted) {
                        drift=Math.Max(drift,Math.Abs(b.z-a.z+dz)+Math.Abs(b.x-a.x)+Math.Abs(b.y));
                        strides[k]++;
                    }
                    if(!b.planted&&!a.planted&&i>0){
                        if(b.z<a.z-.00001)throw new Exception("backward swing");
                        if(b.y>5&&b.z>a.z)swings[k]++;
                    }
                }
            }
            Test(drift<.00001 && Array.TrueForAll(strides,k=>k>35)&&Array.TrueForAll(swings,k=>k>30),
                "4 paw anchors and forward swings at "+Math.Round(yaw*180/Math.PI)+" degrees, drift "+drift.ToString("F5"));
        }
    }

    static void VerifySpinLanding() {
        var field=new Rectangle(-2000,-1800,4000,3600);
        var renderer=new Sculpt();
        int frames=0;
        using(var img=new Bitmap(138,138,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
            foreach(int coat in ModelIds())foreach(int dir in new[]{-1,1}) {
                var m=new Motion{Coat=coat};
                double onset=-1,px=0,py=0,last=-1;
                for(int i=0;i<305;i++) {
                    double t=i/60.0,a=dir*t*Math.PI*2/.75;
                    double prior=m.Pose.yaw;
                    var point=new Point((int)Math.Round(112*Math.Cos(a)),(int)Math.Round(112*Math.Sin(a)));
                    m.Step(t,point,field,.73,false,false,0);
                    var p=m.Pose;
                    if(p.action!=ActionKind.Dizzy)continue;
                    if(onset<0){onset=t;px=m.X;py=m.Y;}
                    if(px!=m.X||py!=m.Y||p.progress<=last)throw new Exception("Moved during fall");
                    last=p.progress;
                    double change=Motion.Wrap(p.yaw-prior);
                    if(p.spinDirection!=-dir||dir*change>1e-6||Math.Abs(change)>17.01/60)
                        throw new Exception("Turn reversed during spin braking");
                    if(t-onset>.55&&Math.Abs(p.yaw)>.0001)throw new Exception("Still turning after sitting");
                    if(i%2!=0)continue;
                    renderer.Render(p,img,.73);frames++;
                    for(int x=0;x<138;x++){
                        if(img.GetPixel(x,0).A+img.GetPixel(x,137).A+img.GetPixel(0,x).A+img.GetPixel(137,x).A!=0)
                            throw new Exception("Clipped fall, coat "+coat+" phase "+p.progress);
                    }
                }
                if(last<.99||m.Pose.action==ActionKind.Dizzy)throw new Exception("Fall never finished");
            }
        }
        Test(true,frames+" fall frames: both spin directions, smooth stop, fixed anchor, full silhouette on all models");
    }

    static void VerifyDragTurns() {
        var field=new Rectangle(-2200,-1600,4400,3200);
        Point[] directions={new Point(1,0),new Point(1,-1),new Point(0,-1),new Point(-1,-1),
                            new Point(-1,0),new Point(-1,1),new Point(0,1),new Point(1,1),
                            new Point(-1,-1),new Point(1,1)};
        foreach(int coat in ModelIds())foreach(int hz in new[]{30,60,120}) {
            var m=new Motion{Coat=coat};
            var pos=new Point(-240,220);
            double t=0,dt=1.0/hz;
            m.Step(t,pos,field,.73,false,false,0);
            m.Step(t+=dt,pos,field,.73,true,true,0);
            if(m.Pose.action!=ActionKind.Swat)throw new Exception("Lost click action");
            foreach(Point v in directions) {
                for(int i=0;i<hz/2;i++) {
                    pos.Offset(v.X*360/hz,v.Y*360/hz);
                    double old=m.Pose.yaw;
                    m.Step(t+=dt,pos,field,.73,true,false,0);
                    if(Math.Abs(Motion.Wrap(m.Pose.yaw-old))>17.01*dt)throw new Exception("Abrupt drag turn");
                }
                double goal=Math.Atan2(v.X,v.Y/Motion.Tilt);
                if(m.Pose.action!=ActionKind.Grip||m.Pose.reach!=1||Math.Abs(Motion.Wrap(m.Pose.yaw-goal))>.005)
                    throw new Exception("Incorrect drag heading "+v+" at "+hz+" Hz");
                if((pos.X-m.X)*v.X+(pos.Y-m.Y)*v.Y<=0)throw new Exception("Leading the pointer during drag");
                double yaw=m.Pose.yaw,x=m.X,y=m.Y;
                for(int i=0;i<hz/5;i++) {
                    m.Step(t+=dt,pos,field,.73,true,false,0);
                    if(m.X!=x||m.Y!=y||m.Pose.yaw!=yaw||m.Pose.action!=ActionKind.Grip)
                        throw new Exception("Drift during drag pause");
                }
            }
            double end=m.Pose.yaw;
            m.Step(t+=dt,pos,field,.73,false,false,0);
            if(m.Pose.yaw!=end||m.Pose.action!=ActionKind.Sit)throw new Exception("Drag release changed pose");
        }
        Test(true,"Grip: 8 drag directions, reversals, pause and release on all models at 30/60/120 Hz");
        var fast=new Motion{Coat=FoxId};
        Point pt=new Point(0,0);
        fast.Step(0,pt,field,.73,false,false,0);
        fast.Step(.01,pt,field,.73,true,true,0);
        fast.Step(.03,new Point(2,1),field,.73,true,false,0);
        if(fast.Pose.action!=ActionKind.Swat)throw new Exception("Drag triggered on click jitter");
        pt=new Point(24,1);
        fast.Step(.05,pt,field,.73,true,false,0);
        double angle=fast.Pose.yaw;
        fast.Step(.07,pt,field,.73,false,false,0);
        Test(fast.Pose.action==ActionKind.Sit&&fast.Pose.yaw==angle,"Short drag does not replay a click on release");
        var edge=new Motion{Coat=FoxId};
        pt=new Point(field.Right-1,200);
        edge.Step(0,pt,field,1.2,false,false,0);
        for(int i=1;i<=60;i++) {
            pt.Offset(0,-3);
            edge.Step(i/60.0,pt,field,1.2,true,i==1,0);
        }
        Test(edge.Pose.action==ActionKind.Grip&&Math.Cos(edge.Pose.yaw)<-.999,
             "Drag faces up even when constrained at the right screen edge");
    }

    static void VerifySensitivity() {
        int sweeps=0;
        var field=new Rectangle(-5000,-5000,10000,10000);
        foreach(BrakeSensitivity level in Enum.GetValues(typeof(BrakeSensitivity)))
        foreach(FollowSpeed speed in Enum.GetValues(typeof(FollowSpeed)))foreach(int hz in new[]{30,60,120})
        foreach(int distance in new[]{20,40,80,150})for(int j=0;j<8;j++) {
            double a=j*Math.PI/4,dx=Math.Cos(a),dy=Math.Sin(a);
            var m=new Motion{Coat=FoxId,Speed=speed,Sensitivity=level};
            m.Reset();
            m.Step(0,Point.Empty,field,.73,false,false,0);
            m.X=-56*.73*dx;m.Y=-56*.73*dy;
            m.Pose.yaw=Math.Atan2(dx,dy/Motion.Tilt);
            bool skid=false;
            for(int i=1;i<=hz*2;i++) {
                double t=i/(double)hz,d=distance*Math.Min(1,t/.2);
                var pt=new Point((int)Math.Round(dx*d),(int)Math.Round(dy*d));
                m.Step(t,pt,field,.73,false,false,0);
                if(m.Pose.action==ActionKind.Brake) {
                    if(t<.20)throw new Exception("Skid while still moving "+level+" "+speed+" "+hz+" "+distance+" "+j+" "+t);
                    skid=true;
                }
            }
            sweeps++;
            int minimum=level==BrakeSensitivity.Highest?40:level==BrakeSensitivity.High?80:150;
            if(skid!=(distance>=minimum)||m.Pose.action!=ActionKind.Sit)
                throw new Exception("Wrong sensitivity "+level+" "+speed+" "+hz+" "+distance+" "+j);
        }
        Test(new Motion().Sensitivity==BrakeSensitivity.High,"Brake sensitivity: "+sweeps+" sweeps, three sensitivity levels independent of follow speed");
    }

    static void VerifyChase() {
        var field=new Rectangle(-12000,-12000,24000,24000);
        foreach(int hz in new[]{30,60,120})foreach(double dpi in new[]{1,1.5}) {
            double previousSpeed=0;
            foreach(int distance in new[]{240,900,1800}) {
                var m=new Motion{Coat=FoxId};
                m.Step(0,new Point(0,0),field,dpi,false,false,0,dpi);
                m.X=m.Y=0;
                var pt=new Point((int)((56+distance)*dpi),0);
                double last=0;
                for(int i=1;i<=3*hz;i++) {
                    double x=m.X;
                    m.Step((double)i/hz,pt,field,dpi,false,false,0,dpi);
                    double speed=(m.X-x)*hz/dpi;
                    if(speed<-.00001||m.X/dpi>distance+.00001||m.Y!=0)
                        throw new Exception("Chase overshoot");
                    if(i<=hz*2/5&&(speed<=last||m.Pose.action!=ActionKind.Trot))
                        throw new Exception("Did not build speed while behind");
                    if(i==hz*2/5) {
                        if(speed<previousSpeed+170||m.X/dpi>distance*.45)
                            throw new Exception("Speed did not depend on distance");
                        previousSpeed=speed;
                    }
                    if(m.Pose.action==ActionKind.Brake&&distance-m.X/dpi>230)
                        throw new Exception("Braked too far away");
                    last=speed;
                }
                if(Math.Abs(m.X/dpi-distance)>.05||m.Pose.action!=ActionKind.Sit)
                    throw new Exception("Failed to reach stationary cursor");
            }
        }
        Test(true,"Slow chase: continuous distance-dependent acceleration, no teleport or overshoot at 30/60/120 Hz");
        var turn=new Motion{Coat=FoxId};
        for(int i=0;i<=30;i++)turn.Step(i/60.0,new Point(i*40,0),field,1,false,false,0);
        double before=turn.X;
        turn.Step(31/60.0,new Point(-500,0),field,1,false,false,0);
        Test(turn.X<before&&before-turn.X<2,"Chase drops speed for a U-turn");
        foreach(bool wheel in new[]{false,true}) {
            var m=new Motion{Coat=FoxId};
            Point pt=new Point(1500,0);
            for(int i=0;i<=20;i++)m.Step(i/60.0,new Point(i*60,0),field,1,false,false,0);
            double x=m.X,y=m.Y;
            m.Step(.35,pt,field,1,false,!wheel,wheel?1:0);
            if(m.X!=x||m.Y!=y||m.Pose.action!=(wheel?ActionKind.Roll:ActionKind.Swat))
                throw new Exception("Action teleported across a long chase");
            for(int i=22;i<=210;i++)m.Step(i/60.0,pt,field,1,false,false,0);
            if(Math.Abs(Math.Sqrt(Math.Pow(pt.X-m.X,2)+m.Y*m.Y)-56)>.05||m.Pose.action!=ActionKind.Sit)
                throw new Exception("Interrupted pursuit never resumed");
        }
        Test(true,"Slow chase resumes after a click or roll without more pointer input");
    }

    static void VerifyFollowSpeed() {
        var area=new Rectangle(-7000,-7000,14000,14000);
        var speeds=(FollowSpeed[])Enum.GetValues(typeof(FollowSpeed));
        Test(speeds.Length==2 && Motion.SpeedNames.Length==2 &&
             Motion.SpeedNames[(int)FollowSpeed.Slow]=="慢" && Motion.SpeedNames[(int)FollowSpeed.Fast]=="快",
             "Two speed options: Slow and Fast");
        double[] x=new double[speeds.Length];
        foreach(FollowSpeed speed in speeds) {
            var m=new Motion{Speed=speed,Coat=FoxId};
            m.Reset();
            m.Step(0,new Point(56,0),area,1,false,false,0);
            m.X=m.Y=0;m.Pose.yaw=Math.PI/2;
            double expected=0;
            for(int i=1;i<=24;i++) {
                double gap=40*i-expected;
                expected+=gap*(1-Math.Min(Math.Exp(-23.0/60),110/gap));
                m.Step(i/60.0,new Point(56+40*i,0),area,1,false,false,0);
                if(speed==FollowSpeed.Fast&&Math.Abs(m.X-expected)>1e-6)
                    throw new Exception("Fast changed the original tracking curve");
            }
            x[(int)speed]=m.X;
        }
        Test(new Motion().Speed==FollowSpeed.Slow && x[0]<x[1]-85,
            String.Format("Speed choices: Slow (default) {0:F0}, Fast {1:F0} px after 400 ms",x[0],x[1]));
        foreach(FollowSpeed speed in speeds)foreach(int hz in new[]{30,60,120})
        foreach(int coat in ModelIds())for(int j=0;j<8;j++) {
            double a=j*Math.PI/4,dpi=j%2==0?1:1.5,scale=dpi*new[]{.50,.73,.96,1.20}[j%4];
            var m=new Motion{Coat=coat,Speed=speed,Shakes=false};
            Point pt=Point.Empty;
            for(int i=0;i<=hz/2;i++) {
                double d=2100*dpi*i/hz;
                pt=new Point((int)Math.Round(d*Math.Sin(a)),(int)Math.Round(d*Math.Cos(a)));
                m.Step(i/(double)hz,pt,area,scale,false,false,0,dpi);
                if(m.Pose.action==ActionKind.Brake)throw new Exception("Skid before the stop");
            }
            double prior=1e6,velocity=Double.MaxValue,phase=-1,yaw=0;
            for(int i=1;i<=2*hz;i++) {
                m.Step(.5+(double)i/hz,pt,area,scale,false,false,0,dpi);
                double dx=m.X-pt.X,dy=m.Y-pt.Y,d=Math.Sqrt(dx*dx+dy*dy)/scale;
                var p=m.Pose;
                if(d<55.99999||d>prior+.00001)throw new Exception("Coast overshot the dot");
                if(p.action==ActionKind.Brake) {
                    if(phase<0)yaw=p.yaw;
                    double v=(prior-d)*hz;
                    if(p.progress<=phase||p.yaw!=yaw||v>velocity+.001||p.brakePower<.4)
                        throw new Exception("Inconsistent sprint brake");
                    phase=p.progress;velocity=v;
                }
                if(phase>=.52&&(Math.Abs(d-56)>.00001||p.yaw!=yaw))throw new Exception("Drift after sprint");
                prior=d;
            }
            if(phase<.94||m.Pose.action!=ActionKind.Sit)throw new Exception("Missing sudden stop "+speed+" "+hz+" "+j);
        }
        Test(true,"Everyday brake: all speeds, all models, eight directions, display scaling and 30/60/120 Hz");
        foreach(FollowSpeed speed in speeds)foreach(int hz in new[]{30,60,120})
        foreach(BrakeSensitivity sensitivity in new[]{BrakeSensitivity.Standard,BrakeSensitivity.High})
        foreach(double taper in new[]{.05,.30}) {
            var m=new Motion{Coat=FoxId,Speed=speed,Sensitivity=sensitivity};
            bool skid=false;
            for(int i=0;i<2*hz;i++) {
                double t=(double)i/hz,u=Math.Max(0,Math.Min(t-.4,taper));
                double px=2100*(Math.Min(.4,t)+u-.5*u*u/taper);
                m.Step(t,new Point((int)Math.Round(px),0),area,.73,false,false,0);
                skid|=m.Pose.action==ActionKind.Brake;
            }
            // A long slow-mode pursuit can now brake on the runner's own
            // speed after a gentle release. Standard retains the old rule.
            bool sprint=sensitivity==BrakeSensitivity.High&&speed==FollowSpeed.Slow;
            if(skid!=(taper==.05||sprint))throw new Exception("Incorrect finish "+sensitivity+" "+speed+" "+hz+" "+taper);
        }
        Test(true,"Distinguish a flick with small tail samples from a gradual stop");
        foreach(FollowSpeed speed in speeds)foreach(int hz in new[]{30,60,120})
        for(int j=0;j<8;j++)foreach(int trial in new[]{0,1,2}) {
            var m=new Motion{Coat=FoxId,Speed=speed};
            double a=j*Math.PI/4,dpi=j%2==0?1:1.5;
            bool skid=false,finished=false;
            for(int i=0;i<hz*1.5;i++) {
                double t=(double)i/hz,u=Math.Min(1,t/(trial==2?.65:.20));
                // Same distance, with a hard stop, a short taper plus hand
                // jitter, or a slow move. Only the first two should brake.
                double d=150*dpi*(trial==0?u:u*u*(3-2*u));
                int nudge=trial==1&&u==1&&t<.32?i%2:0;
                Point pt=new Point((int)Math.Round(d*Math.Cos(a))+nudge,(int)Math.Round(d*Math.Sin(a)));
                m.Step(t,pt,area,.73*dpi,false,false,0,dpi);
                if(m.Pose.action==ActionKind.Brake) {
                    skid=true;
                    if(m.Pose.progress>.90)finished=true;
                }
            }
            if(skid!=(trial!=2)||skid!=finished||m.Pose.action!=ActionKind.Sit)
                Test(false,"Short flick sensitivity "+trial+" "+speed+" "+hz+" "+j+" "+skid+" "+finished+" "+m.Pose.action);
        }
        Test(true,"Short flicks: 150 px in 200 ms, with or without jitter, but no brake in 650 ms");
        foreach(FollowSpeed speed in speeds)
        foreach(ActionKind action in new[]{ActionKind.Trot,ActionKind.Swat,ActionKind.Grip,ActionKind.Roll}) {
            var m=new Motion{Speed=speed};
            Point pt=Point.Empty;
            double t=0;
            for(int i=0;i<90;i++) {
                pt.X=35*Math.Min(i,22);
                m.Step(t+=1.0/60,pt,area,.73,false,false,0);
                if(m.Pose.action==ActionKind.Brake&&m.Pose.progress>.15)break;
            }
            if(m.Pose.action!=ActionKind.Brake)throw new Exception("No ordinary skid");
            bool held=action==ActionKind.Grip;
            if(action==ActionKind.Trot)pt.Offset(5,-120);
            m.Step(t+=1.0/60,pt,area,.73,held,action==ActionKind.Swat,action==ActionKind.Roll?1:0);
            if(held) {
                pt.Offset(0,50);
                m.Step(t+=1.0/60,pt,area,.73,true,false,0);
            }
            if(m.Pose.action!=action)throw new Exception("Could not interrupt the skid");
            if(action==ActionKind.Trot) {
                m.Reset();m.Step(t+=1.0/60,pt,area,.73,false,false,0);
                if(m.Pose.action!=ActionKind.Sit||m.Speed!=speed)throw new Exception("Speed lost on reset");
            }
        }
        Test(true,"Mid-skid input interrupts immediately and the selected speed survives a reset");
    }

    static double TriggerFall(Motion m,Rectangle area,double scale) {
        for(int i=0;i<180;i++) {
            double t=i/60.0,a=t*Math.PI*2/.75;
            var pt=new Point((int)Math.Round(134*scale*Math.Cos(a)),(int)Math.Round(134*scale*Math.Sin(a)));
            m.Step(t,pt,area,scale,false,false,0);
            if(m.Pose.action==ActionKind.Dizzy)return t;
        }
        throw new Exception("Could not begin recovery");
    }
    static void VerifyBrakes() {
        var area=new Rectangle(-8000,-8000,16000,16000);
        foreach(int coat in ModelIds())foreach(int hz in new[]{30,60,120})
        foreach(int distance in new[]{200,1550})for(int j=0;j<8;j++) {
            double scale=hz==30?.5:hz==60?.73:1.2;
            var m=new Motion{Coat=coat};
            double t=TriggerFall(m,area,scale),a=j*Math.PI/4;
            var pt=new Point((int)Math.Round(m.X+distance*scale*Math.Sin(a)),(int)Math.Round(m.Y+distance*scale*Math.Cos(a)));
            m.Step(t+1.5,pt,area,scale,false,false,0);
            double last=distance+2,phase=-1,velocity=Double.MaxValue,yaw=0;
            bool settled=false;
            for(int i=0;i<=4*hz;i++) {
                m.Step(t+Motion.DizzyDuration+(double)i/hz,pt,area,scale,false,false,0);
                double x=m.X-pt.X,y=m.Y-pt.Y,d=Math.Sqrt(x*x+y*y)/scale;
                if(d<55.99999||d>last+.00001)throw new Exception("Brake overshoot");
                var p=m.Pose;
                if(p.action==ActionKind.Brake) {
                    if(phase<0)yaw=p.yaw;
                    double speed=(last-d)*hz;
                    if(p.progress<=phase||speed>velocity+.00001||p.yaw!=yaw)
                        throw new Exception("Brake reset, accelerated or turned");
                    phase=p.progress;velocity=speed;
                    if(phase>=.52)settled=true;
                }
                if(settled&&(Math.Abs(d-56)>.00001||p.yaw!=yaw))throw new Exception("Drift after skid");
                last=d;
            }
            if(m.Pose.action!=ActionKind.Sit||last>58.01||(distance==200?phase>=0:phase<.93))
                throw new Exception("Wrong brake for distance "+distance+" at "+hz+" Hz");
        }
        Test(true,"Braking: long sprints only, monotonic stop and steady recovery in 8 directions, all coats at 30/60/120 Hz");
        foreach(ActionKind next in new[]{ActionKind.Trot,ActionKind.Swat,ActionKind.Grip,ActionKind.Roll}) {
            var m=new Motion{Coat=FoxId};
            double t=TriggerFall(m,area,1);
            var pt=new Point(1800,10);
            m.Step(t+1.5,pt,area,1,false,false,0);
            t+=Motion.DizzyDuration;
            for(int i=0;i<240;i++) {
                m.Step(t+=1.0/60,pt,area,1,false,false,0);
                if(m.Pose.action==ActionKind.Brake&&m.Pose.progress>=.21)break;
            }
            if(m.Pose.action!=ActionKind.Brake)throw new Exception("No skid to interrupt");
            if(next==ActionKind.Trot)pt.Offset(120,100);
            bool grip=next==ActionKind.Grip;
            m.Step(t+=1.0/60,pt,area,1,grip,next==ActionKind.Swat,next==ActionKind.Roll?-1:0);
            if(grip) {
                pt.Offset(0,-22);
                m.Step(t+=1.0/60,pt,area,1,true,false,0);
            }
            if(m.Pose.action!=next)throw new Exception("Brake ignored "+next);
        }
        Test(true,"Move, click, drag and wheel interrupt the skid");
        var renderer=new Sculpt();
        using(var img=new Bitmap(188,188,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
            foreach(int coat in ModelIds())for(int j=0;j<8;j++)for(int frame=0;frame<=24;frame++) {
                double u=frame/24.0;
                var p=new Pose3D {coat=coat,action=ActionKind.Brake,yaw=j*Math.PI/4,time=.25+u,progress=u,brakePower=1};
                renderer.Render(p,img,1);
                for(int i=0;i<188;i++) {
                    if(img.GetPixel(0,i).A+img.GetPixel(187,i).A+img.GetPixel(i,0).A+img.GetPixel(i,187).A!=0)
                        throw new Exception("Clipped brake: coat "+coat+", yaw "+j+", t "+u);
                }
            }
        }
        Test(true,(Catalog.All.Length*200)+" braking frames fit the desktop layer, including tails and dust");
    }

    static void VerifyRolls() {
        foreach(int direction in new[]{1,-1}) {
            double clip=direction>0?.88:.96, start=direction>0?.20:.12;
            double contact=direction>0?.26:.30, duration=direction>0?.82:.78;
            Test(Math.Abs(Motion.RollTime(direction)-duration)<1e-8&&
                 Motion.RollProgress(direction,0)==0&&
                 Math.Abs(Motion.RollProgress(direction,start)*clip-contact)<1e-8&&
                 Math.Abs(Motion.RollProgress(direction,start+.30)*clip-contact-.30)<1e-8&&
                 Motion.RollProgress(direction,duration)>.99999,
                 (direction>0?"Front":"Back")+" roll: "+(start*1000)+" ms windup, original landing speed");
        }
        Test(Layer.WheelDirection(0x400,120)==1&&Layer.WheelDirection(0x400,unchecked((ushort)-120))==-1&&
             Layer.WheelDirection(0x400,1)==1&&Layer.WheelDirection(0x400,65535)==-1&&
             Layer.WheelDirection(0x800,120)==0&&Layer.WheelDirection(0x400,0)==0,
             "Signed vertical wheel input including high-resolution deltas");
        var field=new Rectangle(0,0,1920,1080);
        var pos=new Point(720,410);
        foreach(int coat in ModelIds())foreach(int dir in new[]{1,-1})foreach(int hz in new[]{30,60,120})
        foreach(int faceSign in new[]{1,-1}) {
            var m=new Motion{Coat=coat};
            m.Step(0,pos,field,.73,false,false,0);
            if(faceSign<0)m.Pose.yaw=Math.PI-m.Pose.yaw;
            double x=m.X,y=m.Y,face=m.Pose.yaw;
            double last=-1,second=-1;
            for(int i=0;i<=hz*2;i++) {
                double t=i/(double)hz;
                // Moving the wheel down should roll forward only when facing the viewer.
                int delta=(t<.16?-120*dir:t>=.31&&t<.41?120*dir:0)*faceSign;
                int turn=Layer.WheelDirection(0x400,unchecked((ushort)delta));
                m.Step(1+t,pos,field,.73,false,false,turn);
                var p=m.Pose;
                if(x!=m.X||y!=m.Y||face!=p.yaw)throw new Exception("Roll changed resting position or heading");
                if(t+.000001<Motion.RollTime(dir)){
                    if(p.action!=ActionKind.Roll||p.rollDirection!=dir||p.progress<=last)
                        throw new Exception("Interruption or reset while rolling");
                    last=p.progress;
                }else if(p.action==ActionKind.Roll&&p.rollDirection==-dir) {
                    if(second<0&&last<.94)throw new Exception("First roll cut short");
                    if(p.progress<=second)throw new Exception("Second roll reset");
                    second=p.progress;
                }
            }
            if(second<.94||m.Pose.action!=ActionKind.Sit)throw new Exception("Roll failed to settle");
            m.Rolls=false;
            m.Step(3.15,pos,field,.73,false,false,dir);
            if(m.Pose.action==ActionKind.Roll)throw new Exception("Roll switch ignored");
            m.Rolls=true;
            m.Step(3.4,pos,field,.73,true,true,-dir);
            if(m.Pose.action!=ActionKind.Swat)throw new Exception("Roll interrupted mouse click");
        }
        Test(true,"Facing-dependent wheel mapping and queued reversals on all models at 30/60/120 Hz");
        foreach(int side in new[]{-1,1})foreach(int wheel in new[]{-1,1}) {
            var m=new Motion{Coat=FoxId};
            m.Step(0,pos,field,.73,false,false,0);
            int[] degrees={0,89,91,116,90,88,72,90};
            int[] forwardWheel={-1,-1,-1,1,1,1,-1,-1};
            for(int j=0;j<degrees.Length;j++){
                m.Pose.yaw=side*degrees[j]*Math.PI/180;
                m.Step(1+j*2,pos,field,.73,false,false,wheel);
                if(m.Pose.action!=ActionKind.Roll||m.Pose.rollDirection!=wheel*forwardWheel[j])
                    throw new Exception("Side-on wheel mapping changed at "+degrees[j]);
                m.Step(2+j*2,pos,field,.73,false,false,0);
            }
        }
        Test(true,"Stable roll direction near both side views, including after turning back");
        foreach(int vertical in new[]{-1,1})foreach(int wheel in new[]{-1,1}) {
            var m=new Motion{Coat=FoxId};
            Point end=pos;
            for(int j=0;j<=60;j++) {
                end=new Point(pos.X,pos.Y+vertical*5*j);
                m.Step(j/60.0,end,field,.73,false,false,0);
            }
            m.Step(1.05,end,field,.73,false,false,wheel);
            if(vertical*Math.Cos(m.Pose.yaw)<.95||m.Pose.rollDirection!=-vertical*wheel)
                throw new Exception("Wrong roll direction after following the pointer");
        }
        Test(true,"Scroll after actual up and down cursor travel");
        var renderer=new Sculpt();
        using(var img=new Bitmap(188,188,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
            foreach(int coat in ModelIds())foreach(int dir in new[]{-1,1})
            for(int j=0;j<8;j++)for(int frame=0;frame<=24;frame++) {
                double u=frame/24.0;
                var p=new Pose3D {coat=coat,action=ActionKind.Roll,yaw=j*Math.PI/4,time=.23+u,
                    look=.46,progress=u,rollDirection=dir};
                renderer.Render(p,img,1);
                for(int i=0;i<188;i++) {
                    if(img.GetPixel(0,i).A+img.GetPixel(187,i).A+img.GetPixel(i,0).A+img.GetPixel(i,187).A!=0)
                        throw new Exception("Clipped roll: coat "+coat+", yaw "+j+", direction "+dir+", t "+u);
                }
            }
        }
        Test(true,(Catalog.All.Length*400)+" roll frames fit the desktop layer across 8 directions");
    }

    [STAThread] public static void Main() {
        VerifyDragTurns();
        VerifySensitivity();
        VerifyFollowSpeed();
        VerifyChase();
        VerifyBrakes();
        VerifyRolls();
        VerifySpinLanding();
        var fox=new Motion{Coat=FoxId};
        var field=new Rectangle(0,0,3200,1600);
        int[] steps=new int[2];int last=-1,alternating=0;
        for(int i=0;i<240;i++){
            fox.Step(i/60.0,new Point(180+i*4,740),field,.73,false,false,0);
            if(i<60)continue;
            for(int j=0;j<2;j++) {
                var foot=fox.Pose.paws[j];
                if(foot.planted){
                    steps[j]++;
                    if(last!=j){last=j;alternating++;}
                }
            }
        }
        Test(steps[0]>20&&steps[1]>20&&alternating>10&&fox.Pose.coat==FoxId,"Fox alternating biped gait");
        var renderer=new Sculpt();
        using(var sprite=new Bitmap(188,188,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
            for(int i=0;i<128;i++){
                double u=(i/8)/16.0;
                var state=(ActionKind)(i%8);
                var pose=new Pose3D {action=state,coat=FoxId,progress=u,time=u*3,yaw=u*2*Math.PI,step=u,look=.38,bank=.14};
                if(state==ActionKind.Trot)pose.run=1;
                if(state==ActionKind.Swat||state==ActionKind.Grip)pose.reach=1;
                if(state==ActionKind.Nap)pose.nap=1;
                renderer.Render(pose,sprite,1);
                for(int x=0;x<188;x++){
                    if(sprite.GetPixel(x,0).A+sprite.GetPixel(x,187).A+sprite.GetPixel(0,x).A+sprite.GetPixel(187,x).A>0)
                        throw new Exception("Clipped sprite: "+state+" direction "+u);
                }
            }
        }
        Test(true,"Fox action silhouettes fit the window");
        foreach(int id in ModelIds()) VerifySpeed(id);
        Verify3D();
        foreach(int hz in new[]{30,60,120})foreach(int id in ModelIds()) {
            VerifyStop(hz,id); VerifyFall(hz,id);
        }
        var motion=new Motion();
        var bounds=new Rectangle(0,0,1920,1080);
        Point pos=new Point(500,300);
        motion.Step(0,pos,bounds,.62,false,false,0);
        Test(motion.Pose.action==ActionKind.Sit,"rest");
        motion.Step(5.01,pos,bounds,.62,false,false,0);
        Test(motion.Pose.action==ActionKind.Nap,"nap at 5s");
        pos.X+=155;
        motion.Step(5.03,pos,bounds,.62,false,false,0);
        Test(motion.Pose.action==ActionKind.Trot && motion.Pose.yaw>-.55 && motion.X<pos.X,"begin turn to the right");
        pos.X-=250;
        motion.Step(5.05,pos,bounds,.62,false,false,0);
        Test(motion.Pose.action==ActionKind.Trot && motion.Pose.yaw<0 && motion.X>pos.X,"turn left");
        motion.Step(5.07,pos,bounds,.62,true,true,0);
        Test(motion.Pose.action==ActionKind.Swat,"pounce");
        pos.X-=30;
        motion.Step(5.09,pos,bounds,.62,true,false,0);
        Test(motion.Pose.action==ActionKind.Grip,"hold and drag");
        motion.Step(5.20,pos,bounds,.62,false,false,1);
        Test(motion.Pose.action==ActionKind.Roll,"roll");
        for(int i=0;i<11;i++){
            pos.X+=i%2==0?130:-130;
            motion.Step(6.0+i*.085,pos,bounds,.62,false,false,0);
            if(i==6)Test(motion.Pose.action!=ActionKind.Dizzy,"brief shaking ignored");
        }
        Test(motion.Pose.action==ActionKind.Dizzy,"shake");
        foreach(int x in new int[]{-1920,-1}) foreach(int y in new int[]{0,1079}) {
            motion.Reset();
            motion.Step(10,new Point(x,y),new Rectangle(-1920,0,1920,1080),1.34,false,false,0);
            Test(motion.X< -60 && motion.X> -1860 && motion.Y>55 && motion.Y<1025,"screen corner "+x+","+y);
        }
        using(var layer=new Layer()) {
            Test(layer.WheelAvailable,"mouse event registration");
            Point cursor; bool down,click;int wheel;
            layer.Read(out cursor,out down,out click,out wheel);
            Test(Layer.DisplayScale(cursor)>=1,"screen scale");
            var sw=Stopwatch.StartNew();
            int before=Objects();
            for(int i=0;i<480;i++) {
                float scale=.42f+.2f*((i/11)%5);
                motion.Pose.action=(ActionKind)(i%8); motion.Pose.time=i*.017;
                motion.Pose.progress=(i%20)*.05; motion.Pose.coat=(i/8)%Catalog.All.Length; motion.Pose.yaw=i*.06;
                layer.ShowFrame(motion,scale,255,false);
            }
            int after=Objects();
            Test(after-before<8,"480 hidden frames, GDI object change "+(after-before)+", elapsed "+sw.ElapsedMilliseconds+" ms");
        }
        if(Environment.GetCommandLineArgs().Length>1) {
            Application.EnableVisualStyles();
            using(var demo=new Desktop()) using(var timer=new Timer{Interval=140}) {
                int step=0;
                timer.Tick+=delegate{
                    if(++step==3) demo.ExitThread();
                    else demo.Toggle();
                };
                timer.Start(); Application.Run(demo);
            }
            Test(true,"start, pause, resume, exit");
        }
    }
}
}
