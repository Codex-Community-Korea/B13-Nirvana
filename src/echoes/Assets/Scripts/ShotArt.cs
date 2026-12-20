using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    Discharge LastShot(int actor){
        Discharge best=default(Discharge);
        if(sceneGame!=null&&!isReplay)foreach(var s in sceneGame.reports)
            if(s.slot==actor&&s.tick>best.tick&&s.tick<=sceneGame.frame)best=s;
        return best;
    }
    void Tracer(Point p,float angle,float h,bool main){
        Place(p,h,angle);
        // A short jacketed round with a tapered trace, visible edge-on.
        Rod(V(0,0,-14),V(0,0,-2.5f),.055f,.43f,main?0xd78e4e:0x899cad,5);
        Rod(V(0,0,-2.5f),V(0,0,.1f),.59f,.52f,main?0xffe5aa:0xd5e5ee,6);
        Rod(Vector3.zero,V(0,0,1.26f),.54f,.055f,0xfff6df,6);
    }
    void EnemyRound(Shot s,bool frozen){
        bool turret=s.owner==-2;
        float travel=(s.pos-s.origin).Length;
        float h=turret?Mathf.Lerp(39,18,Mathf.Clamp01((travel-17)/108)):17;
        Point p=s.pos-s.v*(frozen?0:1-blend);
        if(turret&&travel<18)return;
        Place(p,h,s.v.Angle);
        int ember=turret?0xd9673e:s.returning?0xff6942:0xedaf66;
        int core=turret?0xffbc81:0xffe5ad;
        float size=turret?.81f:1;
        model*=Matrix4x4.Scale(Vector3.one*size);
        if(!frozen)Rod(V(0,0,-17),V(0,0,-3),.1f,1.62f,ember,6);
        Rod(V(0,0,-5),V(0,0,1),2.4f,3.2f,0x552f23,8);
        Rod(V(0,0,1),V(0,0,6),3.2f,.2f,core,8);
        Rod(V(0,0,-3),Vector3.zero,3.1f,3.35f,ember,8);
        float spin=frozen?0:anim*.115f;
        int n=turret?3:6;
        for(int j=0;j<n;j++){
            float a=j*Tau/n+spin;
            Vector3 radial=V(Mathf.Cos(a),Mathf.Sin(a),0);
            Vector3 tip=radial*(turret?4.3f:6.2f)-Vector3.forward*(turret?8:2);
            Rod(radial*2+Vector3.forward,tip,1.06f,.41f,j%2==0?core:ember,4);
            if(!turret)Rod(tip,V(Mathf.Cos(a+Tau/n),Mathf.Sin(a+Tau/n),0)*6.2f-Vector3.forward*2,.56f,.56f,Brass,4);
        }
        if(frozen)Ring(p,10,2,1,0xb08052,16);
    }
    void GunEffects(Battle b){
        foreach(var s in b.reports){
            if(s.tick==0)continue;
            float age=anim-s.tick+1;
            bool player=s.slot==6;
            if(age<0||age>(player?18:12))continue;
            int flame=s.green?Mint:s.hostile?Scarlet:player?0xffb538:0x75ceff;
            Point tip=s.tip;
            if(!player&&b.formation>=1&&b.frame<25&&s.slot>=0&&s.slot<b.echoes.Count)
                tip+=ArrivalOffset(b,s.slot,b.echoes[s.slot].body.Pos);
            Place(tip,s.height,s.heading);
            if(age<4){
                float k=1-age*.25f;
                Orb(V(0,0,2),4.4f*k,4.4f*k,flame,6);
                Rod(Vector3.zero,V(0,0,15*k),3.6f*k,.08f,0xfff6d8,6);
                if(player)for(int j=-1;j<=1;j+=2){
                    Vector3 vent=V(2*j,0,-8);
                    Rod(vent,vent+V(6*j,2,-2)*k,1.25f*k,.08f,flame,5);
                }
                for(int i=0;i<7;i++){
                    float a=i*Tau/7+s.tick;
                    Vector3 end=V(Mathf.Sin(a)*6,Mathf.Cos(a)*6,8+i%3*4)*k;
                    Rod(end*.3f,end,1.35f*k,.07f,flame,4);
                }
            }
            if(!player){
                float fade=1-age/12;
                Rod(V(0,0,age),V(0,0,age*2+10),1.4f*fade,.08f,flame,5);
                continue;
            }
            if(s.midnight&&age<10){
                float r=6+age*.65f,size=.65f*(1-age*.1f);
                Vector3 DialPoint(float a,float length){return V(Mathf.Sin(a)*length,Mathf.Cos(a)*length,12);}
                for(int j=0;j<24;j++){
                    float a=Tau*j/24;
                    Rod(DialPoint(a,r),DialPoint(a+Tau/24,r),size,size,flame,4);
                    if(j%2==0)Rod(DialPoint(a,r),DialPoint(a,r*.75f),size,.1f,White,4);
                }
                Rod(V(0,0,12),DialPoint(age*.77f,r*.8f),size,.08f,White,4);
                Rod(V(0,0,12),DialPoint(-1.2f,r*.54f),size,.08f,flame,4);
            }
            if(age<18){
                for(int i=0;i<3;i++){
                    float t=age+i*1.5f;
                    Vector3 q=V(Mathf.Sin(t*.42f+i)*t*.21f,t*.49f,4+t*.38f);
                    float w=(1-age/18)*.55f;
                    Rod(q,q+V(Mathf.Cos(t*.45f+i)*2,2.6f,.7f),w,w*.16f,0xc8b6ae,4);
                }
            }
        }
    }
}
}
