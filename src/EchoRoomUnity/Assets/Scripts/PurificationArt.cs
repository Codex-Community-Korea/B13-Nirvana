using UnityEngine;

namespace EchoRoom {
public sealed partial class ArenaMesh {
    const int Mint=0x20ff82,Scarlet=0xff293e,Ice=0xdaffed;
    void GreenBullet(Shot s){
        float h=(s.bore>0?s.bore:29*Battle.PilgrimScale)+s.lift;
        Place(s.pos,h,s.v.Angle);
        float spin=anim*.52f;
        for(int j=0;j<2;j++){
            Vector3 last=Vector3.zero;
            for(int k=1;k<=9;k++){
                float a=spin+k*.55f+Mathf.PI*j;
                Vector3 p=V(5*Mathf.Sin(a),5*Mathf.Cos(a),-k*5f);
                Rod(last,p,2.4f-k*.19f,2.2f-k*.19f,j==0?Mint:0x00ce86,5);
                last=p;
            }
        }
        Rod(V(0,0,-38),V(0,0,7),.7f,3.9f,Ice,7);
        Orb(Vector3.zero,7,7,Mint,9);
        Orb(V(0,1,-5),4,4,Ice,7);
        Ring(s.pos,11,3,2,Mint,16);
    }
    void CleanseLight(Battle b){
        if(b.flashLeft>0){
            float t=1-b.flashLeft/30f;
            float r=Battle.CleanseRadius*(1-(1-t)*(1-t));
            Ring(b.flashAt,r,4,4*(1-t)+.5f,Mint,48);
            Ring(b.flashAt,.82f*r,5,2*(1-t),Ice,40);
            Place(b.flashAt,0,0);
            for(int i=0;i<16;i++){
                float a=i*Tau/16+.36f*t;
                Vector3 p=Polar(.8f*r,(12+8*(i%4))*t+3,a);
                Rod(p,p+Vector3.up*14*(1-t),1.3f*(1-t),.18f,i%2==0?Mint:Ice,4);
            }
        }
    }
    void EchoAura(Echo e,Point p){
        if(e.taint>0&&!e.fallen)
            Arc(p,23,-Mathf.PI/2,Tau*e.taint/100f,3.7f,e.taint>=70?Pink:Violet,false);
    }
    void Crystal(Point p,int health){
        if(health<=0)return;
        float h=32+Mathf.Sin(anim*.11f)*4;
        Place(p,h,anim*.04f);
        Rod(V(0,-20,0),Vector3.zero,0,11,0xc31443,6);
        Rod(Vector3.zero,V(0,20,0),11,0,Scarlet,6);
        for(int i=0;i<3;i++){
            Vector3 q=Polar(12,0,i*Tau/3);
            Rod(q,V(0,21,0),1,.45f,0xffd0bd,4);
        }
        FaceClock(p,25,.68f,MemoryField,false);
        Ring(p,17,h,1.4f,0xff8871,24);
    }
    void RitualArt(Battle b){
        if(b.interrupted)return;
        if(b.pattern==Art.Toll){
            for(int i=0;i<2;i++)Crystal(b.crystals[i],b.crystalHP[i]);
            return;
        }
        Echo target=b.RitualTarget;
        if(target==null||target.ended)return;
        Point end=target.body.Pos,delta=end-b.core;
        float length=delta.Length;
        Place(b.core,0,delta.Angle);
        int n=Mathf.Clamp(Mathf.CeilToInt(length/12),4,90);
        Vector3 last=V(0,69*Battle.WardenScale,0);
        for(int i=1;i<=n;i++){
            float u=i/(float)n;
            Vector3 q=V(0,Mathf.Lerp(69*Battle.WardenScale,34*Battle.PilgrimScale+target.body.lift,u)-15*Mathf.Sin(Mathf.PI*u),length*u);
            Rod(last,q,2.8f,2.8f,0x2d132a,5);
            Rod(last+Vector3.up*2,q+Vector3.up*2,1.2f,1.2f,Scarlet,5);
            if((i+(int)(anim/3))%5==0)Orb(q,4,4,Pink,5);
            last=q;
        }
        Ring(end,30,4,3,Scarlet,32);
        if(b.pattern==Art.Chains||b.pattern==Art.Consume)Crystal(b.ChainNode,b.castHP);
        if((b.pattern==Art.Pollute||b.pattern==Art.Consume)&&b.age>=b.beat-60)
            Seal(b.anchor,Battle.MemoryRadius,b.beat-b.age,60,MemoryField,false);
    }
}
}

