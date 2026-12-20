using UnityEngine;

namespace EchoRoom {
public sealed partial class ArenaMesh {
    // Render the impact on the shell, inside the generous gameplay hit radius.
    void WardenSparks(Battle b){
        foreach(WardenHit hit in b.impacts){
            if(hit.force<=0)continue;
            float age=b.frame-1-hit.at+blend;
            float t=age/(hit.critical?18f:13f);
            if(t<0||t>=1)continue;
            float strength=Mathf.Sqrt(hit.force);
            int hot=hit.linked?0x8cffff:hit.critical?0xffef9b:0xff9261;
            int ember=hit.linked?0x35cddd:hit.critical?0xffb629:0xe85533;
            Place(hit.Contact,hit.height,hit.outward.Angle);
            float flare=Mathf.Max(0,1-t*3.2f)*strength;
            if(flare>0){
                Orb(Vector3.zero,6*flare,7*flare,White,7);
                for(int i=0;i<4;i++){
                    float a=i*Tau/4+.46f;
                    Rod(V(0,0,2),V(Mathf.Cos(a),Mathf.Sin(a),.25f)*((i%2==0?23:13)*flare),2*flare,0,hot,5);
                }
            }
            int count=hit.critical?13:hit.force<.75f?5:8;
            for(int k=0;k<count;k++){
                float a=Tau*k/count+hit.at*.892f;
                float u=Mathf.Clamp01(t*(1+.15f*(k%3)));
                if(u>=1)continue;
                Vector3 velocity=V(Mathf.Cos(a),Mathf.Sin(a)+.29f,.36f+.41f*Mathf.Sin(k+.3f));
                float distance=(20+(k*7+hit.at)%23)*strength;
                Vector3 head=velocity*(distance*u*(1.72f-.72f*u))-Vector3.up*27*u*u;
                Vector3 tail=head-(velocity-Vector3.up*u*.68f)*(10*strength*(1-u));
                Rod(tail,head,.16f,1.35f*strength*(1-u),k%3==0?White:k%2==0?hot:ember,4);
            }
            if(hit.linked){
                float r=5+26*t;
                for(int i=0;i<16;i++){
                    float a=Tau*i/16;
                    Rod(V(Mathf.Cos(a)*r,Mathf.Sin(a)*r,3),V(Mathf.Cos(a+.29f)*r,Mathf.Sin(a+.29f)*r,3),
                        .97f*(1-t),.65f*(1-t),hot,4);
                }
            }
        }
    }
}
}
