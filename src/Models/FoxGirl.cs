using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    internal static readonly ModelSpec FoxGirl = new ModelSpec(
        "FoxGirl", "狐狸娘", (r, pose, neutral) => r.FoxModel(pose, neutral),
        biped: true, light: FoxLight, outline: Ink);

    const int Ink=0x45212b,Apricot=0xffcb7c, Sun=0xffda90, Coral=0xec8577,
        Copper=0xb75255, Ivory=0xffefd9, Cream=0xffe3c0, Skin=0xffe6c9,
        Rose=0xf39480, Ruby=0xb43c50, Wine=0x782a44, Eye=0xd65060, Olive=0x999959,
        ShadeGreen=0x64643e, Fern=0xb4b06e, Gold=0xffbd59, Ribbon=0x9d304b, Blush=0xffaf93;

    static int FoxLight(int albedo,double amount) {
        if(albedo==Ink||albedo==Eye||albedo==Blush||albedo==Wine)return albedo;
        int shade=albedo==Apricot?Coral:albedo==Olive?ShadeGreen:albedo==Skin?0xffb697:
                  albedo==Ivory?0xd6ac95:albedo==Ruby?Wine:0x773343;
        if(amount<-.26)return Mix(albedo,shade,albedo==Apricot?222:111);
        if(amount<.12)return Mix(albedo,shade,albedo==Apricot?106:53);
        if(amount>.78)return Mix(albedo,0xfff4d1,32);
        return albedo;
    }

    // Sweep a taper along the tail, parallel-transporting the cross section.
    void BrushTail(V origin,Basis b,double wag,double run,double sit,double flick,double beat,double amplitude,Tumble roll,Daze fall,Skid skid) {
        // The tail root follows the pelvis. The bend travels outward and the
        // tip reaches the crest a little after the back, on each footfall.
        origin=origin+b.y*(9*sit);
        double root=Cos(beat);
        double bend=amplitude*(root-1.10*Cos(beat-.44));
        double sweep=amplitude*(root-1.48*Cos(beat-.90));
        double lift=amplitude*(root-2.05*Cos(beat-1.45));
        V basePoint=origin+b.At(0,18-5*sit,-8);
        V mid1=origin+b.At(17+wag*4,14-7*sit+bend,-21-8*run);
        V mid2=origin+b.At(39-7*run+wag*6,48-18*sit+4*flick+sweep,-20-19*run);
        V tip=origin+b.At(50-21*run+8*wag,18+10*flick+run*21-9*sit+lift,-7-47*run);
        if(roll.active)RollTail(roll,ref basePoint,ref mid1,ref mid2,ref tip);
        if(fall.active)FallBrush(fall,ref basePoint,ref mid1,ref mid2,ref tip);
        if(skid.active)BrakeBrush(skid,ref basePoint,ref mid1,ref mid2,ref tip);
        double[] shape=Profile(14,1);
        int prev=14,cur=0;
        V guide=b.z;
        for(int j=0;j<=18;j++){
            double u=j/18.0;
            V p=Curve(basePoint,mid1,mid2,tip,u);
            V tangent=Curve(basePoint,mid1,mid2,tip,u+.002)-Curve(basePoint,mid1,mid2,tip,u-.002);
            Basis basis=Aligned(tangent,guide);guide=basis.z;
            double radius=3.6*(1-u)+.65*u+10.1*Math.Pow(Sin(u*Math.PI),.76);
            for(int k=0;k<14;k++)rings[cur+k]=p+basis.x*(shape[k*2]*radius)+basis.z*(shape[k*2+1]*radius*.88);
            for(int k=0;k<14;k++) {
                int h=(k+1)%14;
                int paint=j>=14+(k%3==0?1:0)?Ivory:j<=6?Coral:Apricot;
                if(j==0)Tri(p,rings[cur+k],rings[cur+h],paint);
                else {
                    Tri(rings[prev+k],rings[cur+k],rings[cur+h],paint);
                    Tri(rings[prev+k],rings[cur+h],rings[prev+h],paint);
                }
                if(j==18)Tri(p,rings[cur+h],rings[cur+k],paint);
            }
            int swap=prev;prev=cur;cur=swap;
        }
    }

    void FoxEar(V o,Basis b,int side,double fold) {
        double i=side;
        V baseEar=o+b.At(i*17.7,13,-2);
        Basis ear=b.Lean(i*(.08+fold));
        Loft(baseEar,ear,Apricot,12,.92,
             R(0,0,0,10,6),R(8,i*.3,0,9.5,6.8),R(16,i*2,1,6.9,4.7),
             R(24,i*4,2,3.6,2.36),R(29,i*5.7,3,.72,.81,Coral));
        Loft(baseEar,ear,Cream,10,.82,
             R(3,0,5.4,6,1.5),R(9,i*.5,5.4,6.2,2.2),R(15,i*2.2,5,4.3,1.75),
             R(23,i*4,4,1.8,1.05),R(26.8,i*5.4,3.55,.45,.6,Ivory));
        Loft(baseEar,ear,Ivory,9,.9,R(3,-i,6.5,6,2.6),R(9,-i,7.2,4.8,2.3),R(15,-i*2,7.2,.7,.5));
        Loft(baseEar,ear,Ivory,8,.9,R(5,i*3,6,3,2),R(11,i*3,7,3.1,2),R(15,i*5,6.3,.6,.5));
    }
    void FoxEye(V o,Basis b,int side,double shut,double dizzy) {
        double i=side;
        V eye=o+b.At(12.2*i,-7.1,21.9);
        Basis face=b.Turn(.235*i).Nod(-.09);
        Bead(eye,face,5.9*i,-6,-1.05,3.75,1.45,.84,Blush);
        if(dizzy>0) {
            // Keep the spiral readable at the foreshortened angle on the ground.
            double stretch=1+.46*Math.Abs(face.y.z);
            Bead(eye,face,0,0,.5,6.1,5.7*stretch,1.07,Ivory);
            V prev=eye+face.z*2.1;
            for(int k=1;k<=26;k++){
                double a=k*.439+dizzy;
                V pt=eye+face.At(Cos(a)*k*.212,Sin(a)*k*.212*stretch,2.12);
                Stick(prev,pt,.8,.83,Ink); prev=pt;
            }
            return;
        }
        if(shut>.84) {
            Stick(eye+face.At(-5.5,-1.2,.5),eye+face.At(0,-2,1.35),.9,1.03,Ink);
            Stick(eye+face.At(0,-2,1.35),eye+face.At(5.5,-1.2,.5),1.03,.9,Ink);
            return;
        }
        double h=1-shut;
        V c=eye+face.At(0,-2*shut,.82);
        Loft(c,face,Ivory,12,.53,
            R(-5*h,0,0,3.6,.6),R(-4*h,0,0,5.2,1.05),R(3*h,0,0,5.3,1.2),R(4.4*h,0,0,4.6,.95));
        Loft(c,face,Eye,12,.46,
            R(-5*h,-i*.45,1.03,2.65,.5,Ruby),R(-4*h,-i*.45,1.12,3.48,.74),
            R(-.55*h,-i*.45,1.21,3.52,.76),R(.7*h,-i*.45,1.2,3.5,.78,Ruby),R(4.75*h,-i*.45,1.13,3.62,.84,Wine));
        // Square, heavy upper lashes and the single corner lash from the sprite.
        Loft(c,face,Ink,8,.43,R(2.45*h,0,1.24,5.42,.74),R(4.4*h+.54,0,1,5.85,1.12));
        Stick(c+face.At(4.3*i,3.4*h,1),c+face.At(7*i,5.1*h,0),1,.48,Ink);
        if(h>.6)Bead(c,face,-i*1.65,1.63*h,2.05,.65,.49,.25,0xffdda6);
    }
    void Hairpin(V o,Basis b,double sway) {
        V k=o+b.At(30.6,1,2.5);
        Basis outer=b.Turn(.59);
        Stick(k+outer.At(-4,-7,0),k+outer.At(9,14,1),.9,.86,Ink);
        Stick(k+outer.At(-2,-8,1),k+outer.At(12,10,1),.83,.68,Ink);
        Bead(k,outer,9,14,1,1.85,1.85,1.9,Ink);
        Bead(k,outer,12,10,1,1.36,1.55,1.6,Ruby);
        V cord=k+outer.At(9,14,1);
        Stick(cord,cord+outer.At(sway, -6,0),.45,.45,Ink);
        Bead(cord,outer,sway,-6,0,1.2,1.8,1.2,Gold);
        for(int j=0;j<5;j++){
            double a=j*2*Math.PI/5+.36;
            Bead(k,outer,Cos(a)*4.2,Sin(a)*4.2,3,2.96,2.95,2.45,j%2==1?Ribbon:Ruby);
            Bead(k,outer,Cos(a)*3.4,Sin(a)*3.4,4.9,1.9,1.9,1.7,j%2==1?Coral:Apricot);
        }
        Bead(k,outer,0,0,6.45,2.3,2.36,1.75,Gold);
        V end=k+outer.At(2+sway,-11,3);
        Stick(k+outer.At(0,-2,2),end,.8,.8,Wine);
        Bead(end,outer,0,0,0,2.68,2.82,2.65,Ruby);
        Bead(end,outer,0,.34,2.14,1.25,1.5,.8,Apricot);
    }
    void FoxHead(V o,Basis b,double time,double step,double run,double nap,double dizzy,double steer,double fold,double squeeze) {
        part="Hair / back";
        Loft(o,b,Apricot,24,.84,
            R(-21,0,-7,23,12,Copper),R(-17,0,-7,30,16,Coral),R(-9,0,-5,32.9,20,Coral),
            R(4,0,-3.5,32.6,21.9),R(13,0,-2,28,20),R(20,0,-1.3,20,15.5),R(23,0,0,10,10),R(23.6,0,0,3,3));
        double flick=Math.Pow(Math.Max(0,Cos(time*2.65)),33)*.14;
        double sw=2.3*Sin(time*2.68)+run*2*Cos(step)+steer*5;
        for(int i=-1;i<=1;i+=2){
            part=i<0?"Ear L":"Ear R";
            FoxEar(o,b,i,fold*1.05+(1-fold)*(nap*.42+run*.055*Sin(2*step-.8)+i*steer*.16+(i==1?flick:0)));
            part="Hair / nape";
            for(int j=0;j<3;j++) {
                double u=11+j*8;
                double d=-22+j*4.4;
                Loft(o,b,Apricot,10,.87,
                  R(-23-j%2*2,u*i+sw*.54+i*3,d,.4,.5),R(-14+j%2,u*i,d,6.8,4.36,Coral),
                  R(-2,u*i,d,7.3,4.62),R(7,u*i,d+2,5,3.62),R(11,u*i,d+4,1.2,1));
            }
        }
        part="Face";
        Loft(o,b,Skin,28,.68,
            R(-19.45,0,6,11,10.5),R(-18.5,0,6,17.7,13.2),
            R(-16,0,6,22.3,15.1),R(-12,0,6,24.65,16.2),
            R(-4.5,0,6,25.45,16.89),R(4,0,6,25.25,16.45),
            R(11,0,6,19.45,13),R(14,0,6,12,8));
        double shut=Math.Max(Math.Max(Math.Max(nap,fold),squeeze),Sat(1-Math.Abs((time+1.2)%3.58-1.88)*10));
        double spin=dizzy>.1?time*6+.1:0;
        FoxEye(o,b,-1,shut,spin);
        FoxEye(o,b,1,shut,spin);
        Bead(o,b,0,-16.5,21.15,1.06,.53,.72,CoatLip);
        part="Hair / fringe";
        Loft(o,b,Apricot,24,.77,
            R(3,0,5.9,26.6,17.9),R(9,0,5.6,28.45,18.37),
            R(16,0,4.5,25.2,16.8),R(21,0,3,17.8,13),R(23.5,0,.5,9.5,7.9));
        // Distinct choppy locks. Sections taper down to a point at the brow.
        Loft(o,b,Apricot,12,.82,
           R(-6.6,-2.5,24.4,.65,.42),R(-1.2,-1,24.7,4.5,1.96),
           R(7,0,23.4,8.2,2.6),R(15,2,19.55,7.1,2.52),R(20,3,14.9,3,1.8));
        Loft(o,b,Apricot,12,.7,
           R(-2.05,-6.9,23.6,.8,.7),R(.2,-10.2,23.9,4.6,1.66),
           R(9,-10.1,22.1,7.31,2.83),R(16,-8.6,18,6.8,2.3),R(20,-5.3,14.1,3,1));
        Loft(o,b,Apricot,12,.72,
           R(-1.7,17,22.5,.58,.56),R(2.65,12,23.25,6.7,1.53),
           R(9.4,11,22.3,7.5,2.25),R(18,8.6,16.9,5.2,2));
        for(int side=-1;side<=1;side+=2) {
            double i=side;
            // Fine coral eyebrow and hair seam.
            Stick(o+b.At(i*8.5,6.4,26.6),o+b.At(i*15.2,6.75,25.7),.66,.63,Coral);
            Stick(o+b.At(i*8.4,6.2,26.62),o+b.At(i*8.7,12.45,24.5),.73,.57,Coral);
            Stick(o+b.At(i*19.9,4.6,23.6),o+b.At(i*19.7,-1.2,22.92),.6,.8,Coral);
            Loft(o,b,Apricot,12,.82,
                R(-5.2,19.4*i,20.6,.57,.53),R(.35,19.7*i,20.7,3.55,2.33),
                R(10,19.1*i,18.53,5.9,3.77),R(17,15*i,14,5.7,3.46),R(21,10*i,9.2,3,1.94));
            part="Hair / sidelocks";
            Loft(o,b,Apricot,12,.82,
                R(-23.4,18.9*i+sw*.68,13.6,.52,.62),R(-17,23.45*i+sw*.33,14,3.85,4.7,Coral),
                R(-9,25.15*i,13.3,5.35,6.43,Coral),R(4.4,25.52*i,12.7,6.45,6),
                R(14.5,21.7*i,10.8,5.4,5.45),R(19.3,17*i,8.4,3.3,4));
            Loft(o,b,Apricot,11,.81,
                R(-19.2,34*i+sw,4,.62,.62),R(-15,29.5*i+sw*.51,4.4,4.7,5.3,Coral),
                R(-4,29.5*i,5,4.85,8.2,Coral),R(5,27*i,6.4,5.45,8.55),
                R(14,23*i,6,4.4,5));
        }
        Loft(o,b,Apricot,10,.8,R(-8.6,-39+sw*.23,8,.45,.5),
            R(-7.4,-32.3,9.2,6.9,4.25,Coral),R(-2,-28.5,10,5.35,5.55),R(6,-26,10,4.25,4.4));
        part="Hairpin / plum blossom";
        Hairpin(o,b,sw*.68);
    }
    const int CoatLip=0xc56e5f;

    // A slightly lower eye level keeps the short legs visible below the large head.
    static readonly Basis FoxCamera=new Basis(new V(1,0,0),new V(0,-Cos(.16),Sin(.16)),new V(0,Sin(.16),Cos(.16)));
    void FoxClothes(V o,Basis b,double run,double phase,double lean,double down) {
        part="Skirt";
        double swing=Sin(phase)*run*1.15-lean*3;
        // Let the pleats fall towards the knees while lying down.
        Basis skirt=b.Nod(-.55*down);
        V hem=o+(b.y-skirt.y)*19;
        Loft(hem,skirt,Ruby,20,.92,
            R(10.5,swing,-run*2,16,12.8,Wine),R(12.3,swing,-run*2,17.6,13.9,Wine),
            R(17,swing*.5,-run,16.8,13.5),R(23,0,0,13,11.4));
        for(int j=0;j<10;j++) {
            double a=j*Math.PI/5;
            Basis p=skirt.Turn(a);
            V c=hem+skirt.x*swing*.69;
            Loft(c,p,Ribbon,8,.85,R(11.57,0,13.56,3.66,1.1),R(13,0,13.77,3.55,1.2),
                R(17,0,13.15,2.23,.84),R(19,0,11.6,.65,.6));
        }
        part="Jacket";
        Loft(o,b,Olive,16,.78,
            R(19,0,0,14.7,11.6,Ink),R(20.5,0,0,15.36,11.92,ShadeGreen),
            R(22,0,0,15.66,12.33,Fern),R(27,0,0,15.14,11.7),R(37,0,0,12.96,10.83),
            R(41,0,0,11.83,9.6),R(44,0,0,7.1,6.5));
        Stick(o+b.At(8.65,41.4,8.85),o+b.At(-4.15,28.2,12.24),1.18,1.1,ShadeGreen);
        Stick(o+b.At(-10,41.35,8.46),o+b.At(-1.1,35,11.28),1.29,1.18,Fern);
        part="Collar and tassel";
        Loft(o,b,Ruby,16,.8,R(36.77,0,0,12.66,10.8),R(39,0,0,14.83,11.8),R(44,0,0,12.6,9.7),R(46,0,0,9,8));
        Stick(o+b.At(-9,41.7,10.4),o+b.At(0,36.5,13.1),1.01,1.1,Cream);
        Stick(o+b.At(9,41.7,10.4),o+b.At(0,36.5,13.1),1.01,1.1,Cream);
        Bead(o,b,0,37.9,13.86,2.75,2.05,2.1,Gold);
        Stick(o+b.At(-1,37,13),o+b.At(-3.8,26,13.5),.82,.95,Gold);
        Loft(o,b,Gold,10,1,R(22,-4.15,13.45,2.65,1.7),R(23.2,-4,13.45,2.95,1.82,Sun),R(28,-3.8,13.35,1.19,1.17));
        Bead(o,b,0,24,-12.8,3.15,3.2,2.8,Gold);
        for(int i=-1;i<=1;i+=2){
            Bead(o,b,5.4*i,24.5,-12.5,5.5,4.6,3.12,Ribbon);
            Stick(o+b.At(i*1.6,24,-13),o+b.At(i*7,15,-14.1),1.66,2.43,Ruby);
        }
    }
    // Separate upper-arm and forearm arcs. The cuff lags the shoulder;
    // a bent elbow brings the hand up on the forward part of the swing.
    void FoxSleeve(V o,Basis b,int side,double phase,double drive,double speed,double aim,double nap,double breath,Tumble roll,Daze fall,Skid skid) {
        double x=side;
        part=x<0?"Sleeve L":"Sleeve R";
        double pump=x*Cos(phase+.20);
        double cuff=x*Cos(phase-.12);
        double strength=drive*(1-aim)*(1-nap);
        double upper=strength*(pump*(.89+.42*speed)-.15);
        double lower=.30+strength*(cuff*(.92+.33*speed)+.25);
        V shoulder=o+b.At(10.85*x,36,0);
        V elbow=shoulder+b.At(x*(4.75+nap*2-.78*strength),-8.65*Cos(upper)+aim*3,
                               8.65*Sin(upper)+5*aim);
        V wrist=elbow+b.At(x*(4.35-3.32*strength*cuff),-8.05*Cos(lower)+strength*(2.1+1.5*cuff),
                            9.3*Sin(lower)+.65*breath*x);
        if(aim>0)wrist=wrist*(1-aim)+(o+b.At(x*12.8,28,24))*aim;
        if(nap>0)wrist=wrist*(1-nap)+(o+b.At(x*11,27.5,16))*nap;
        if(roll.active)RollArm(roll,b,side,shoulder,ref elbow,ref wrist);
        if(fall.active)FallArm(fall,side,shoulder,ref elbow,ref wrist);
        if(skid.active)BrakeSleeve(skid,side,shoulder,ref elbow,ref wrist);
        Stick(shoulder,elbow,5.2,6.05,Olive);
        V v=elbow-wrist;
        double length=Math.Sqrt(v.Dot(v));
        Basis bell=Aligned(v,b.x);
        Loft(wrist,bell,Olive,12,.72,
          R(-1,0,0,6.68,6.44,Ink),R(.28,0,0,7.35,6.98,Ink),
          R(2.2,0,0,7.44,7.14,Cream),R(4,0,0,7.42,7.12),R(length,0,0,5.91,5.78),
          R(length+3,0,0,3.98,4.31));
        Bead(wrist,bell,-.7,-1.68,0,3.08,2.47,3.08,Skin);
    }
    void FoxFoot(V ground,Basis b,Pose3D p,int index,double run,double nap,double bob,Tumble roll,Daze fall,Skid skid) {
        int side=index==0?-1:1;
        part=side<0?"Leg L":"Leg R";
        Paw pose=p.paws[index];
        double front=pose.z*run+nap*10;
        double height=pose.y*run+nap*1.3;
        V ankle=ground+b.At(Lerp(5.82*side,pose.x,run),3.2+height,front);
        V hip=ground+b.At(5.5*side,17.6+bob-nap*6,0);
        // Bend the knee ahead of the shin, with a higher heel on toe-off.
        double bend=height*(1-.25*Sat(-front/12));
        V knee=ground+b.At(6.12*side,10.2+.56*height+bob*.54,front*.52+2.25+bend*.87+nap*3);
        double pitch=height*(-.045+.028*front/10);
        Basis foot=b.Nod(.24*nap+pitch);
        if(roll.active)RollLeg(roll,side,ref hip,ref knee,ref ankle,ref foot);
        if(fall.active)FallLeg(fall,side,ref hip,ref knee,ref ankle,ref foot);
        if(skid.active)BrakeBoot(skid,side,ref hip,ref knee,ref ankle,ref foot);
        Stick(hip,knee,4.05,3.77,Cream);
        Stick(knee,ankle,3.83,3.58,Ivory);
        Loft(ankle,foot,Ivory,12,.64,
            R(-3.16,0,1.34,3.82,5.46,Ink),R(-2.31,0,1.4,3.96,5.91,Ink),
            R(-1.19,0,1.41,4.06,5.91,Ruby),R(.57,0,1.2,4.09,5.82),
            R(2.93,0,.2,3.92,4.32),R(4.46,0,0,3.74,4.04));
    }
    void FoxModel(Pose3D p,bool neutral) {
        double t=neutral?.6:p.time,run=p.run,phase=2*Math.PI*p.step;
        Tumble roll=Roll(p);
        Daze fall=Stumble(p);
        double nap=p.nap;
        // Each footfall compresses the stance, followed by a push into flight.
        // The torso rises twice per gait cycle, the shoulders twist once.
        // Centre the arm reversal on mid-stance, including shorter contacts at speed.
        double swing=phase+Math.PI*(.5-p.stance);
        double beat=phase*2-2*Math.PI*p.stance;
        double drive=run*(.72+.28*p.speed);
        double amplitude=run*(3.05+2.06*p.speed);
        double bob=amplitude*(.81-Cos(beat));
        double twist=-drive*.167*Cos(swing+.16);
        double breath=neutral?0:.63*Sin(3.52*t)*(1-run);
        double lean=.51*p.bank+drive*.066*Sin(swing-.38);
        Basis body=(neutral?Identity:FoxCamera).Nod(-.08*fall.back).Turn(p.yaw);
        V ground=neutral?new V():new V(0,1,0)-FoxCamera.y*51;
        V waist=ground+body.y*(1.7+bob+breath-9*nap)+body.x*(drive*1.15*Sin(swing-.4));
        Basis torso=body.Lean(lean).Nod(-.12*run-.22*nap+.036*run*Sin(beat-.3)).Turn(twist);
        V neck=waist+torso.At(0,40,0)+body.y*(.25*amplitude*Cos(beat)-.14*amplitude*Sin(beat));
        Basis head=torso.Turn(.8*p.look-.235*Sin(p.yaw)-.79*twist).Nod(neutral?0:.115-.19*nap+.049*run*Cos(beat-.58))
                     .Lean(-.34*lean+nap*.32-p.reach*.14);
        V crown=neck+head.At(0,24.6,0);
        if(roll.active)FoxSpine(ref roll,p,ref torso,ref head,ref waist,ref crown);
        if(fall.active)FallSpine(ref fall,body,ground,ref torso,ref head,ref waist,ref crown);
        Skid skid=BrakePose(p,body,ground);
        if(skid.active)BrakeFoxSpine(ref skid,ref torso,ref head,ref waist,ref crown);
        part="Tail";
        BrushTail(waist,roll.active?roll.floor:body,neutral?0:(1-run)*Sin(t*2.6)*.64+drive*.64*Sin(swing-.88)-p.bank*2,
                  run,nap,neutral?0:.65*(1-run)*Cos(t*3.1),beat,amplitude,roll,fall,skid);
        FoxFoot(ground,body,p,0,run,nap,bob,roll,fall,skid);FoxFoot(ground,body,p,1,run,nap,bob,roll,fall,skid);
        FoxClothes(waist,new Basis(torso.x*.866,torso.y,torso.z*.90),run,swing,lean,fall.back);
        for(int j=0;j<2;j++) {
            double aim=p.reach*((p.action==ActionKind.Grip||((j==1)==(p.yaw>0)))?1:0);
            FoxSleeve(waist,torso,j==0?-1:1,swing,drive,p.speed,aim,nap,breath,roll,fall,skid);
        }
        FoxHead(crown,new Basis(head.x*.953,head.y,head.z*.977),t,swing,run,nap,fall.stars,p.look,roll.fold+fall.ears+.34*skid.brace+.23*skid.rock,skid.squint);
        if(skid.active)BrakeDust(skid,true);
        if(fall.stars>.07)DizzyStars(crown+new V(0,-6,0),fall);
        if(p.nap>.67)Snore(crown+new V(3,-7,0),t);
    }
}
}
