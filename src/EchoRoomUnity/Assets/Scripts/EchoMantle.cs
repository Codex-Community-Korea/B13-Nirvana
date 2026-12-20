using UnityEngine;
using System.Collections.Generic;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    // Only the renderer interpolates the two materials. The simulation already
    // treats a cleansed echo as friendly on the frame the bullet hits.
    float recovery=1,echoAlpha=1;
    Point drift;
    struct Wake {
        public Matrix4x4 torso;
        public Point position,trail;
        public float gold,opacity,time,lift;
        public int seed;
    }
    readonly List<Wake> wakes=new List<Wake>(6);

    void Mantle(Vector3 lag,float speed){
        Matrix4x4 inverse=model.inverse;
        float loss=1-recovery;
        // Two tiers of hand-cut, overlapping feather-shaped pieces. They share
        // the torso transform but the tips drag behind the shoulder.
        for(int j=0;j<3;j++)for(int i=0;i<14;i++){
            float a=Tau*(i+.37f*j)/14;
            if(Mathf.Cos(a)>.84f)continue;
            float noise=Mathf.Sin(17*i+33*j);
            float shiver=Mathf.Sin(anim*.077f+i*2.37f+j);
            float y=j==2?24:39-j*4;
            float fall=(j==2?15:8)+2.7f*noise+loss*2;
            float r=j==2?9:8+j*2;
            Vector3 Feather(float u,float v){
                float theta=a+u*(.34f-.16f*v)+v*(.16f+noise*.1f);
                float radius=r+v*(5+noise+loss*2+shiver*.9f);
                Vector3 q=Polar(radius,y-v*fall,theta);
                q.z*=.79f;
                q.z-=v*v*(1.1f+speed*3+lag.z);
                q.x-=v*v*lag.x*3;
                q.y+=v*v*(shiver+speed*1.4f);
                return q;
            }
            Vector3 l=Feather(-1,0),r0=Feather(1,0),c=Feather(0,.38f);
            Vector3 a0=Feather(-1,.78f),a1=Feather(-.43f,.63f),a2=Feather(.09f,1.04f),a3=Feather(.53f,.73f),a4=Feather(.87f,.88f);
            int first=vertices.Count;
            Quad(l,r0,a4,c,0x4c3634);
            Quad(l,c,a1,a0,0x402b30);
            Quad(c,a4,a3,a2,0x281f24);
            Quad(a1,c,a2,a2,0x342733);
            for(int n=first;n<vertices.Count;n++){
                Vector3 q=inverse.MultiplyPoint3x4(vertices[n]);
                uvs[n]=V(.515f-q.x*.0072f,.05f+q.y*.0175f,3);
            }
            Rod(l,a0,.092f,.037f,Brass,3);
            if((i+j)%2==0)Rod(c,a2,.081f,.025f,Brass,3);
        }
        // The cut stone is visible both from the muzzle side and from behind.
        for(int sign=-1;sign<=1;sign+=2){
            Vector3 h=V(0,34,sign*8.55f);
            Rod(h+Vector3.up*2.4f,h,0,1.54f,Trim,6);
            Rod(h,h-Vector3.up*2.4f,1.54f,0,Brass,6);
            layer=4;
            Orb(h+V(0,0,sign*1.24f),.91f,1.28f,White,8);
            layer=0;
            for(int side=-1;side<=1;side+=2){
                Vector3 from=h+V(0,0,sign*.4f);
                for(int k=1;k<=5;k++){
                    Vector3 to=V(side*k*1.68f,34-1.6f*k+Mathf.Sin(k*3.8f+side),sign*(8.5f-k*.54f));
                    Rod(from,to,.15f,.09f,Brass,4);from=to;
                }
            }
        }
        Point lagging=drift.Length>.01f?drift:new Point(-1.5f-lag.x*2.2f,1.4f+lag.z);
        wakes.Add(new Wake{torso=model,trail=lagging,gold=recovery,opacity=echoAlpha,time=anim,seed=slot});
    }

    void FinishEcho(int first,Vector3 heart,Point p,float aim,Frame pose){
        int last=wakes.Count-1;
        Wake w=wakes[last];w.position=p;w.lift=pose.lift;
        if(drift.Length<.01f&&pose.gait.travel.Length>.6f)w.trail=pose.gait.travel*(-1.25f);
        wakes[last]=w;
        // Preserve the original UV layer. A wave travels from the core to the
        // fingertips, cowl and boots using the actual articulated vertex radii.
        float front=Mathf.Lerp(-.23f,1.12f,recovery);
        for(int i=first;i<vertices.Count;i++){
            Vector3 uv=uvs[i];
            float v=recovery;
            if(v>0&&v<1){
                float d=Vector3.Distance(heart,vertices[i]);
                v=FadeStep(front,d-.16f,d+.20f);
            }
            uv.z=30+uv.z+.4f*v;
            uvs[i]=uv;
            Color32 c=colors[i];c.a=(byte)((sightOccluder?0:128)+Mathf.RoundToInt(127*echoAlpha));colors[i]=c;
        }
    }
    void DrawWakes(){
        float old=anim;
        foreach(Wake w in wakes){
            anim=w.time;
            if(w.opacity<.01f)continue;
            float gold=w.gold,smoke=1-FadeStep(gold,.07f,.79f);
            float flare=Mathf.Sin(Mathf.PI*gold);
            Place(w.position,.48f,0);
            float depth=Motif(28,w.opacity*Mathf.Clamp01(1-w.lift/36));
            Quad(V(-15,0,-11),V(15,0,-11),V(15,0,11),V(-15,0,11),White,1,
                V(-1,-1,depth),V(1,-1,depth),V(1,1,depth),V(-1,1,depth));
            Vector3 shift=V(w.trail.x,0,-w.trail.y)*Unit;
            if(gold>.12f&&w.trail.Length>.1f&&w.opacity>.03f){
                for(int j=1;j<=2;j++){
                    model=Matrix4x4.Translate(shift*j)*w.torso;
                    layer=0;
                    float amount=(j==1?.28f:.13f)*w.opacity*gold;
                    // A slim shell behind the real coat catches the sunset.
                    layer=26;
                    int start=vertices.Count;
                    Band(26,9,12,8,32,11,7,White,.07f,3,-3,0,8);
                    Band(26,32,11,7,39,6,5,White,0,0,0,0,8);
                    Band(26,39,6,6,47,6,6,White,0,0,0,0,8);
                    Band(26,47,6,6,53,0,0,White,0,0,0,-1,8);
                    for(int i=start;i<vertices.Count;i++)uvs[i]=V(0,0,Motif(26,amount));
                    layer=0;
                }
            }
            model=w.torso;
            if(smoke>.01f)for(int i=0;i<8;i++){
                float s=(i%2==0?1:-1);
                Vector3 Tail(float t,float edge){
                    float a=t*8-anim*.064f+i*1.6f;
                    float x=i<2?6:9;
                    float y=i<2?38:i<5?33:19;
                    float spread=i<2?17:-18;
                    return V(s*(x+(i<2?6:12)*t+Mathf.Sin(a)*t*2.7f),
                        y+spread*t+2*Mathf.Cos(1.5f*a)*t+edge*(1-t)*3.1f,-3-7*t+3*Mathf.Cos(a));
                }
                float k=Motif(25,smoke*w.opacity);
                for(int n=0;n<14;n++){
                    float u=n/14f,v=(n+1)/14f;
                    Quad(Tail(u,-1),Tail(v,-1),Tail(v,1),Tail(u,1),White,1,V(u,-1,k),V(v,-1,k),V(v,1,k),V(u,1,k));
                }
            }
            for(int side=-1;side<=1;side+=2){
                float r=3.2f+smoke*2+flare*7;
                Vector3 h=V(0,34,10.8f*side);
                if(w.opacity<.025f)continue;
                r*=w.opacity;
                float k=Motif(27,gold);
                Quad(h+V(-r,-r,0),h+V(r,-r,0),h+V(r,r,0),h+V(-r,r,0),White,1,V(-1,-1,k),V(1,-1,k),V(1,1,k),V(-1,1,k));
            }
            for(int i=0;i<26;i++){
                float v=Mathf.Repeat(anim*.013f+i*.438f+w.seed*.23f,1);
                float a=i*2.4f+v*1.8f;
                float strength=Mathf.Sin(v*Mathf.PI)*w.opacity;
                float radius=8+Mathf.Sin(i*3.7f)*3+v*5+flare*12;
                Point p=w.position+Point.Dir(a)*radius;
                float rise=2+v*(i%3==0?39:11+smoke*21)+w.lift;
                if(flare>0)rise+=flare*gold*24;
                Flake(p,rise,strength*(.27f+flare*.26f),strength*(1+flare*3),a,gold<.25f?Scarlet:Trim);
            }
        }
        anim=old;
    }
}
}
