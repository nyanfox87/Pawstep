using System;
using System.Drawing;

namespace Pawstep {
internal struct Paw {
    // In the model frame: right, up and forward.
    internal double x,y,z;
    internal bool planted;
}
internal sealed class Pose3D {
    internal readonly Paw[] paws=new Paw[4];
    public ActionKind action;
    public double time, yaw, look, bank, step, speed, bound, stride, cadence, stance, run, nap, progress, reach, brakePower;
    public int coat,rollDirection,spinDirection;
}

// Feet are carried in the world ground plane. The stance anchor is kept fixed
// while the shoulders rotate above it. Swing is a lifted, toe-first recovery.
internal sealed class Gait {
    readonly double[] worldX=new double[4],worldZ=new double[4],startX=new double[4],
        startZ=new double[4],liftAt=new double[4],lastPhase=new double[4];
    readonly bool[] contact=new bool[4];
    bool init;
    double phase,gallop;
    public void Clear(){ init=false; phase=gallop=0; }
    internal static double Clamp(double x,double a,double b){return Math.Min(b,Math.Max(a,x));}
    public void Update(Pose3D p,double dt,double dx,double dz,double spin) {
        double sin=Math.Sin(p.yaw),cos=Math.Cos(p.yaw);
        double distance=Math.Sqrt(dx*dx+dz*dz);
        double path=Math.Max(distance,Math.Abs(spin)*15);
        double v=path/dt;
        // Distance per complete gait cycle. Let fast runs cover extra distance
        // in flight, instead of scaling down the actual movement of a planted paw.
        bool biped=Catalog.All[p.coat].Biped;
        double stride=biped?37+30*v/(v+225)+v/7.36:39+30*v/(v+215)+v/7.9;
        double advance=Math.Min(.32,path/stride);
        double target=Clamp((v-245)/495,0,1);
        target=target*target*(3-2*target);
        double shift=Clamp((target-gallop)*(1-Math.Exp(-dt*15)),-advance*1.3,advance*1.3);
        gallop+=shift;
        phase=(phase+advance)%1;
        p.step=phase;
        p.bound=gallop;
        p.stride=stride;
        p.cadence=advance/dt;
        double reach=biped?8.1+8.7*v/(v+450):9.8+17.5*v/(v+465);
        double duty=Math.Min(.61,2*reach/stride);
        p.stance=init?p.stance+(duty-p.stance)*(1-Math.Exp(-dt*18)):duty;
        for(int i=0;i<(biped?2:4);i++) {
            double side=i%2==0?-1:1;
            bool front=i<2;
            double x0=biped?side*5.82:side*(front?10:11.4),z0=biped?0:front?19:-17;
            // Cross-diagonal trot to a double-suspension gallop. Interpolate
            // each paw's timing so acceleration never resets the gait.
            double offset=biped?i*.5:i==0?0:i==1?.5-.416*gallop:i==2?.555+.018*gallop:.055+.435*gallop;
            double t=(phase+offset)%1;
            bool landing=!init||t<lastPhase[i]-.000001;
            double x=cos*(worldX[i]-dx)-sin*(worldZ[i]-dz);
            double z=sin*(worldX[i]-dx)+cos*(worldZ[i]-dz);
            double y=0;
            bool planted=t<duty && (landing||contact[i]);
            if(planted && landing) {
                x=x0;
                z=z0+reach-t*stride;
            }
            // Lift early rather than dragging a paw past its reachable range.
            if(planted&&(Math.Abs(x-x0)>(biped?4.25:10)||Math.Abs(z-z0)>reach+2.3))planted=false;
            if(!planted) {
                if(landing||contact[i]) {
                    startX[i]=landing?x0:Clamp(x,x0-10,x0+10);
                    startZ[i]=landing?z0-reach:Clamp(z,z0-reach-2,z0+reach);
                    liftAt[i]=Math.Min(t,duty);
                    if(landing)liftAt[i]=duty;
                }
                double u=Clamp((t-liftAt[i])/(1-liftAt[i]),0,1);
                double forward=u*u*(3-2*u);
                double lift=Math.Sin(Math.PI*u);
                x=startX[i]+(x0-startX[i])*forward+side*1.9*lift;
                z=startZ[i]+(z0+reach-startZ[i])*forward;
                // A visible recoil and extension while airborne keeps the
                // running silhouette readable even at one-frame stance times.
                z-=(biped?1.72:2.9)*gallop*Math.Sin(2*Math.PI*u)*lift*lift;
                y=(biped?6.45+4.7*p.speed:8.5+6.3*p.speed+2.4*gallop)*lift*(1+.15*Math.Cos(Math.PI*u));
            }
            worldX[i]=x*cos+z*sin;
            worldZ[i]=z*cos-x*sin;
            contact[i]=planted;
            lastPhase[i]=t;
            p.paws[i]=new Paw{x=x,y=y,z=z,planted=planted};
        }
        init=true;
    }
}

// Integrate signed changes of tangent over a short sliding window. Ignore
// subpixel jitter, direction changes over a long pause and desktop warps.
internal sealed class SpinDetector {
    struct Turn {public double time,angle,length;}
    readonly Turn[] samples=new Turn[512];
    int write,count;
    bool started, tangent;
    internal int Direction {get; private set;}
    double prevX,prevY,heading,lastTime;
    public void Clear(){count=write=0;started=tangent=false;}
    public bool Push(double now,double x,double y,double scale) {
        double dx=x-prevX,dy=y-prevY;
        double length=Math.Sqrt(dx*dx+dy*dy)/scale;
        if(!started||now-lastTime>.27||length>700) {
            Clear(); started=true;prevX=x;prevY=y;lastTime=now;
            return false;
        }
        if(length<12)return false;
        double dir=Math.Atan2(dy,dx);
        double turn=tangent?Motion.Wrap(dir-heading):0;
        heading=dir;tangent=true;prevX=x;prevY=y;lastTime=now;
        samples[write]=new Turn{time=now,angle=turn,length=length};
        write=(write+1)%samples.Length;
        count=Math.Min(count+1,samples.Length);
        double sum=0,total=0,path=0,zigzag=0,leg=0;
        int reversals=0;
        for(int j=0;j<count;j++) {
            Turn a=samples[(write+samples.Length-1-j)%samples.Length];
            if(now-a.time>2.5)break;
            sum+=a.angle;total+=Math.Abs(a.angle);path+=a.length;
            if(now-a.time<1.20) {
                zigzag+=a.length;leg+=a.length;
                if(Math.Abs(a.angle)>2.48) {
                    if(leg>68)reversals++;
                    leg=0;
                }
            }
        }
        // Require a sustained, mostly one-way spin or a deliberate shake.
        bool circle=Math.Abs(sum)>2.35*2*Math.PI && Math.Abs(sum)>.77*total && path>820 && reversals==0;
        if(circle || (reversals>=8 && zigzag>900)) {
            // Cursor angle grows clockwise in screen space, local yaw the other way.
            Direction=circle?-Math.Sign(sum):0;
            Clear();return true;
        }
        return false;
    }
}

internal enum FollowSpeed { Slow, Fast }
internal enum BrakeSensitivity { Standard, High, Highest }
internal sealed class Motion {
    internal static readonly string[] SpeedNames={"慢","快"};
    public FollowSpeed Speed=FollowSpeed.Slow;
    public bool Rolls=true,Shakes=true,Sleeps=true,Clicks=true;
    public int Coat;
    public double X,Y;
    public const double Tilt=.54;
    public readonly Pose3D Pose=new Pose3D();
    readonly Gait gait=new Gait();
    readonly SpinDetector turns=new SpinDetector();
    double previous=-1,idleSince,tap=-10,roll=-10,dizzy=-10,prevWheel=-1;
    bool wasHeld,heldDrag,catchUp;
    int queuedRoll,lastWheel;
    bool facingViewer=true;
    const double FrontClip=.88, FrontWindup=.26, FrontStart=.20;
    const double BackClip=.96, BackWindup=.30, BackStart=.12;
    internal static double RollTime(int dir) {
        return dir<0?BackClip-BackWindup+BackStart:FrontClip-FrontWindup+FrontStart;
    }
    internal static double RollProgress(int dir,double elapsed) {
        double clip=dir<0?BackClip:FrontClip;
        double start=dir<0?BackStart:FrontStart;
        // Only shorten the windup. The speed returns smoothly to 1x at
        // shoulder contact and remains unchanged through landing.
        double u=C(elapsed/start,0,1);
        double clipTime=elapsed+(clip-RollTime(dir))*u*(2-u);
        return C(clipTime/clip,0,1);
    }
    void BeginRoll(double now,int direction) {
        Pose.rollDirection=direction;roll=now;tap=-10;catchUp=false;queuedRoll=0;
    }
    internal const double DizzyDuration=3.0;
    double fallYaw,fallArc,brakingTime;
    void BeginFall(double now) {
        dizzy=now;roll=tap=-10;catchUp=true;braking=false;returnPeak=0;
        fallYaw=Pose.yaw;
        fallArc=Wrap(-fallYaw);
        int direction=turns.Direction;
        // Keep the last turn's momentum instead of snapping back to the front.
        // For a shake there is no sustained rotation, so take the shorter arc.
        if(direction!=0&&fallArc*direction<0)fallArc+=direction*2*Math.PI;
        Pose.spinDirection=direction!=0?direction:(fallArc<0?-1:1);
        brakingTime=Math.Max(.21,Math.Abs(fallArc)*.083);
    }
    // Use logical screen pixels for pointer speed. Resizing the character
    // should not change which mouse gestures qualify as a sudden stop.
    public BrakeSensitivity Sensitivity=BrakeSensitivity.High;
    double SuddenStop {get {return Sensitivity==BrakeSensitivity.Standard?540:Sensitivity==BrakeSensitivity.High?270:160;}}
    double FlickWindow {get {return Sensitivity==BrakeSensitivity.Standard?.12:Sensitivity==BrakeSensitivity.High?.16:.20;}}
    double StopTolerance {get {return Sensitivity==BrakeSensitivity.Standard?4:Sensitivity==BrakeSensitivity.High?8:11;}}
    double pointerVX,pointerVY,burstPeak,readyUntil=-1,stopSpeed,stopSince,runStart=-1;
    Point stopAnchor;
    bool finishing;
    void ClearRun() {
        pointerVX=pointerVY=burstPeak=stopSpeed=0;
        runStart=readyUntil=-1;
        finishing=false;
    }
    void TrackRun(Point cursor,Point delta,double now,double dt,double dpi,bool justStopped,double gapPixels) {
        // Allow tiny adjustments at the end of the flick, including while the
        // runner is still closing a large gap. A deliberate move cancels it.
        if(stopSpeed>0 && Len(cursor.X-stopAnchor.X,cursor.Y-stopAnchor.Y)<=StopTolerance*dpi)return;
        bool moved=delta.X!=0||delta.Y!=0;
        if(!moved && !finishing && now-lastMove>FlickWindow) {ClearRun();return;}
        if(moved) {
            if(stopSpeed>0 && Sensitivity!=BrakeSensitivity.Standard)ClearRun();
            if(runStart<0)runStart=now-dt;
            finishing=false;stopSpeed=0;
        }
        bool tiny=moved && Len(delta.X,delta.Y)<=C(90*dt,1.5,2.5)*dpi;
        // At low speeds a steady glide can also advance by one pixel per
        // frame. Count that as jitter only if it opposes the current motion.
        if(tiny && Sensitivity!=BrakeSensitivity.Standard && burstPeak<540 &&
           delta.X*pointerVX+delta.Y*pointerVY>0)tiny=false;
        if((justStopped||tiny) && Pose.action==ActionKind.Trot) {
            // A short sweep needs less speed than a sustained glide.
            // Keep the latter from braking on every routine stop.
            bool quick=Sensitivity!=BrakeSensitivity.High||now-dt-runStart<=.36||burstPeak>=430;
            if(quick && now-dt<=readyUntil && gapPixels>=(Sensitivity==BrakeSensitivity.Standard?4:1.5)) {
                stopSpeed=burstPeak;
                stopAnchor=cursor;
                stopSince=tiny?now:now-dt;
            }
            // A long run can still need a few strides after a gentle finish.
            finishing=stopSpeed>0 || (justStopped && Speed==FollowSpeed.Slow && gapPixels>10);
        }
        pointerVX=Damp(pointerVX,delta.X/(dt*dpi),dt,29);
        pointerVY=Damp(pointerVY,delta.Y/(dt*dpi),dt,29);
        double speed=Len(pointerVX,pointerVY);
        burstPeak=Math.Max(speed,burstPeak*Math.Exp(-dt*1.25));
        // Remember a flick briefly. Only renew near the peak so a
        // gradual slowdown doesn't keep rearming the brake all the way down.
        if(speed>=SuddenStop && speed>=.88*burstPeak)readyUntil=now+FlickWindow;
    }
    // Velocity is stored in logical screen pixels per second, independent
    // of sprite size. Keep the part that points along the new chase line.
    // A sharp reversal should cost speed instead of flipping a full sprint.
    double chaseVX,chaseVY;
    double ChaseLag(double dt,double dx,double dy,double dpi) {
        double length=Len(dx,dy);
        double d=length/dpi;
        if(d<.05) {chaseVX=chaseVY=0;return 0;}
        double ux=dx/length,uy=dy/length;
        double start=Math.Max(24,chaseVX*ux+chaseVY*uy);
        double acceleration=520+1.65*d;
        double end=start+acceleration*dt;
        double step=(start+end)*.5*dt;

        // Leave room for a smooth arrival. Integrate the final deceleration
        // over this tick, including a partial tick when reaching the dot.
        double decel=stopSpeed>0?3800:2250;
        double maxEntry=Math.Sqrt(2*decel*d);
        double time=Math.Min(dt,maxEntry/decel);
        double limit=time*(maxEntry-.5*decel*time);
        step=Math.Min(step,Math.Min(d,limit));
        end=Math.Min(end,Math.Sqrt(2*decel*(d-step)));
        chaseVX=ux*end;chaseVY=uy*end;
        return 1-step/d;
    }
    // Fast uses the shorter trail. Special actions keep their own response.
    double FollowLag(double dt,double rate,double gap,bool ordinary) {
        if(gap<.25)return 0;
        double trail=ordinary && Speed==FollowSpeed.Fast?110:150;
        return gap>900?0:Math.Min(Math.Exp(-dt*rate),trail/gap);
    }

    const double RampDuration=1.35, SettleTime=.32;
    bool braking,brakeFromFall;
    double returnPeak,brakeStart,brakeDuration,fromX,fromY,stopX,stopY,lastMove,brakeShape,runSpeed;
    Point brakeCursor;
    static double SkidDuration(double strength) {return .19+.055*strength;}
    void StartBrake(double start,double speed,double gap,double destX,double destY,Point cursor,double strength) {
        brakeFromFall=catchUp;
        catchUp=false;braking=true;
        ClearRun();
        brakeStart=start;
        // A normal sprint has less room than a return from a fall. Give the
        // heels enough time to plant even with a short remaining distance.
        brakeDuration=brakeFromFall?1.5*gap/speed:SkidDuration(strength);
        brakeShape=brakeFromFall?.5:2-C(speed*brakeDuration/gap,1.5,2.8);
        fromX=X;fromY=Y;stopX=destX;stopY=destY;
        brakeCursor=cursor;Pose.brakePower=strength;
    }
    void BrakeStep(double now) {
        // Cubic easing matches entry speed within monotone braking limits,
        // always reaching the rest point at zero speed without overshoot.
        double u=C((now-brakeStart)/brakeDuration,0,1);
        double remaining=(1-u)*(1-u)*(1+brakeShape*u);
        X=stopX+(fromX-stopX)*remaining;
        Y=stopY+(fromY-stopY)*remaining;
    }
    Point last,down;
    double dragAnchorX,dragAnchorY;
    double home=1;
    // A short segment of the actual pointer path filters one-pixel jitter.
    // Don't use the follower's motion: its offset changes as it turns and
    // its position can be clamped at a monitor edge.
    double DragBearing(Point cursor,double scale) {
        double x=cursor.X-dragAnchorX,y=cursor.Y-dragAnchorY;
        double length=Len(x,y);
        if(length<scale)return Pose.yaw;
        double trail=Math.Min(1,4*scale/length);
        dragAnchorX=cursor.X-trail*x;
        dragAnchorY=cursor.Y-trail*y;
        return Math.Atan2(x,y/Tilt);
    }
    static double TurnStep(double error,double dt,double rate) {
        return C(error*(1-Math.Exp(-dt*rate)),-dt*17,dt*17);
    }
    internal static double Wrap(double x) {return Math.Atan2(Math.Sin(x),Math.Cos(x));}
    static double C(double x,double min,double max){return Gait.Clamp(x,min,max);}
    static double Len(double x,double y){return Math.Sqrt(x*x+y*y);}
    static double Damp(double x,double target,double dt,double rate) {return target+(x-target)*Math.Exp(-dt*rate);}
    public void Reset(){
        previous=-1;wasHeld=heldDrag=catchUp=false;roll=tap=dizzy=-10;prevWheel=-1;
        lastWheel=queuedRoll=Pose.rollDirection=0;
        returnPeak=Pose.brakePower=runSpeed=chaseVX=chaseVY=0;braking=false;ClearRun();
        facingViewer=true;
        turns.Clear();gait.Clear();
        Pose.bound=Pose.run=Pose.speed=Pose.nap=Pose.bank=Pose.look=0;
    }
    public void Step(double now,Point cursor,Rectangle bounds,double scale,bool held,bool click,int wheel,double dpi=1) {
        bool first=previous<0;
        double dt=first?1.0/60:C(now-previous,.001,.1);
        if(first){last=cursor;idleSince=now;home=1;}
        bool moved=cursor!=last;
        bool justStopped=!first&&!moved&&previous==lastMove;
        Point delta=new Point(cursor.X-last.X,cursor.Y-last.Y);
        previous=now;
        if(moved||first)lastMove=now;
        if(Shakes && !held && now-dizzy>5.0) {
            if(turns.Push(now,cursor.X,cursor.Y,scale)) {
                BeginFall(now);
            }
        } else turns.Clear();
        // During the whole fall and recovery, inputs still reach Windows
        // but never cancel the animation or move the kitten.
        bool dazed=Shakes&&now-dizzy<DizzyDuration;
        if(dazed){held=click=false;wheel=queuedRoll=0;idleSince=now;}
        if(held&&!wasHeld){
            down=cursor;heldDrag=false;click=true;
            dragAnchorX=cursor.X;dragAnchorY=cursor.Y;
        }
        if(!held)heldDrag=false;
        else if(Len(cursor.X-down.X,cursor.Y-down.Y)>5*scale) heldDrag=true;
        if(click){tap=now;roll=-10;catchUp=false;queuedRoll=0;}
        if(!Rolls||held){queuedRoll=0;roll=-10;}
        // Use the last visible body heading. Keep the previous mapping within
        // about six degrees of broadside so small yaw changes don't swap it.
        double forward=Math.Cos(Pose.yaw);
        if(Math.Abs(forward)>.10)facingViewer=forward>0;
        // One gesture per burst. Finish the current rotation before accepting
        // a deliberate reversal, even on a high-resolution scroll wheel.
        bool inRoll=now-roll<RollTime(Pose.rollDirection);
        if(wheel!=0) {
            int direction=Math.Sign(wheel);
            if(Rolls&&!held&&!click&&(now-prevWheel>.14||direction!=lastWheel))
                queuedRoll=facingViewer?-direction:direction;
            lastWheel=direction;prevWheel=now;
        }
        if(!inRoll&&queuedRoll!=0)BeginRoll(now,queuedRoll);
        if(moved||held||click||wheel!=0||wasHeld) idleSince=now;
        wasHeld=held;last=cursor;
        bool drag=Clicks&&heldDrag;
        if(drag)tap=-10; // A short drag must not replay the tap on release.
        bool hit=Clicks&&now-tap<.36;
        double dragGoal=drag&&moved?DragBearing(cursor,scale):Pose.yaw;
        double dragTurn=drag?TurnStep(Wrap(dragGoal-Pose.yaw),dt,29):0;
        bool rolling=Rolls&&now-roll<RollTime(Pose.rollDirection);
        if(braking) {
            double age=now-brakeStart;
            if(held||click||rolling||wheel!=0||dazed||age>=brakeDuration+SettleTime)braking=false;
            else if(Len(cursor.X-brakeCursor.X,cursor.Y-brakeCursor.Y)>Math.Max(5*scale,(brakeFromFall?4:StopTolerance)*dpi)) {
                // Keep the speed limit when the target moves during the skid.
                braking=false;catchUp=brakeFromFall&&age<brakeDuration;returnPeak=0;
            }
        }
        bool ordinary=!first&&!held&&!click&&!hit&&wheel==0&&!rolling&&!dazed&&!catchUp&&!braking;
        bool sleeping=Sleeps&&now-idleSince>=5;
        double x=cursor.X,y=cursor.Y;
        // The initial offset is only for spawning. Normal stops keep both
        // world position and heading from the last sample that actually moved.
        double rx=(x-X)/scale, ry=(y-Y)/scale;
        double dist=Len(rx,ry);
        if(catchUp)idleSince=now;
        if(x-bounds.Left<116*scale) home=1;
        else if(bounds.Right-x<116*scale) home=-1;
        else if(!first&&!dazed&&Math.Abs(rx)>28)home=rx>0?-1:1;
        double r=Math.Min(1,56/Math.Max(dist,.01));
        double destX=x-rx*r*scale,destY=y-ry*r*scale;
        if(drag) {
            // Keep the dot ahead of the hands even when the drag turns back.
            double yaw=Pose.yaw+dragTurn;
            double fx=Math.Sin(yaw),fy=Math.Cos(yaw)*Tilt;
            double length=Len(fx,fy);
            fx/=length;fy/=length;
            double radius=(56+10*Math.Max(0,-fy))*scale;
            destX=x-fx*radius;
            destY=y-fy*radius;
        } else if(first||hit) {
            destX=x+home*(first?47:39)*scale;
            destY=y+(y-bounds.Top<100*scale?1:-1)*(first?52:45)*scale;
        }
        destX=C(destX,bounds.Left+61*scale,bounds.Right-61*scale);
        destY=C(destY,bounds.Top+61*scale,bounds.Bottom-61*scale);
        // The post-dizzy return can complete even with the pointer at rest.
        double remaining=Len(destX-X,destY-Y)/scale;
        if(catchUp&&!dazed&&remaining<2)catchUp=false;
        bool chase=ordinary && Speed==FollowSpeed.Slow;
        // A click or roll may interrupt a long pursuit. Play it where the
        // character is, then resume even if the pointer has stayed still.
        bool waitForAction=Speed==FollowSpeed.Slow && !ordinary && !first && !drag &&
                           !catchUp && !dazed && !braking && (dist-56)*scale>36*dpi;
        if(ordinary) {
            TrackRun(cursor,delta,now,dt,dpi,justStopped,remaining*scale/dpi);
            if(finishing && remaining<(chase?.05:2))ClearRun();
            // A delayed runner can build up speed long after the last input.
            // Let the runner initiate the stop when a gentle pointer finish
            // or a correction would have discarded the original flick.
            if(chase && finishing && !moved && stopSpeed==0 && Sensitivity!=BrakeSensitivity.Standard) {
                double pace=runSpeed*scale/dpi;
                if(pace>=(Sensitivity==BrakeSensitivity.High?650:440)) {
                    stopSpeed=pace;stopAnchor=cursor;stopSince=now-dt;
                }
            }
            if(stopSpeed>0 && now-stopSince>=(moved?.032:.015)) {
                // Keep running through a missed mouse sample or a large lead.
                // Plant the heels only on the final approach to a stationary dot.
                double strength=C((stopSpeed-SuddenStop)/1320,.18,1);
                // In Slow the pointer can already be at rest while the
                // character has only just started running. Match the skid
                // distance to her own speed, not the speed of the flick.
                double zone=chase?runSpeed*SkidDuration(strength)/1.5:130+75*strength;
                if(remaining<=zone)
                    StartBrake(now-dt,runSpeed,remaining,destX,destY,cursor,strength);
            }
        } else {
            ClearRun();
            finishing=waitForAction;
        }
        if(chase&&finishing) {idleSince=now;sleeping=false;}
        bool still=waitForAction||(!first&&!moved&&!catchUp&&!dazed&&!finishing);
        bool settle=first||still||dazed;
        if(dazed||still){destX=X;destY=Y;}
        double gap=Len(destX-X,destY-Y)/scale;
        double oldX=X,oldY=Y;
        double lag;
        if(chase&&!braking&&!settle)lag=ChaseLag(dt,destX-X,destY-Y,dpi);
        else {
            chaseVX=chaseVY=0;
            double follow=drag||hit?34:settle?9:ordinary&&Speed==FollowSpeed.Fast?23:15.5;
            if(!settle&&!hit&&!drag&&!rolling&&dist>56) {
                double facing=Math.Cos(Wrap(Math.Atan2(rx,ry/Tilt)-Pose.yaw));
                follow*=.12+.88*C((facing+.45)/1.05,0,1);
            }
            lag=first?0:FollowLag(dt,follow,gap,ordinary);
        }
        // A gentle walk into a gallop, with a braking distance that also
        // allows a short trip to end before the full running speed is reached.
        if(catchUp&&!dazed&&gap>0) {
            double elapsed=Math.Max(0,now-dizzy-DizzyDuration);
            double interval=Math.Min(elapsed,dt);
            double u=C((elapsed-interval*.5)/RampDuration,0,1);
            double pace=42+1458*u*u*(3-2*u);
            double brake=Math.Sqrt(2*1900*gap);
            double step=Math.Min(Math.Min(pace,brake)*interval,gap*(1-Math.Exp(-10*interval)));
            lag=1-step/gap;
            double speed=interval>0?step/interval:0;
            returnPeak=Math.Max(returnPeak,speed);
            double strength=C((returnPeak-820)/680,0,1);
            if(returnPeak>=820&&gap<=135+65*strength&&speed>=540&&now-lastMove>=.045)
                StartBrake(now-interval,speed,gap,destX,destY,cursor,strength);
        }
        if(braking)BrakeStep(now);
        else {X=destX+(X-destX)*lag;Y=destY+(Y-destY)*lag;}
        double dx=(X-oldX)/scale,dz=(Y-oldY)/(scale*Tilt);
        if(first||(!catchUp&&gap>900&&lag==0)) {dx=dz=0;gait.Clear();}
        if(ordinary&&!braking)runSpeed=Len(dx,dz*Tilt)/dt;
        double travel=Len(dx,dz);
        Pose3D p=Pose;
        double oldYaw=p.yaw;
        bool moving=!settle && travel>.075;
        double goal=first?-home*(Catalog.All[Coat].Biped?.28:.55):oldYaw;
        if(!settle&&!hit&&!drag) goal=dist>3?Math.Atan2(rx,ry/Tilt):oldYaw;
        if(moving&&!hit&&!drag&&travel>.15)goal=Math.Atan2(dx,dz);
        if(rolling||braking)goal=oldYaw;
        if(dazed) {
            double u=C((now-dizzy)/brakingTime,0,1);
            goal=Wrap(fallYaw+fallArc*u*(1+u*(1-u)));
        }
        if(drag)goal=dragGoal;
        else if(!still&&hit)goal=-home*.78;
        double error=Wrap(goal-oldYaw);
        double change=drag?dragTurn:dazed?C(error,-dt*17,dt*17):TurnStep(error,dt,settle?12:29);
        p.yaw=still?oldYaw:first?goal:Wrap(oldYaw+change);
        if(!still)p.look=Damp(p.look,C(Wrap(goal-p.yaw)*.7,-.67,.67),dt,19);
        p.bank=Damp(p.bank,C(change/dt*.032,-.29,.29),dt,10);
        p.time=now;p.coat=Coat;
        bool running=moving&&!drag&&!hit&&!rolling&&!dazed&&!braking;
        p.speed=Damp(p.speed,running?travel/(travel+dt*360):0,dt,17);
        p.run=Damp(p.run,running?1:0,dt,running?21:15);
        p.nap=Damp(p.nap,sleeping?1:0,dt,sleeping?7:19);
        if(running||p.run>.02)gait.Update(p,dt,dx,dz,change);
        else {gait.Clear();p.bound=p.cadence=0;}
        p.progress=0;p.reach=0;
        if(drag){p.action=ActionKind.Grip;p.reach=1;}
        else if(hit){p.action=ActionKind.Swat;p.progress=(now-tap)/.36;p.reach=Math.Sin(p.progress*Math.PI);}
        else if(rolling){p.action=ActionKind.Roll;p.progress=RollProgress(p.rollDirection,now-roll);}
        else if(dazed){p.action=ActionKind.Dizzy;p.progress=(now-dizzy)/DizzyDuration;}
        else if(braking) {
            p.action=ActionKind.Brake;
            double elapsed=now-brakeStart;
            p.progress=elapsed<brakeDuration?.52*elapsed/brakeDuration:
                       .52+.48*C((elapsed-brakeDuration)/SettleTime,0,1);
        }
        else if(sleeping)p.action=ActionKind.Nap;
        else if(running||p.run>.08)p.action=ActionKind.Trot;
        else p.action=ActionKind.Sit;
    }
}
}
