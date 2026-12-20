using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    struct Chime {
        public Vector3 pivot,velocity,tilt,rate;
        public int tick;
        public bool valid;
        public void Swing(Vector3 at,int now,float length){
            int count=now-tick;
            if(!valid||count<0||count>6||(at-pivot).sqrMagnitude>4){
                this=new Chime{valid=true,pivot=at,tick=now};return;
            }
            if(count==0)return;
            Vector3 v=(at-pivot)/count;
            rate-=Vector3.ProjectOnPlane(v-velocity,Vector3.up)/length*.8f;
            for(int i=0;i<count;i++){
                rate=(rate-tilt*(.012f/length))*.943f;
                tilt=Vector3.ClampMagnitude(tilt+rate,.92f);
            }
            tick=now;velocity=v;pivot=at;
        }
    }
    readonly Chime[] bells=new Chime[6];
    readonly Vector3[] anchors=new Vector3[20];
    readonly bool[] grips=new bool[20];
    int bellIndex,wardenTick;
    Battle wardenOwner;
    void PrepareWarden(){
        int now=sceneGame!=null&&!isReplay?sceneGame.frame:Mathf.RoundToInt(anim);
        if(wardenOwner!=sceneGame||now<wardenTick||now-wardenTick>6||visualPose.vanished){
            System.Array.Clear(bells,0,bells.Length);
            System.Array.Clear(grips,0,grips.Length);
        }
        wardenOwner=sceneGame;wardenTick=now;bellIndex=0;
    }
    Vector3 Pendulum(Vector3 top,float length){
        int id=bellIndex++;
        bells[id].Swing(model.MultiplyPoint3x4(top),wardenTick,length*Unit*Battle.WardenScale);
        return model.inverse.MultiplyVector(Vector3.down+bells[id].tilt).normalized;
    }
    void PlantRoot(int i,float phase,float curl,float rush,ref Vector3 tip,ref Vector3 ankle,ref Vector3 knee){
        bool contact=phase<.52f&&curl<.07f&&rush<.05f;
        if(contact){
            if(!grips[i]){
                Vector3 q=model.MultiplyPoint3x4(tip);
                anchors[i]=V(q.x,.012f,q.z);
            }
            Vector3 pull=model.inverse.MultiplyPoint3x4(anchors[i])-tip;
            pull=Vector3.ClampMagnitude(pull,19)*Mathf.Clamp01((.52f-phase)*13);
            tip+=pull;ankle+=pull*.76f;knee+=pull*.31f;
        }
        grips[i]=contact;
    }
    // A delayed, thinning silhouette stays at the entrance gate.
    void GateEcho(Battle b){
        if(!b.PortalVisible||b.age<22)return;
        float t=(b.age-22)/24f;
        Place(b.origin,0,b.facing);
        model*=Matrix4x4.Scale(Vector3.one*Battle.WardenScale);
        for(int j=0;j<28;j++){
            float k=Mathf.Clamp01(1-t*(1.05f+.25f*(j%4)));
            if(k<=.02f)continue;
            float a=j*Tau/28;
            Vector3 top=Polar(14,88+t*23,a),hem=Polar(40+t*17,13+74*t+7*Mathf.Sin(4*a),a+.52f*t);
            Vector3 width=Polar(k*3,0,a+Mathf.PI*.5f);
            Quad(top-width,top+width,hem+width*.35f,hem-width*.35f,0x503637,.74f);
            Rod(top,hem,.44f*k,.04f,j%3==0?Brass:0x78503a,4);
        }
        if(t<.68f)Dial(V(0,102+t*30,0),30*(1-t),-t*Tau,0xb4885d);
    }
    void Shatter(Point center,float t,int start){
        // The roots break first. A hot edge passes through the actual boss
        // mesh, releasing the clock and its hands at the last chime.
        int next=start;
        for(int i=start;i<triangles.Count;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            float limit=.405f+vertices[a].y*.061f+(i%89)*.00112f;
            if(t>=limit)continue;
            if(t+.025f>limit){
                // Keep the cloth texture; add bronze only at the cut edge.
                float heat=1-Mathf.Clamp01((limit-t)*40);
                Color32 edge=Shade((i/3)%9==0?0xffda82:0xd47435,.89f);
                colors[a]=Color32.Lerp(colors[a],edge,heat);
                colors[b]=Color32.Lerp(colors[b],edge,heat*.7f);
            }
            triangles[next++]=a;triangles[next++]=b;triangles[next++]=c;
        }
        triangles.RemoveRange(next,triangles.Count-next);
        float draw=FadeStep(t,.048f,.36f);
        float detonate=FadeStep(t,.47f,.62f);
        float burn=1-FadeStep(t,.53f,.82f);
        float remaining=1-FadeStep(t,.81f,.99f);
        float wave=Mathf.Clamp01((t-.48f)*3.25f);
        if(t>.48f&&wave<1){
            for(int j=0;j<3;j++)Ring(center,18+(1-(1-wave)*(1-wave))*(164-j*13),3+j,2*(1-wave),j==1?Trim:Brass,88);
        }
        Place(center,83,(sceneGame.pos-center).Angle);
        Vector3 Axis(float a){return V(Mathf.Sin(a),Mathf.Cos(a),0);}
        // Broken concentric chapter rings, rotating in opposite directions.
        for(int j=0;j<2;j++){
            float r=(57+14*j)*draw+detonate*31;
            float size=burn*draw;
            if(size<.008f)continue;
            for(int i=0;i<72;i++){
                float a=Tau*i/72+(j==0?1:-1)*Tau*t*t*1.87f;
                float spread=detonate*(i%7)*5;
                Vector3 d=Axis(a),p=d*(r+spread)+V(0,0,-11+spread*2);
                if(i%6!=5)Rod(p,p+(Axis(a+Tau/72)-d)*r,.67f*size,.67f*size,j==0?Trim:Brass,4);
                Rod(p,p-d*size*(i%6==0?11:4),size*(i%6==0?1.5f:.65f),.17f,Trim,4);
            }
        }
        for(int i=0;i<160;i++){
            float q=Mathf.Clamp01((t-.44f-(i%10)*.008f)*2.4f);
            if(q<=0||q>=1)continue;
            float a=i*2.39996f+q*.22f;
            float scale=Mathf.Sin(Mathf.PI*Mathf.Sqrt(q));
            Vector3 dir=Axis(a);
            Vector3 at=dir*(13+(47+i%8*10)*q*(2-q))+V(0,-49*q*q,q*(i%9-3)*11);
            Vector3 rib=Axis(a+1.57f)*scale*(i%9==0?2.15f:.74f);
            Vector3 chip=Axis(a+q*5*(i%3))*scale*(i%9==0?22:7);
            Quad(at-rib,at+chip,at+rib,at-chip*.43f,i%7==0?White:i%2==0?Trim:Brass);
        }
        // Sparks rise behind the last fragments at different speeds.
        if(t>.31f)for(int i=0;i<98;i++){
            float v=Mathf.Clamp01((t-.31f-(i%23)*.012f)*1.55f);
            float s=Mathf.Sin(Mathf.PI*v)*remaining;
            if(s<=.03f)continue;
            Vector3 q=Polar((16+v*87)*(.72f+.28f*Mathf.Cos(9*i)),-71+v*(83+i%8*17),i*2.4f+v);
            Rod(q,q+V(1,4+i%4,0)*s,.78f*s,.04f,i%4==0?Trim:0xe88845,4);
        }
        // Seven released memories leave the face of the clock in long arcs.
        for(int i=0;i<7;i++){
            float u=Mathf.Clamp01((t-.51f-i*.012f)*2.52f);
            if(u<=0||remaining==0)continue;
            Vector3 Path(float v){
                float a=Tau*i/7+2.25f*v;
                return Axis(a)*(9+56*Mathf.Sin(v*2.25f))+V((i-3)*v*11,103*v*v,14+18*v);
            }
            float light=remaining*FadeStep(u,0,.1f);
            for(int n=0;n<16;n++){
                float h=Mathf.Max(0,u-n*.012f);
                if(h>0)Rod(Path(h),Path(Mathf.Max(0,h-.012f)),light*(16-n)*.085f,light*(15-n)*.085f,Trim,5);
            }
            Orb(Path(u),2.35f*light,3.4f*light,0xfff4ca,7);
        }
        float flare=Mathf.Exp(-Mathf.Abs(t-.505f)*22);
        if(flare>.01f){
            float r=76*flare;
            float k=Motif(27,.63f);
            Quad(V(-r,-r,47),V(r,-r,47),V(r,r,47),V(-r,r,47),White,1,V(-1,-1,k),V(1,-1,k),V(1,1,k),V(-1,1,k));
        }
    }
}
}
