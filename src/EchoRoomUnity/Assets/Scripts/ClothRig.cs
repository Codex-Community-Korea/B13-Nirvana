using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    int slot=6;
    readonly Garment[] costumes=new Garment[7];
    // Keep each recorded body independent. Simulation history is visual only.
    sealed class Garment {
        public readonly int cols,rows;
        public readonly Vector3[] rest,x,prev,uv;
        public readonly Vector3[] leg=new Vector3[6],feet=new Vector3[2];
        public readonly bool[] planted=new bool[2];
        public int tick=-100;
        public Battle owner;
        public float heading,lift;
        public Garment(bool echo){
            cols=echo?13:29;rows=echo?5:9;
            rest=new Vector3[cols*rows];x=new Vector3[rest.Length];
            prev=new Vector3[rest.Length];uv=new Vector3[rest.Length];
            for(int i=0;i<rest.Length;i++){
                float u=i%cols/(cols-1f),t=(i/cols)/(rows-1f),a=Mathf.PI*(.39f+1.22f*u);
                float width=8.1f+2.5f*Mathf.Clamp01(t*4)+2.5f*t;
                rest[i]=V(Mathf.Sin(a)*width,37-27*t+3.4f*Mathf.Abs(Mathf.Sin(a))*t*t*t,
                    Mathf.Cos(a)*(7.5f+4.6f*t)+Mathf.Sin(a*9)*.65f*t);
                x[i]=prev[i]=rest[i];
            }
        }
        void Link(int i,int j){
            Vector3 d=x[j]-x[i];
            float len=d.magnitude;
            if(len<.001f)return;
            Vector3 f=d*((len-(rest[i]-rest[j]).magnitude)/len);
            if(j<cols)x[i]+=f*.89f;
            else {x[i]+=f*.39f;x[j]-=f*.39f;}
        }
        static Vector3 Outside(Vector3 p,Vector3 a,Vector3 b,float radius){
            Vector3 d=b-a;
            Vector3 axis=a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.01f,d.sqrMagnitude));
            Vector3 delta=p-axis;
            if(delta.sqrMagnitude>=radius*radius)return p;
            if(delta.z>0)delta.z*=-1;
            return axis+(delta.sqrMagnitude<.0001f?Vector3.back:delta.normalized)*radius;
        }
        public void Step(Vector3 force,float turn,float tuck,float gust,float shock,bool echo){
            for(int i=cols;i<x.Length;i++){
                float t=(i/cols)/(rows-1f),u=i%cols/(cols-1f)-.5f;
                Vector3 q=rest[i],old=x[i];
                Vector3 target=q+force*(t*t);
                target.x+=t*(gust*(1+u)+turn*t);
                target.y+=Mathf.Abs(gust)*t*t*.48f;
                target.z-=shock*(1-t)*.8f;
                target=Vector3.Lerp(target,V(q.x*.82f,q.y+7*t,q.z+9*t*Mathf.Abs(2*u)),tuck);
                x[i]=old+(old-prev[i])*.884f+(target-old)*.105f-Vector3.up*.054f;
                prev[i]=old;
            }
            for(int pass=0;pass<(echo?2:4);pass++){
                for(int i=cols;i<x.Length;i++){
                    Link(i,i-cols);
                    if(i%cols!=0)Link(i,i-1);
                    if(i>=cols*2)Link(i,i-cols*2);
                    Vector3 p=x[i];
                    if(Mathf.Abs(rest[i].x)<9)p.z=Mathf.Min(p.z,-5.7f);
                    for(int j=0;j<6;j+=3){
                        p=Outside(p,leg[j],leg[j+1],4.1f);
                        p=Outside(p,leg[j+1],leg[j+2],3.05f);
                    }
                    x[i]=p;
                }
            }
        }
    }
    Garment Suit(bool ghost,int frame){
        Garment g=costumes[slot];
        if(g==null||g.owner!=sceneGame||frame<g.tick||frame-g.tick>8){
            costumes[slot]=g=new Garment(ghost){owner=sceneGame};
            for(int i=0;i<g.rest.Length;i++)g.uv[i]=RearUV(g.rest[i]);
        }
        return g;
    }
    void BackCloak(Garment g,int frame,Frame body,Matrix4x4 legBase,float aim,Vector3 lag,Vector3 velocity,
                   float tuck,float recoil,float jolt,int tint,bool ghost){
        int steps=g.tick<0?1:frame-g.tick;
        if(steps>0){
            Matrix4x4 local=model.inverse*legBase;
            for(int j=0;j<6;j++)g.leg[j]=local.MultiplyPoint3x4(g.leg[j]);
            float turn=g.tick<0?0:Mathf.Clamp(Mathf.DeltaAngle(g.heading,aim*Mathf.Rad2Deg)/steps*.48f,-11,11);
            float rise=g.tick<0?0:(body.lift-g.lift)/steps;
            Vector3 force=V(-lag.x*6,velocity.magnitude*3+Mathf.Clamp(-rise*1.7f,-3,11),
                -velocity.magnitude*6-lag.z*3+Mathf.Max(0,lag.z-velocity.z)*12+Mathf.Min(0,rise)*1.8f);
            force+=Polar(9*jolt,4*jolt,body.impact.angle-aim);
            if(!isReplay&&sceneGame!=null&&sceneGame.pattern==Art.Bell&&sceneGame.age>=sceneGame.beat){
                Point d=body.Pos-sceneGame.landing;
                float surge=Mathf.Clamp01(1-Mathf.Abs(d.Length-sceneGame.WaveRadius)/48f);
                if(surge>0&&!Battle.Obstructed(sceneGame.landing,body.Pos))force+=Polar(22,16,d.Angle-aim)*surge;
            }
            for(int k=steps-1;k>=0;k--){
                float wind=(Mathf.PerlinNoise((frame-k)*.025f,body.x*.01f+3)-.5f)*5+
                    (Mathf.PerlinNoise((frame-k)*.09f,body.y*.02f)-.5f)*1.6f;
                g.Step(Vector3.ClampMagnitude(force,27),turn,tuck,wind,5*recoil,ghost);
            }
            g.tick=frame;g.heading=aim*Mathf.Rad2Deg;g.lift=body.lift;
        }
        for(int i=0;i<g.x.Length-g.cols;i++){
            if((i+1)%g.cols==0)continue;
            int j=i+g.cols;
            Quad(g.x[i],g.x[i+1],g.x[j+1],g.x[j],tint,.98f,g.uv[i],g.uv[i+1],g.uv[j+1],g.uv[j]);
        }
    }
}
}
