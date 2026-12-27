using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    // Shape-preserving cubic keys. Zero tangent at changes of direction keeps
    // the push-off, weight transfer and landing connected without overshoot.
    static double Slope(double a,double b) {return a*b<=0?0:2*a*b/(a+b);}
    static double Track(double t,params double[] key) {
        int last=key.Length-1;
        double f=Sat(t)*last;
        int i=Math.Min(last-1,(int)f);
        double a=key[i],b=key[i+1],d=b-a,u=f-i;
        double v=i==0?0:Slope(a-key[i-1],d);
        double w=i+1==last?0:Slope(d,key[i+2]-b);
        return a+u*(v+u*(3*d-2*v-w+u*(v+w-2*d)));
    }
    // Smooth transition between foot, rounded back and shoulder support.
    static double Support(double a,double b,double width) {
        double k=Math.Max(0,width-Math.Abs(a-b));
        return Math.Max(a,b)+k*k/(4*width);
    }
    struct Tumble {
        internal bool active,back;
        internal double t,u,amount,tuck,pitch,chin,fold,load,flight,lag,blend;
        internal V Blend(V a,V b) {return a*(1-blend)+b*blend;}
        internal Basis Blend(Basis a,Basis b) {return BlendBasis(a,b,blend);}
        internal Basis floor;
        internal V ground,hip;
        internal V Above(V point,double min) {
            double h=(point-ground).Dot(floor.y);
            return point+floor.y*(Support(h,min,3)-h);
        }
    }
    // Local +Z is the direction of travel. A forward somersault pitches
    // around the character's own right axis, independent of screen yaw.
    static Tumble Roll(Pose3D p) {
        Tumble r=new Tumble();
        if(p.action!=ActionKind.Roll)return r;
        r.active=true;r.t=Sat(p.progress);r.back=p.rollDirection<0;
        double t=r.t;
        // Backwards: sit on the heels first, rock onto the back, then press
        // away from the mat. Forwards: lead with the shoulders and push off.
        double u=r.u=r.back?1-Track(t,0,.128,.238,.316,.393,.481,.596,.717,.818,.919,1):t;
        r.blend=Ease(0,.105,t)*(1-Ease(.89,1,t));
        r.amount=Ease(0,.19,t)*(1-Ease(.83,1,t));
        r.tuck=Ease(.16,.365,u)*(1-Ease(.60,.81,u));
        r.fold=Ease(.17,.38,u)*(1-Ease(.56,.77,u));
        r.load=Track(u,0,.88,.95,.22,0,0,.16,.93,1,.03,0);
        r.flight=Ease(.16,.295,u)*(1-Ease(.72,.86,u));
        r.lag=r.back?-1:1;
        r.pitch=Track(u,0,.16,.55,1.12,2.05,3.15,4.28,5.17,6.02,6.35,2*Math.PI);
        r.chin=Track(u,-.115,.02,.46,.91,1.12,1.19,1.05,.81,.35,-.16,-.115);
        if(r.back) {
            r.pitch+=Track(t,0,.16,.28,.08,0,0,.07,.21,.19,.02,0);
            r.chin+=Track(t,0,.22,.24,.1,0,0,-.04,-.19,-.21,0,0);
        }
        return r;
    }
    // Turn the chin in and roll the spine over the shoulders. Both the head
    // and legs stay above the floor even at the hand-off between contacts.
    static void FoxSpine(ref Tumble r,Pose3D p,ref Basis torso,ref Basis head,
                         ref V waist,ref V crown) {
        double u=r.u;
        double side=Sin(p.yaw)<0?-1:1;
        double view=side*.37*Sq(Cos(p.yaw))*r.amount;
        r.floor=FoxCamera.Turn(p.yaw+view);
        r.ground=new V(0,1,0)-r.floor.y*51;
        double bank=.085*r.lag*r.tuck*Sin((u-.28)*Math.PI*2);
        Basis chest=r.floor.Nod(-r.pitch).Lean(bank);
        Basis face=chest.Turn((.8*p.look-.235*Sin(p.yaw))*(1-r.amount)).Nod(-r.chin).Lean(-bank*.42);
        V spine=chest.y*24.1+face.y*24.6;
        double squat=Track(u,17.6,10.5,12.2,19,18,16,12,10.4,10.7,18.95,17.6);
        if(r.back)squat-=1.6*Sin(r.t*Math.PI)*r.load;
        double above=Support(squat,26.8-spine.Dot(r.floor.y),8);
        // Account for the thickness of the rounded nape and the obi bow
        // as contact transfers from her hair to her back and finally her feet.
        above+=Track(u,0,0,0,0,0,.45,1.03,.04,-1.15,-.69,-.6,1.94,5.62,4.58,3.82,1.27,0,0,0,0,0);
        if(r.back) {
            above+=1.32*Ease(.55,.64,u)*(1-Ease(.71,.79,u));
            above+=1.16*Ease(.12,.19,u)*(1-Ease(.23,.30,u));
        }
        double center=Track(u,-1.355,-2.8,-2,-6.5,-8,-1,6,10,6,-.75,-1.355);
        double z=center-.48*spine.Dot(r.floor.z);
        r.hip=r.ground+r.floor.At(1.85*r.tuck*r.lag,above,z);
        waist=r.Blend(waist,r.hip-chest.y*15.9);
        crown=r.Blend(crown,r.hip+spine);
        torso=r.Blend(torso,chest);
        head=r.Blend(head,face);
    }
    static void RollArm(Tumble r,Basis b,int side,V shoulder,ref V elbow,ref V wrist) {
        double u=r.u;
        double at=r.back?Track(u,0,-.56,.94,1.76,1.78,1.57,1.93,2.12,1.27,.62,0)
                        :Track(u,0,-.76,.53,1.43,1.78,1.33,1.07,1.39,1.09,-.22,0);
        double fore=r.back?Track(u,.30,-.16,1.18,1.85,2.54,2.6,2.77,2.94,2.34,1.52,.30)
                          :Track(u,.30,-.28,.75,1.61,2.33,2.56,2.18,1.53,1.32,.18,.30);
        double open=r.amount*(1-r.tuck);
        V elbowTarget=shoulder+b.At(side*(4.75+3.2*r.tuck+2.8*open),-8.65*Cos(at),8.65*Sin(at));
        V wristTarget=elbowTarget+b.At(side*(4.35-3*r.tuck+1.3*open),-8.05*Cos(fore),9.3*Sin(fore));
        elbow=r.Blend(elbow,elbowTarget);
        wrist=r.Blend(wrist,r.Above(wristTarget,7.2));
    }
    static void RollLeg(Tumble r,int side,ref V hip,ref V knee,ref V ankle,ref Basis foot) {
        double u=r.u;
        Basis b=r.floor;
        V hipTarget=r.hip+b.x*(5.5*side);
        double angle=Track(u,0,-.75,-.69,.38,1.09,1.91,3.14,4.59,5.39,6.26,2*Math.PI);
        double length=Track(u,14.4,11,13,17,15.5,15,16.5,16,11,15.4,14.4);
        if(r.back)angle+=.28*r.tuck-.18*r.load;
        angle+=side*r.tuck*.08;
        double z=(hipTarget-r.ground).Dot(b.z)-length*Sin(angle);
        double y=(hipTarget-r.ground).Dot(b.y)-length*Cos(angle);
        double pitch=Track(u,0,0,0,-.64,-1.79,-2.71,-4.14,-5.89,-6.28,-6.28,-2*Math.PI);
        foot=r.Blend(foot,b.Nod(pitch));
        double clearance=3.2*Math.Abs(Cos(pitch))+6.95*Math.Abs(Sin(pitch));
        clearance+=.29*Ease(.76,.80,u)*(1-Ease(.84,.88,u));
        V ankleTarget=r.ground+b.At(side*(5.82+2.86*r.tuck+1.2*r.load),
                            Support(Lerp(3.2,y,r.flight),clearance,.2),z*r.flight);
        V line=ankleTarget-hipTarget;
        V normal=(b.y*line.Dot(b.z)-b.z*line.Dot(b.y)).Unit();
        V kneeTarget=hipTarget*.51+ankleTarget*.49+normal*(2.25+5.7*r.tuck+4.29*r.load)+b.x*(side*(.46+r.load*1.7));
        hip=r.Blend(hip,hipTarget);
        ankle=r.Blend(ankle,ankleTarget);
        knee=r.Blend(knee,r.Above(kneeTarget,4.1));
    }
    static void RollTail(Tumble r,ref V start,ref V a,ref V b,ref V tip) {
        Basis floor=r.floor;
        // The base follows the belt. The brush trails it and flicks through
        // after the feet land, with separate timing along the length.
        double near=r.pitch-r.lag*.32*r.tuck;
        double far=r.pitch-r.lag*(.88*r.tuck+.28*r.amount);
        double release=Sin(9.5*Math.PI*(r.t-.72))*Ease(.64,.76,r.t)*(1-Ease(.79,1,r.t));
        V root=r.hip+floor.Nod(-r.pitch).At(0,3.8,-8);
        V c1=r.Above(root+floor.Nod(-near).At(12,2,-16),12);
        V c2=r.Above(root+floor.Nod(-far).At(28,18,-32),16);
        V end=r.Above(root+floor.Nod(-far).At(37,5+release*14,-36),7);
        start=start*(1-r.amount)+root*r.amount;
        a=a*(1-r.amount)+c1*r.amount;
        b=b*(1-r.amount)+c2*r.amount;
        tip=tip*(1-r.amount)+end*r.amount;
    }
}
}
