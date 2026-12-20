using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    const float BarrelSpan=11.5f;
    static float FadeStep(float t,float a,float b){
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    }
    // All reload phases are sampled from the recorded combat tick, including
    // pauses for rolls or purification. Model-space X is the shooter's right.
    struct WheelPose {
        public Vector3 side,up,hub,loader,guide;
        public float open,press;
        public int count;
    }
    WheelPose CycleGun(Frame frame,float t,float weight,ref Vector3 grip,ref Vector3 bore){
        float open=(FadeStep(t,.14f,.25f)-FadeStep(t,.78f,.88f))*weight;
        float lift=FadeStep(t,.13f,.29f)-FadeStep(t,.36f,.48f);
        float down=FadeStep(t,.35f,.49f)-FadeStep(t,.73f,.88f);
        float snap=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.77f,.91f,t));
        Vector3 target=V(11.6f+2*lift+2.5f*snap,33.6f+3.4f*lift-2.4f*down,10.6f-2*lift);
        grip=Vector3.Lerp(grip,target,weight);
        bore=Vector3.Slerp(bore,V(.23f-.47f*down,.28f+1.6f*lift-1.12f*down,1-.42f*lift).normalized,weight).normalized;
        var wheel=new WheelPose{open=open,count=Mathf.Clamp(frame.chambers,6,24)};
        Vector3 side=Quaternion.AngleAxis(weight*(18-47*lift+15*down-30*snap),bore)*Vector3.Cross(Vector3.up,bore).normalized;
        wheel.side=side;wheel.up=Vector3.Cross(bore,side);
        wheel.hub=grip+wheel.up*(1.3f-.9f*open)+bore*3.4f-side*4.85f*open;
        Vector3 socket=wheel.hub-bore*2.24f;
        // The support hand releases the latch, ejects the cases and brings
        // the loader up from the belt. Keep the wrist on the rear of the drum.
        Vector3 belt=V(-8,21,5);
        float insert=FadeStep(t,.45f,.61f),push=FadeStep(t,.61f,.68f),pull=FadeStep(t,.69f,.78f);
        Vector3 guide=Vector3.Lerp(belt,socket-bore*(3.6f-3.4f*push+3*pull),insert);
        wheel.loader=guide;
        wheel.press=push;
        Vector3 hand=Vector3.Lerp(wheel.hub-side*2.3f+bore*1.5f,guide-bore*1.6f,FadeStep(t,.29f,.44f));
        wheel.guide=Vector3.Lerp(hand,grip-side*2.8f,FadeStep(t,.75f,.89f));
        return wheel;
    }
    void Revolver(Frame frame,WheelPose w,Vector3 grip,Vector3 bore,float load,float kick,int gold,bool ghost){
        Vector3 up=w.up,side=w.side,tip=grip+bore*BarrelSpan;
        const int steel=0x443b46,wood=0x713d28;
        // Walnut grip, brass shoe, trigger guard and moving hammer.
        Vector3 butt=grip-up*4.25f-bore*.95f;
        Rod(butt,grip+up*1.6f,1.64f,1.24f,wood,9);
        Rod(butt, butt+up*.57f,1.73f,1.64f,gold,9);
        Rod(grip+up*.9f,grip+up*2+bore*1.9f,1.42f,1.29f,steel);
        Vector3 hammer=grip+up*2.27f-bore*.37f;
        Rod(hammer,hammer+up*(1.2f-.6f*kick)-bore*(.63f+kick),.59f,.39f,gold,5);
        Rod(grip+bore*1.25f-up*1.25f,grip+bore*3.6f-up, .28f,.25f,gold,5);
        Rod(grip+bore*3.6f-up,grip+bore*4.2f,.26f,.33f,Brass,5);
        Vector3 bridge=grip+up*3.36f;
        Rod(bridge,bridge+bore*5.85f,.55f,.45f,steel,6);
        Rod(bridge+bore*5.85f,grip+bore*6,.52f,.99f,Brass,7);
        // Raised sights and a long double rail. The last ring is the ballistic muzzle.
        Rod(grip+bore*5.45f,tip,1.26f,1.06f,steel,10);
        Rod(grip+bore*6-up,tip-bore*1.3f-up,.65f,.57f,Brass);
        Rod(grip+bore*6+up,tip-bore*.4f+up,.25f,.21f,gold,5);
        Rod(tip-bore*1.35f,tip,1.39f,1.35f,gold,12);
        Rod(tip,tip+bore*.01f,1.1f,.01f,Black,12);
        Rod(tip-bore*.7f+up,tip-bore*.85f+up*1.95f,.28f,.15f,gold,5);
        Vector3 back=w.hub-bore*2.15f,front=w.hub+bore*2.15f;
        Rod(grip+bore*5.9f,front,.41f,.45f,gold,6);
        Rod(back,front,2.04f,2.04f,steel,ghost?10:18);
        Rod(back,back-bore*.08f,2.03f,.01f,Brass,12);
        Rod(front,front+bore*.08f,2.03f,.01f,Brass,12);
        Rod(back,back+bore*.36f,2.13f,2.13f,gold,12);
        Rod(front-bore*.34f,front,2.1f,2.1f,gold,12);
        float rim=Mathf.Min(.49f,3.48f/w.count);
        bool loading=load>.42f&&load<.76f&&w.open>.4f;
        if(loading)Rod(w.loader-bore,w.loader,1.58f,1.84f,steel,10);
        for(int i=0;i<w.count;i++){
            float a=(i-frame.spent+kick)*Tau/w.count;
            Vector3 radial=up*Mathf.Cos(a)+side*Mathf.Sin(a);
            Rod(back+radial*1.9f+bore*.57f,front+radial*1.9f-bore*.57f,rim,rim,Brass,5);
            if(ghost&&w.open<.1f)continue;
            Vector3 socket=back+radial*1.29f;
            bool empty=i<frame.spent&&load>=.34f&&load<.67f;
            Rod(socket-bore*.17f,socket-bore*.18f,rim,.01f,empty?Black:gold,7);
            if(loading&&w.press<1&&i<frame.spent){
                Vector3 slug=w.loader+radial*1.29f;
                Rod(slug,slug+bore*2.67f,rim*.76f,rim*.68f,gold,6);
            }
            if(empty&&load<.62f&&w.open>.1f&&!ghost){
                float age=(load-.34f)*42;
                Vector3 shell=socket-bore*(age*.94f)+side*(age*(.62f+i*.075f))-up*(age*.16f)
                    +V(age*.48f,-age*age*.17f,0);
                Vector3 axis=Quaternion.AngleAxis(age*(7+i),side)*bore;
                Rod(shell-axis,shell+axis,.34f,.37f,gold,6);
                Rod(shell-axis,shell-axis*.79f,.43f,.43f,Brass,6);
            }
        }
    }
}
}
