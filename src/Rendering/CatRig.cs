using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    void Tail(Basis b,V root,double t,double run,double nap,double bank,double step,Tumble roll,Daze fall,Skid skid) {
        V p=root+b.At(0,24-8*nap,-23);
        V a=root+b.At(4+8*bank,32-17*nap,-46);
        V mid=root+b.At(18+13*Sin(2.7*t)-bank*52,66-23*run-48*nap,-41-15*run);
        V tip=root+b.At(24+13*Cos(t*2.25)-bank*56,72+6*Sin(3*t)-18*run-59*nap,-29-29*run);
        var curl=b.At(0,0,0);
        if(nap>0) {
            p=p*(1-nap)+(root+b.At(0,12,-22))*nap;
            a=a*(1-nap)+(root+b.At(42,8,-27))*nap;
            mid=mid*(1-nap)+(root+b.At(42,5,25))*nap;
            tip=tip*(1-nap)+(root+b.At(14,6,31))*nap;
        }
        if(roll.active) {
            double mix=roll.amount,lag=roll.pitch-roll.lag*roll.tuck*.77;
            Basis brush=roll.floor.Nod(-lag);
            p=roll.Above(p,7);
            a=a*(1-mix)+roll.Above(p+brush.At(7,10,-18),9)*mix;
            mid=mid*(1-mix)+roll.Above(p+brush.At(31,25,-15),11)*mix;
            tip=tip*(1-mix)+roll.Above(p+brush.At(36,18,8+7*Sin(9*roll.t)),8)*mix;
        }
        if(fall.active)FallCatTail(fall,ref p,ref a,ref mid,ref tip);
        if(skid.active)BrakeCatTail(skid,root,ref a,ref mid,ref tip);
        V prev=p;
        for(int j=1;j<=17;j++) {
            double q=j/17.0;
            curl=Curve(p,a,mid,tip,q);
            curl+=b.y*(run*4*q*Sin(step-4*q));
            int color=j>=15?Milk:j==12||j==9?Dark:Fur;
            Rod(prev,curl,6.55-1.9*(j-1)/17,6.55-1.9*q,color);
            prev=curl;
        }
    }
    // A separate head joint keeps the gaze ahead of the chest in a turn.
    void Head(V head,Basis b,double t,double nap,double dizzy,double run,double reach,double steer) {
        double twitch=Math.Pow(Math.Max(0,Cos(t*2.5)),25.0)*3.5;
        for(int i=-1;i<=1;i+=2) {
            if(sink!=null)part=i<0?"Ear L":"Ear R";
            double fold=nap*3+Math.Max(0,steer*i)*3+(i==1?twitch:0);
            V baseEar=head+b.At(i*15,11,-.8);
            V tip=head+b.At(i*(21+fold),33.8-fold,5.0);
            Rod(baseEar,tip,10,2.2,Fur);
            Rod(head+b.At(i*16.6,14.4,6),head+b.At(i*(20.8+fold),29.2-fold,8.4),5.2,1,Inner);
        }
        if(sink!=null)part="Face";
        blink=Math.Max(nap,Sat(1-Math.Abs((t+1.04)%3.67-1.8)*10)*(1-reach));
        eyeShift=steer*.25;
        eyeUp=-.11-.08*reach;
        spinEye=dizzy>.08?1+(t*5)%Math.PI:0;
        Oval(head,b,26.5,21.9,21.6,Fur,Face);
    }
    void Leg(Pose3D p,int i,V root,Basis b,double run,double nap,double bounce,double reach,double phase,Tumble roll,Daze fall,Skid skid) {
        bool front=i<2;
        double side=i%2==0?-1:1;
        Paw f=p.paws[i];
        double bx=side*(front?10.4:14),bz=front?15:-12;
        double ax=Lerp(bx,f.x,run),az=Lerp(bz,f.z,run);
        double ay=4.9+f.y*run;
        double sy=front?30:23;
        if(front && reach>0) {
            double arm=reach*(side*p.yaw>=0||p.action==ActionKind.Grip?1:0);
            az+=arm*35;ay+=arm*(9+7*Cos(p.progress*Math.PI));ax*=1+.34*arm;
        }
        ax=Lerp(ax,side*(front?12:17),nap);
        az=Lerp(az,front?28:-7,nap);
        if(roll.active) {
            double gather=roll.tuck;
            double extend=roll.back?Ease(.51,.62,roll.u)*(1-Ease(.73,.87,roll.u))
                                    :Ease(.08,.25,roll.u)*(1-Ease(.25,.45,roll.u));
            ay+=(front?17:12)*gather;
            az=Lerp(az,front?24:2,gather)+(front?1:-1)*9*extend;
        }
        double high=Lerp(sy,29.5,run)+bounce;
        double flex=3.6*run*p.bound*Cos(phase+.73);
        V hip=root+b.At(side*10.2,Lerp(high,12,nap),front?14+flex:-15-flex);
        V ankle=root+b.At(ax,ay+2,az-1);
        V foot=root+b.At(ax,ay,az+1.9);
        // Bank the spine above the paws without tilting the floor.
        if(run>.001 && p.action==ActionKind.Trot) {
            Basis floor=Camera.Turn(p.yaw);
            V origin=new V(0,3,0)-floor.y*34;
            foot=foot*(1-run)+(origin+floor.At(ax,ay,az))*run;
            ankle=ankle*(1-run)+(origin+floor.At(ax,ay+2,az-2.9))*run;
        }
        if(roll.active) {
            ankle=roll.Above(ankle,5.12);
            foot=roll.Above(foot,4.9);
        }
        double bend=front?-1:1;
        double kick=run*(front?f.y*.37:f.y*.54);
        double midZ=Lerp(front?14:-15,az,.55)+bend*(5+kick);
        V joint=root+b.At((ax+side*10.2)*.5,Lerp(high,ay,.49)-nap*7,midZ);
        if(roll.active)joint=roll.Above(joint,7);
        V hock=root+b.At(ax,ay+5.7,az-5.4);
        if(fall.active)FallCatPaws(fall,front,side,ref hip,ref joint,ref ankle,ref foot,ref hock);
        if(skid.active)BrakeCatPaws(skid,front,side,ref hip,ref joint,ref ankle,ref foot,ref hock);
        if(!front) {
            Oval(hip-b.y*4,b,11.8-2*run,14.3,13.7-2*run,Fur);
            if(roll.active)hock=roll.Above(hock,5.5);
            Rod(joint,hock,6.9,5.15,Fur);
            Rod(hock,ankle,5.22,5.1,Fur);
        } else Rod(joint,ankle,6.3,5.1,Fur);
        Rod(hip,joint,front?8.3:10.6,front?6.3:7.1,Fur);
        double angle=front && reach>.5?-.32:run*-.024*f.y;
        Basis pawBasis=f.planted && p.action==ActionKind.Trot?Camera.Turn(p.yaw):b.Nod(angle);
        if(skid.active)pawBasis=skid.floor.Nod(front?.14*skid.brace:0);
        if(fall.active)pawBasis=fall.floor.Nod(1.7*fall.back);
        Oval(foot,pawBasis,6.55,4.95,8,Milk);
        if(fall.back>.32){
            double pad=Ease(.32,.85,fall.back);
            Oval(foot-pawBasis.y*4.9,pawBasis,2.9*pad,1.1*pad,2.8*pad,Peach);
            for(int j=-1;j<=1;j++)Oval(foot+pawBasis.At(j*2.8,-3.9,3.8-Math.Abs(j)*.7),
                                     pawBasis,1.12*pad,1.3*pad,1.4*pad,Peach);
        }
    }
    void CatBody(Pose3D p,bool neutral) {
        double t=p.time,run=p.run,nap=p.nap,reach=p.reach;
        double step=2*Math.PI*p.step;
        Tumble roll=Roll(p);
        Daze fall=Stumble(p);
        nap=Math.Max(nap,roll.load*.52);
        double nod=Sin(t*3.4)*1.2*(1-run);
        double bound=run*p.bound;
        double stretch=bound*Cos(step+.73);
        double bounce=run*(1-(1.8+1.65*p.speed)*Cos(2*step-.8))+
                      bound*(2.2-1.9*Cos(2*step-1.18));
        double lean=p.bank+.044*run*Sin(step);
        fall.floor=neutral?Identity:Camera.Nod(.13*fall.back).Turn(p.yaw);
        Basis b=fall.floor.Lean(lean);
        V centerOfMass=new V(0,3,0);
        fall.ground=neutral?new V():centerOfMass-Camera.y*34;
        // The pads extend 0.05 model units below the ankle baseline.
        V root=neutral?new V(0,.05,0):centerOfMass-b.y*34;
        if(roll.active) {
            double u=roll.u;
            roll.floor=Camera.Turn(p.yaw+(Sin(p.yaw)<0?-1:1)*.31*Sq(Cos(p.yaw))*roll.amount);
            roll.ground=new V(0,3,0)-roll.floor.y*34;
            b=roll.floor.Nod(-roll.pitch).Lean(lean+.06*roll.lag*roll.tuck);
            double c=Cos(roll.pitch),f=Sin(roll.pitch);
            double h=Support(29-6*roll.load,19+7*c-15*f,5);
            h=Support(h,24-(23-10*roll.tuck-31*nap)*c+(15.8+4*roll.tuck)*f,6);
            h=Support(h,19+14*Math.Abs(f),4);
            double z=Track(u,0,-4,-9,-11,-6,0,7,9,5,-1,0);
            root=roll.ground+roll.floor.At(0,h,z)-b.y*29;
        }
        V belly=root+b.At(0,Lerp(27+run*4,15,nap)+bounce*.78,-2);
        V chest=root+b.At(0,Lerp(34-1.7*run,16,nap)+bounce-1.9*stretch,12+3.6*stretch);
        V pelvis=root+b.At(0,Lerp(22+7*run,16,nap)+bounce*.79+1.4*stretch,-15-3.6*stretch);
        if(fall.active)FallCatBody(fall,ref belly,ref chest,ref pelvis);
        Skid skid=BrakePose(p,fall.floor,fall.ground);
        if(skid.active)BrakeCatBody(skid,ref belly,ref chest,ref pelvis,ref root);
        if(neutral)part="Tail";
        Tail(b,root,t,run,nap,p.bank,step,roll,fall,skid);
        if(neutral)part="Torso";
        Oval(belly,b,19.5+nap,18+nod*.25-3*nap-1.4*stretch,31+4*stretch,Fur,Back);
        Oval(pelvis,b,18.4,17.8-nap*3,16,Fur);
        Rod(chest,belly,16.3,17.3,Fur);
        for(int i=0;i<4;i++) {
            if(neutral)part=(i<2?"Foreleg":"Hindleg")+(i%2==0?" L":" R");
            Leg(p,i,root,b,run,nap,bounce,reach,step,roll,fall,skid);
        }
        if(neutral)part="Torso";
        double headZ=Lerp(15.8+10.9*run,21,nap)+reach*6+3.9*stretch+2.2*bound;
        double headY=Lerp(52-6.3*run+nod,21+nod*.65,nap)+bounce*.61-4*reach-3.6*bound-2.4*stretch;
        headY-=10*roll.tuck;
        headZ+=4*roll.tuck;
        V head=root+b.At(2*run*Sin(step)+p.look*4,headY,headZ);
        double yawGuide=-.395*Sin(p.yaw);
        Basis skull=b.Turn(p.look+yawGuide).Nod((neutral?.08:.545)-.105*run-.145*nap-.015*reach+.027*Sin(step)*run-.98*roll.tuck)
            .Lean(-p.bank*.52+Sin(t*2.5)*.046*(1-run)-nap*.17);
        if(fall.active)FallCatHead(fall,ref head,ref skull);
        if(skid.active)BrakeCatHead(skid,ref head,ref skull);
        Rod(chest,head,15.7,15.4,Fur);
        Basis neck=b.Nod(-.24-.28*run+1.41*fall.back);
        V collar=head+neck.At(0,-16.9,-3);
        Oval(collar,neck,16.5,4.3,16.5,Collar);
        Oval(collar+neck.At(0,-3.5,16.6),neck,3.95,4.2,3.95,Bell);
        Head(head,skull,t,Math.Max(nap,roll.fold+fall.ears+skid.squint),fall.stars,run,reach,p.look);
        if(skid.active)BrakeDust(skid,false);
        if(fall.stars>.07)DizzyStars(head,fall);
        if(p.nap>.67)Snore(head,t);
    }
}
}
