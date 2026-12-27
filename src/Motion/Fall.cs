using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    // Timing is in seconds from the instant the pointer companion stops.
    // The pelvis lands first, followed by the back, head, ears and tail.
    struct Daze {
        internal bool active;
        internal double t,sign,mix,stars,seat,back,rebound,waver,fling,kick,rise,breath,ears;
        internal Basis floor;
        internal V ground,hip;
        internal V At(double x,double h,double z) {return ground+floor.At(x,h,z);}
        internal V Blend(V from,V to) {return from*(1-mix)+to*mix;}
    }
    static double Pulse(double start,double peak,double end,double t) {
        return Ease(start,peak,t)*(1-Ease(peak,end,t));
    }
    static Daze Stumble(Pose3D p) {
        var d=new Daze();
        if(p.action!=ActionKind.Dizzy)return d;
        d.active=true;
        double t=d.t=p.progress*Motion.DizzyDuration;
        d.sign=p.spinDirection<0?-1:1;
        d.mix=Ease(0,.22,t)*(1-Ease(2.84,3,t));
        d.stars=Ease(.02,.17,t)*(1-Ease(2.36,2.81,t));
        d.seat=Ease(.36,.60,t)*(1-Ease(2.55,2.89,t));
        // Accelerate into contact, then rock upwards gently on the way out.
        double drop=Sat((t-.48)/.39);
        d.back=drop*drop*(1-Ease(2.19,2.60,t));
        d.rebound=Pulse(.87,.956,1.13,t)+.18*Pulse(1.13,1.18,1.27,t);
        d.waver=d.sign*Sin(13*t)*Ease(0,.14,t)*(1-Ease(.36,.68,t));
        d.fling=Pulse(.035,.26,.64,t)+.8*Pulse(.56,.78,1.10,t);
        d.kick=Pulse(.71,.93,1.22,t)+.17*Pulse(1.22,1.31,1.46,t);
        d.rise=Pulse(2.15,2.49,2.83,t);
        d.breath=d.back*Sin((t-1.04)*6);
        d.ears=.18*Pulse(.27,.49,.72,t)+.65*d.back+.17*Pulse(.85,.99,1.23,t)
              +.13*Pulse(2.38,2.61,2.76,t);
        return d;
    }

    // A shallow change in elevation lets us see the expression on the upturned
    // face. Both feet use the same floor anchor through the entire collapse.
    static void FallSpine(ref Daze d,Basis floor,V ground,ref Basis torso,ref Basis head,
                          ref V waist,ref V crown) {
        d.floor=floor;d.ground=ground;
        double t=d.t;
        double settle=Pulse(.60,.666,.76,t);
        double stand=Pulse(2.76,2.89,2.99,t);
        double h=17.6-8.6*d.seat+6.14*d.back+1.4*settle+1.1*stand;
        d.hip=d.At(.85*d.waver,h,-4.3*d.seat+6.3*d.back);
        double recline=.13*d.seat+1.21*d.back-.13*d.rebound+.012*d.breath;
        recline+=.07*Sin(15*t)*d.fling-.40*d.rise+.068*stand;
        double nod=.115+.112*d.seat+.87*d.back-.17*d.rebound+.032*d.breath;
        nod+=.12*Sin(15*t-.9)*d.fling-.32*Pulse(2.14,2.38,2.65,t)+.08*stand;
        double turn=.105*d.sign*Sin(11*t)*d.fling+.067*d.sign*Sin(4*t)*d.back;
        Basis chest=floor.Nod(recline).Lean(.078*d.waver).Turn(.078*d.waver);
        Basis face=floor.Nod(nod).Turn(turn).Lean(-.108*d.waver+.035*d.sign*d.breath);
        // Clear the nape and bow while the weight is on the upper back.
        V spine=chest.y*24.1+face.y*24.6;
        d.hip+=floor.y*(Support(h,30.8-spine.Dot(floor.y),2)-h);
        waist=d.Blend(waist,d.hip-chest.y*15.9);
        crown=d.Blend(crown,d.hip+spine);
        torso=BlendBasis(torso,chest,d.mix);
        head=BlendBasis(head,face,d.mix);
    }

    static void FallArm(Daze d,int side,V shoulder,ref V elbow,ref V wrist) {
        double f=d.fling,up=f*(1+.22*d.sign*side*Sin(12*d.t));
        double reach=Pulse(2.17,2.39,2.74,d.t);
        double spread=.38*d.back+.47*d.seat+.78*f;
        V e=shoulder+d.floor.At(side*(4.75+4.7*spread),-8.65+7.4*up+2.4*reach,4*d.back+4*reach);
        V w=e+d.floor.At(side*(4.35+4.35*spread),-7.7+6.9*d.back+12*up+4*reach,
                         2.74+5.4*d.back+5*reach+2.6*up);
        // Elbows brace on the ground before standing.
        double lift=(w-d.ground).Dot(d.floor.y);
        w+=d.floor.y*(Support(lift,7.42,2)-lift);
        elbow=d.Blend(elbow,e);wrist=d.Blend(wrist,w);
    }
    static void FallLeg(Daze d,int side,ref V hip,ref V knee,ref V ankle,ref Basis foot) {
        double s=d.seat,k=d.kick*(1+side*d.sign*.22);
        double pitch=.91*s+.32*d.back+.17*k;
        double h=3.2+2.25*s+1.7*s*(1-s)+12*k+.28*d.back+.41*side*d.breath;
        double z=13.7*s+5.2*d.back-3.2*k;
        V a=d.At(side*(5.82+3*s+1.36*d.back+1.76*k),h,z);
        V joint=d.hip+d.floor.x*(5.5*side);
        V mid=joint*.5+a*.5+d.floor.At(side*(.46+1.36*s),-.2+5.8*s+1.4*k,2.25-1.85*s);
        hip=d.Blend(hip,joint);knee=d.Blend(knee,mid);ankle=d.Blend(ankle,a);
        foot=BlendBasis(foot,d.floor.Nod(pitch).Turn((.18*s+.30*d.back)*side),d.mix);
    }
    static void FallBrush(Daze d,ref V start,ref V a,ref V b,ref V end) {
        double flick=Pulse(.54,.78,1.04,d.t)+.57*Pulse(1.04,1.17,1.46,d.t)+
                     .36*Pulse(1.87,2.01,2.21,d.t)+.71*Pulse(2.55,2.77,2.94,d.t);
        double sweep=Ease(.30,.86,d.t)*(1-Ease(2.41,2.86,d.t));
        double trail=Ease(.36,.97,d.t)*(1-Ease(2.46,2.92,d.t));
        start=d.Blend(start,d.hip+d.floor.Nod(1.34*d.back).At(0,2.6,-8));
        a=d.Blend(a,d.At(17+4*sweep,16+2*sweep,-21-10*sweep));
        b=d.Blend(b,d.At(39+26*sweep,50-24*sweep+8*flick,-20-22*sweep));
        end=d.Blend(end,d.At(50+6*trail+4*d.breath,20-11*trail+17*flick,-7-9*trail+7*d.waver));
    }

    // A cat rocks back onto its haunches, then rolls onto its back with
    // the front paws tucked and the hind paws still moving for a beat.
    static void FallCatBody(Daze d,ref V belly,ref V chest,ref V pelvis) {
        double s=d.seat,b=d.back,r=d.rebound;
        belly=d.Blend(belly,d.At(1.4*d.waver,27-3*s-5*b+2*r+.8*d.breath,-2+s));
        chest=d.Blend(chest,d.At(2.5*d.waver,34+s-16*b+3*r,12-6*s-15*b));
        pelvis=d.Blend(pelvis,d.At(.6*d.waver,22-4*s+2*r,-15+7*s+23*b));
    }
    static void FallCatPaws(Daze d,bool front,double side,ref V hip,ref V joint,
                            ref V ankle,ref V foot,ref V hock) {
        double s=d.seat,b=d.back,k=d.kick*(1+.19*d.sign*side);
        double reach=Pulse(.32,.69,1.04,d.t)+.6*d.rise;
        double high=front?30-9*b:23-5*s;
        double forward=front?14-9*s-13*b:-15+6*s+23*b;
        double x=front?10.4+4*d.fling+2.4*b:14+1.4*s;
        double y=front?4.9+6*s+23.5*b+6*reach+1.3*d.breath:4.9+2*s+11*b+6*k;
        double z=front?16.9-4*s+6*b:-10.1+14*s+24*b;
        V a=d.At(side*x,y,z);
        V c=d.At(side*10.2,high,forward);
        hip=d.Blend(hip,c);foot=d.Blend(foot,a);
        ankle=d.Blend(ankle,a+d.floor.At(0,2-5.5*b,-2.9));
        joint=d.Blend(joint,c*.48+a*.52+d.floor.At(2*s*side,0,front?-5:5-7*b));
        hock=d.Blend(hock,a+d.floor.At(0,5.7-12*b,-7.3));
    }
    static void FallCatTail(Daze d,ref V p,ref V a,ref V b,ref V end) {
        double s=d.seat,k=d.kick;
        p=d.Blend(p,d.At(0,24-9*s,-23+6*s+31*d.back));
        a=d.Blend(a,d.At(4+20*s,32-23*s,-46+63*s));
        b=d.Blend(b,d.At(18+37*s,66-56*s+7*k,-41+70*s));
        end=d.Blend(end,d.At(24+21*s+5*d.breath,72-62*s+20*k,-29+21*s+7*d.breath));
    }
    static void FallCatHead(Daze d,ref V head,ref Basis skull) {
        double b=d.back;
        double height=52+2*d.seat-31*b*b+3*d.rebound+.5*d.breath;
        head=d.Blend(head,d.At(3*d.waver,height,15.8-6*d.seat-43*b));
        Basis face=d.floor.Nod(.545+.69*b-.16*d.rebound-.21*d.rise)
                          .Turn(.18*d.waver).Lean(.12*d.waver+.064*d.breath);
        skull=BlendBasis(skull,face,d.mix);
    }
}
}
