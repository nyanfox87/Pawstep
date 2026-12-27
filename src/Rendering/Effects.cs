using System;

namespace Pawstep {
internal sealed partial class Sculpt {
    void DizzyStars(V head,Daze fall) {
        double t=fall.t,amount=fall.stars;
        // Keep the halo upright as the head rolls back. The orbit decelerates
        // with the spin and tightens as the character regains balance.
        double sweep=fall.sign*(4.45*t+1.66*(1-Math.Exp(-3*t)));
        for(int k=0;k<3;k++) {
            double a=sweep+k*2.0943951;
            V c=head+new V((29+8*amount)*Cos(a),-42+10*Sin(a)+2*fall.back,40*Sin(a));
            double size=(.93+.14*Sin(k*4+8*t)+.16*Sin(a))*amount;
            for(int j=0;j<5;j++) {
                double q=a*.61+j*Math.PI*.4;
                Rod(c,c+new V(Cos(q),Sin(q),0)*(6.2*size),3.15*size,.42*size,Stars);
            }
        }
    }
    void Snore(V head,double t) {
        for(int k=0;k<2;k++) {
            double f=(.55*t+.5*k)%1,r=3.5+f*3.4;
            V a=head+new V(16+f*23,-27-32*f,31);
            V tl=a+new V(-r,-r,0),tr=a+new V(r,-r,0),bl=a+new V(-r,r,0),br=a+new V(r,r,0);
            Rod(tl,tr,1.35,1.35,Line);Rod(tr,bl,1.35,1.35,Line);Rod(bl,br,1.35,1.35,Line);
        }
    }
}
}
