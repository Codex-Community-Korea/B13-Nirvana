using UnityEngine;

namespace EchoRoom {
public sealed partial class ArenaMesh {
    void HitSparks(Battle b,Frame current){
        Impact hit=current.impact;
        if(hit.grade==0)return;
        if(hit.Fall&&hit.age>=11&&hit.age<=29){
            float age=(hit.age-11+blend)/19f;
            Place(current.Pos,0,hit.angle);
            for(int i=0;i<18;i++){
                float a=Tau*i/18;
                Vector3 q=V(Mathf.Sin(a),0,Mathf.Cos(a))*(7+age*(17+i%5*3));
                q+=V(0,1+Mathf.Sin(age*Mathf.PI)*(3+i%3),8);
                Rod(q,q+V(q.x*.38f,2,q.z*.22f),2.5f*(1-age),.01f,i%3==0?0xf6ba79:0xa87963,5);
            }
        }
        float t=(hit.age+blend)/(Mathf.Min(hit.Duration,25)-1);
        if(t>=1)return;
        Frame initial=b.record.frames[Mathf.Max(0,b.frame-1-hit.age)];
        float size=.6f+.21f*hit.grade;
        Place(initial.Pos,initial.lift+30*Battle.PilgrimScale,hit.angle);
        // A crown of hot splinters spreads from the original contact point.
        for(int i=0;i<8+4*hit.grade;i++){
            float a=i*2.4f;
            float u=Mathf.Clamp01(t*(1+i%4*.18f));
            if(u>=1)continue;
            Vector3 v=V(Mathf.Sin(a),Mathf.Cos(a)*.82f+.24f,.24f+.65f*Mathf.Sin(i*7.1f));
            Vector3 tip=V(0,-24*u*u,-7)+v*(12+size*46*u*(2-u));
            Rod(tip-v*(15*size*(1-u)),tip,1.65f*(1-u),.12f,i%3==0?0xffedd2:0xff4620,5);
            if(i%3==1)Orb(tip,1.6f*(1-u),2.4f*(1-u),0xffb640,5);
        }
        if(current.lift>1)return;
        Place(current.Pos,1,hit.angle);
        for(int i=0;i<8;i++){
            float x=(i%2==0?1:-1)*(4+i+9*t);
            Vector3 dirt=V(x,1+Mathf.Sin(t*Mathf.PI)*(2+i%4),-t*(i+4)*3);
            Orb(dirt,(1-t)*size*3.2f,(1-t)*2,0xb17850,5);
        }
    }

    void Farewell(Echo e,float ticks){
        Point p=e.body.Pos;
        bool saved=e.saved>0;
        int light=saved?Gold:0xffbc72;
        float t=Mathf.Clamp01(ticks/Echo.FadeTicks);
        if(t<1){
            Frame last=e.tape.frames[e.tape.frames.Count-1];
            last.fire=false;last.tracking=true;last.impact=new Impact();
            int first=triangles.Count;
            Actor(p,e.body.aim,light,true,false,last,true);
            // The disappearing edge should not leave a complete, detached
            // afterimage floating behind it.
            wakes.RemoveAt(wakes.Count-1);
            // Clip the actual character mesh at a rising, uneven edge. Its
            // fragments float upward after each layer dissolves.
            float cut=(68*Mathf.Min(1,t*1.38f)-5)*Battle.PilgrimScale;
            int write=first;
            for(int i=first;i<triangles.Count;i+=3){
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                float y=(vertices[a].y+vertices[b].y+vertices[c].y)/(3*Unit)-last.lift;
                if(y<cut+(i%17)*.29f)continue;
                if(y<cut+8)colors[a]=colors[b]=colors[c]=Shade(light,1);
                triangles[write++]=a;triangles[write++]=b;triangles[write++]=c;
            }
            triangles.RemoveRange(write,triangles.Count-write);
            Place(p,last.lift,0);
            for(int i=0;i<66;i++){
                float row=(i*37%67)/67f;
                float u=(t-row*.57f)*2;
                if(u<0||u>=1)continue;
                float r=(1-u)*1.9f;
                Vector3 spark=Polar(7*Battle.PilgrimScale+u*(10+i%19),(3+row*49)*Battle.PilgrimScale+u*(16+i%28),i*2.4f+u);
                Rod(spark,spark+Vector3.up*(r*3),r,.06f,i%4==1?White:light,4);
            }
            Ring(p,14+t*19,2,1.8f*(1-t),light,32);
        }
        if(!saved)return;
        float rise=Mathf.SmoothStep(0,1,t*2);
        Place(p,26+3*Mathf.Sin(anim*.07f),0);
        Orb(Vector3.zero,4*rise,7*rise,0xffefb1,6);
        for(int k=0;k<12;k++){
            float angle=anim*.045f+k*Tau/12;
            Rod(Polar(9*rise,0,angle),Polar((k%3==0?16:12)*rise,0,angle),1.2f,.65f,Gold,5);
        }
        Ring(p,19,2,1.5f,Gold,36);
    }

    void Tower(Point p,float angle,float rise,float charge){
        // The intact clockwork rises through the ground at full scale.
        Place(p,-53*(1-rise),angle);
        Rod(V(0,1,0),V(0,6,0),22,18,Black,12);
        Rod(V(0,6,0),V(0,9,0),18,16,Brass,12);
        Rod(V(0,9,0),V(0,31,0),15,9,0x49332b,10);
        for(int j=0;j<6;j++){
            float a=Tau*j/6;
            Rod(Polar(17,5,a),Polar(11,31,a),2,1.2f,Brass,6);
            Rod(Polar(11,31,a),Polar(16,46,a),2.6f,0,Trim,6);
        }
        Rod(V(0,29,0),V(0,32,0),14,15,Gold,10);
        Orb(V(0,40,0),7+charge*3,12,charge>.75f?0xd77d40:0x803922);
        Rod(V(0,39,0),V(0,39,18),5,4,Brass);
        Orb(V(0,39,18),2+charge*3,2+charge*3,charge>.8f?0xffd291:0x803822);
    }
    void Conjure(Battle b){
        Point p=b.landing;
        float age=b.age-1+blend;
        float wind=FadeStep(age,0,32);
        float heave=FadeStep(age,b.beat-21,b.beat);
        float settle=1-FadeStep(age,b.beat,b.beat+18);
        float radius=36+3*wind+heave*4;
        if(settle>.01f&&wind>.01f){
            FaceClock(p,radius*wind,heave,DialField,false);
            for(int i=0;i<12;i++){
                Point ray=Point.Dir(Tau*i/12+.35f*(1-wind));
                float r=radius*(.7f+.33f*wind);
                Line(p+ray*(r-4),p+ray*(r+2),2.6f,1.5f*settle,Brass);
            }
        }
        if(b.age<b.beat&&heave>0)Tower(p,(b.pos-p).Angle,heave,0);
        // Local chunks of earth and brass dust follow the rising mechanism.
        for(int i=0;i<32;i++){
            float u=Mathf.Clamp01((age-b.beat+20-i%8)/28);
            if(u<=0||u>=1)continue;
            Point dir=Point.Dir(i*2.4f);
            float h=1+4*u*(1-u)*(9+i%7*3);
            Point at=p+dir*(15+u*(14+i%4*6));
            if(i%3==0)Flake(at,h,.85f*(1-u),5*(1-u),i+u*5,Brass);
            else{
                Place(at,h,i+u*4);
                Orb(Vector3.zero,(1-u)*(2+i%4),3*(1-u),i%2==0?0x60433a:0x3e3234,5);
            }
        }
    }
    void RushTrail(Battle b){
        Point d=Point.Dir(b.facing),side=new Point(-d.y,d.x);
        Point end=b.landing+d*Battle.ClearReach(b.landing,d,98);
        if(b.age<=b.beat){
            float charge=b.age/(float)b.beat;
            Causeway(b.windback,d,0,(end-b.windback).Length,62,charge,RamField,2.34f);
            for(int i=0;i<18;i++){
                Point edge=b.windback+side*(i%2==0?58:-58);
                float f=Mathf.Repeat(i/18f+anim*.018f,1);
                float r=ReachFloor(edge,d,(end-b.windback).Length,true);
                if(r>8)Flake(edge+d*(r*f),6+4*f,1.5f,(10+20*f)*charge,b.facing+f,Gold);
            }
        }
        if(b.age<b.beat-Battle.RushTicks)return;
        float impact=Mathf.Clamp01((b.age-b.beat)/12f);
        Place(b.core,0,b.facing);
        for(int i=0;i<15;i++){
            float a=-1.35f+i*.19f;
            Vector3 tip=V(59*Mathf.Sin(a),32+13*Mathf.Cos(a),88*Mathf.Cos(a));
            tip+=V(25*Mathf.Sin(a),i%3*14,22)*impact;
            if(!Battle.Obstructed(b.core,b.core+d*tip.z+side*tip.x))Rod(tip-V(0,4,36+i%5*6),tip,(1-impact)*3,.1f,i%2==0?Gold:0xff6141,5);
        }
    }
    void FinalCross(Battle b){
        int age=b.finalTick;
        bool strike=age>=Battle.FinalWarning;
        float time=strike?1-(age-Battle.FinalWarning)/17f:age/(float)Battle.FinalWarning;

        for(int i=0;i<2;i++){
            Point axis=Point.Dir(b.finalAngle+i*Mathf.PI*.5f);
            float Reach(Point ray){
                float x=(672-Mathf.Sign(ray.x)*(b.finalAim.x-480))/Mathf.Max(.0001f,Mathf.Abs(ray.x));
                float y=(432-Mathf.Sign(ray.y)*(b.finalAim.y-320))/Mathf.Max(.0001f,Mathf.Abs(ray.y));
                return Mathf.Min(x,y);
            }
            float back=Reach(axis*(-1)),front=Reach(axis);
            Fault(b.finalAim,axis,back,front,Battle.FinalWidth,Battle.FinalWarning-age,CrossField,2.44f+i*.09f);
        }
        FaceClock(b.finalAim,34,time,GateField,false,0,Tau,2.68f);
        Crown(b.finalAim,32,time,Battle.FinalWarning-age,false,Gold);
    }
}
}
