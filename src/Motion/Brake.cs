using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    // The motion controller maps the instant of arrest to phase .52 regardless
    // of the approach speed. The recovery then uses a fixed length of time.
    struct Skid {
        internal bool active;
        internal double u,mix,power,brace,coil,rock,settle,flick,squint;
        internal V ground,hip;
        internal Basis floor;
        internal V At(double x,double h,double z){return ground+floor.At(x,h,z);}
        internal V Blend(V a,V b){return a*(1-mix)+b*mix;}
    }
    static Skid BrakePose(Pose3D p,Basis floor,V ground) {
        Skid s=new Skid();
        if(p.action!=ActionKind.Brake)return s;
        s.active=true;s.floor=floor;s.ground=ground;
        double u=s.u=p.progress;
        s.mix=Ease(0,.175,u)*(1-Ease(.80,1,u));
        s.power=.77+.23*p.brakePower;
        s.brace=s.power*Ease(.035,.23,u)*(1-Ease(.48,.665,u));
        s.coil=Pulse(.025,.108,.235,u);
        s.rock=s.power*Pulse(.475,.654,.822,u);
        s.settle=Pulse(.71,.829,.97,u);
        s.flick=Ease(.22,.545,u)*(1-Ease(.56,.85,u));
        s.squint=Ease(.16,.26,u)*(1-Ease(.45,.59,u));
        return s;
    }
    static void BrakeFoxSpine(ref Skid s,ref Basis torso,ref Basis head,ref V waist,ref V crown) {
        double b=s.brace,r=s.rock;
        double angle=.56*b-.24*r+.075*s.settle-.15*s.coil;
        double face=.12+.22*b-.24*r+.055*s.settle;
        double h=17.6-5.8*b-4.2*s.coil-6.25*r+1.65*s.settle;
        s.hip=s.At(0,h,-3.1*b+2.55*r);
        Basis chest=s.floor.Nod(angle).Turn(-.09*b);
        Basis skull=s.floor.Turn(-.235*s.floor.z.x).Nod(face).Lean(-.047*b+.03*r);
        waist=s.Blend(waist,s.hip-chest.y*15.9);
        crown=s.Blend(crown,s.hip+chest.y*24.1+skull.y*24.6);
        torso=BlendBasis(torso,chest,s.mix);
        head=BlendBasis(head,skull,s.mix);
    }
    static void BrakeSleeve(Skid s,int side,V shoulder,ref V elbow,ref V wrist) {
        // The hands swing forward as the body leans away from the stop.
        double b=s.brace,r=s.rock;
        double upper=1.24*b-.72*r+side*.13*b;
        double lower=.30+1.22*b-.78*r+side*.09*b;
        V e=shoulder+s.floor.At(side*(4.75+1.6*r),-8.65*Cos(upper),(8.65+1.7*b)*Sin(upper));
        V w=e+s.floor.At(side*(4.35-3*b+3*r),-8.05*Cos(lower),(9.3+3.2*b)*Sin(lower));
        elbow=s.Blend(elbow,e);wrist=s.Blend(wrist,w);
    }
    static void BrakeBoot(Skid s,int side,ref V hip,ref V knee,ref V ankle,ref Basis foot) {
        // Stagger the lead heel, then lift each boot back under the pelvis.
        double offset=side<0?0:.105;
        double step=Ease(.507+offset,.702+offset,s.u);
        double kick=s.power*Ease(.025+.34*offset,.19+.34*offset,s.u)*(1-step);
        double pitch=(.48+.065*side)*kick;
        double lift=4.35*Sin(Math.PI*step);
        double height=3.2*Cos(pitch)+4.52*Sin(pitch)+lift;
        V a=s.At(side*(5.82+2.55*kick),height,(15.4-side*2.3)*kick);
        V h=s.hip+s.floor.x*(side*5.5);
        V k=h*.51+a*.49+s.floor.At(side*(.46+1.4*kick),-.2+3.55*kick+2.1*s.rock+lift*.49,2.25+3.8*s.rock);
        hip=s.Blend(hip,h);knee=s.Blend(knee,k);ankle=s.Blend(ankle,a);
        foot=BlendBasis(foot,s.floor.Nod(pitch).Turn(.14*side*kick),s.mix);
    }
    static void BrakeBrush(Skid s,ref V p,ref V a,ref V b,ref V end) {
        // Keep the brush clear of the ears in profile. Its tip follows
        // the weight shift a fraction later than the root.
        double drag=Ease(0,.13,s.u)*(1-Ease(.59,.91,s.u));
        double curl=Pulse(.44,.66,.85,s.u);
        double bounce=Pulse(.65,.82,.97,s.u);
        p=s.Blend(p,s.hip+s.floor.At(0,3,-8));
        a=s.Blend(a,s.At(15,16+5*s.flick,-23-8*drag));
        b=s.Blend(b,s.At(39-10*drag,48-20*drag+21*s.flick,-25-27*drag-13*s.brace));
        end=s.Blend(end,s.At(50-23*drag+8*curl,19+8*drag+11*s.flick+15*curl-8*bounce,
                            -7-46*drag-10*s.brace+11*curl));
    }
    static void BrakeCatBody(Skid s,ref V belly,ref V chest,ref V pelvis,ref V root) {
        double b=s.brace,r=s.rock;
        belly=s.Blend(belly,s.At(0,27-6*b-5*r,-2-4*b+3*r));
        chest=s.Blend(chest,s.At(0,34-12*b-11*r,12-5*b+5*r));
        pelvis=s.Blend(pelvis,s.At(0,22+8*b-4*r,-15-6*b+3*r));
        root=s.Blend(root,s.At(0,7*b-4*r,-5*b+3*r));
    }
    static void BrakeCatHead(Skid s,ref V head,ref Basis skull) {
        double b=s.brace,r=s.rock;
        V c=s.At(0,52-9*b-15*r-3*s.coil+2*s.settle,15.8-8*b+10*r);
        Basis face=s.floor.Turn(-.395*s.floor.z.x).Nod(.545+.17*b-.29*r+.07*s.settle);
        head=s.Blend(head,c);
        skull=BlendBasis(skull,face,s.mix);
    }
    static void BrakeCatPaws(Skid s,bool front,double side,ref V hip,ref V joint,
                             ref V ankle,ref V foot,ref V hock) {
        double b=s.brace,r=s.rock;
        double step=Ease(.50+(side>0?.08:0),.72+(side>0?.08:0),s.u);
        double reach=s.power*Ease(.04,.18,s.u)*(1-step);
        double x=side*(front?10.4+3.4*reach:14+2*b);
        double z=front?16.9+(18.5-side*1.7)*reach:-10.1+5*b;
        double high=front?30-11*b-9*r:23+8*b-4*r;
        double lift=front?4*Sin(Math.PI*step):0;
        V a=s.At(x,4.9+lift,z);
        V h=s.At(side*10.2,high,front?14-5*b+5*r:-15-5*b+2*r);
        V mid=h*.51+a*.49+s.floor.At(side*1.5,1,front?-5+3*b:5);
        hip=s.Blend(hip,h);joint=s.Blend(joint,mid);
        foot=s.Blend(foot,a);ankle=s.Blend(ankle,a+s.floor.At(0,2,-2.9));
        hock=s.Blend(hock,a+s.floor.At(0,5.7,-7.3));
    }
    static void BrakeCatTail(Skid s,V root,ref V a,ref V mid,ref V tip) {
        double b=s.brace,f=s.flick;
        a=s.Blend(a,root+s.floor.At(5,32+7*b,-46+9*f));
        mid=s.Blend(mid,root+s.floor.At(21+8*f,66+14*b,-41-9*b+16*f));
        tip=s.Blend(tip,root+s.floor.At(26+7*f,72-11*b+4*f,-29-25*b+43*f));
    }
    // Two short, staggered bursts of dust at the heels. Positions are in
    // the ground plane so particles always trail the direction of travel.
    void BrakeDust(Skid s,bool fox) {
        for(int j=0;j<4;j++) {
            double u=(s.u-.164-j*.09)/.34;
            if(u<=0||u>=1)continue;
            int side=j%2==0?-1:1;
            double size=Sin(Math.PI*u)*s.power;
            if(size<.15)continue;
            double z=(fox?5:11)-(57+j*4)*u;
            V c=s.At(side*(10+17*u),3.5+9*u*u,z);
            Rod(c,c+s.floor.At(1.2*side,1.4,3.5),4.35*size,3.15*size,Milk);
            V fleck=c+s.floor.At(side*(2+2*u),2+4*u,-8);
            Rod(fleck,fleck-s.floor.z*(4*size),1.55*size,.44*size,Milk);
        }
    }
}
}
