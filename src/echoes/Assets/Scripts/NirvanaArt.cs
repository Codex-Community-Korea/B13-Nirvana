using UnityEngine;
using System.Collections.Generic;

namespace EchoRoom {
// Local model coordinates are measured in recording units. Positive Z is forward.
// Texture 1 = player, 2 = boss, 3 = ground, 4 = horizon, 5 = distant stone, 6 = sky, 7 = player rear.
public sealed partial class ArenaMesh {
    readonly List<Vector3> uvs=new List<Vector3>(75000);
    Matrix4x4 model;
    int layer,figureLayer;
    float anim,blend;
    bool isReplay, freeView, sightOccluder;
    Battle sceneGame;
    const int Black=0x211d25,Leather=0x49332e,Brass=0xc18a4c,Trim=0xffcf7e,Bone=0xfde5c4;
    const float Tau=Mathf.PI*2;
    static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
    static Vector3 Polar(float r,float h,float a){return V(r*Mathf.Sin(a),h,r*Mathf.Cos(a));}
    void Place(Point p,float h,float aim){
        model=Matrix4x4.TRS(World(p,h),Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0),Vector3.one*Unit);
    }
    void Vertex(Vector3 p,Color32 tint,Vector3 uv){
        if(sightOccluder)tint.a=0;
        if(uv.z==0&&figureLayer!=0)uv.z=figureLayer;
        vertices.Add(model.MultiplyPoint3x4(p));colors.Add(tint);uvs.Add(uv);
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,float light=1,
              Vector3 ta=default(Vector3),Vector3 tb=default(Vector3),Vector3 tc=default(Vector3),Vector3 td=default(Vector3)){
        int n=vertices.Count;
        if(layer!=0)ta.z=tb.z=tc.z=td.z=layer;
        Color32 tint=Shade(color,Mathf.Clamp01(light));
        Vertex(a,tint,ta);Vertex(b,tint,tb);Vertex(c,tint,tc);Vertex(d,tint,td);
        triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
        triangles.Add(n+2);triangles.Add(n+3);triangles.Add(n);
    }
    // Share ring vertices so light varies continuously around a joint.
    void JoinRing(int offset,int count){
        for(int i=0;i<count;i++){
            int a=offset+i,b=offset+(i+1)%count;
            triangles.Add(a);triangles.Add(b);triangles.Add(b+count);
            triangles.Add(b+count);triangles.Add(a+count);triangles.Add(a);
        }
    }
    void Section(Vector3 center,Vector3 u,Vector3 v,float radius,int color,int count,float light=1){
        for(int i=0;i<count;i++){
            float angle=Tau*i/count;
            Vector3 q=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
            float key=.44f*q.x+.62f*q.y+.65f*q.z;
            float l=(.74f+.27f*key+.12f*Mathf.Pow(Mathf.Max(0,key),6))*light;
            Vertex(center+q*radius,Shade(color,Mathf.Clamp01(l)),V(0,0,layer));
        }
    }
    void Rod(Vector3 a,Vector3 b,float r,float end,int color,int sides=8){
        Vector3 axis=(b-a).normalized;
        Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Vector3.forward:Vector3.up).normalized;
        Vector3 v=Vector3.Cross(axis,u);
        int first=vertices.Count;
        Section(a,u,v,r,color,sides);
        Section(b,u,v,end,color,sides);
        JoinRing(first,sides);
    }
    void Joint(Vector3 center,float radius,int color){
        const int count=10;
        for(int i=0;i<=5;i++){
            float a=Mathf.PI*i/5;
            int offset=vertices.Count;
            Section(center+Vector3.up*(radius*Mathf.Cos(a)),Vector3.right,Vector3.forward,
                    Mathf.Sin(a)*radius,color,count,1+.18f*Mathf.Cos(a));
            if(i>0)JoinRing(offset-count,count);
        }
    }
    // A continuous taper follows a cubic curve through the flexing root.
    void Root(Vector3 start,Vector3 knee,Vector3 ankle,Vector3 tip){
        const int count=9;
        Vector3 side=Vector3.Cross(knee-start,Vector3.up).normalized;
        for(int i=0;i<=9;i++){
            float t=i/9f,s=1-t;
            Vector3 point=start*(s*s*s)+knee*(3*s*s*t)+ankle*(3*s*t*t)+tip*(t*t*t);
            Vector3 tangent=((knee-start)*(s*s)+(ankle-knee)*(2*s*t)+(tip-ankle)*(t*t)).normalized;
            Vector3 cross=Vector3.Cross(tangent,side).normalized;
            side=Vector3.Cross(cross,tangent);
            int offset=vertices.Count;
            Section(point,side,cross,.12f+6.3f*s,0x795345,count,.83f+.17f*Mathf.Sin(t*3.14f));
            if(i>0)JoinRing(offset-count,count);
        }
    }
    void Cuff(Vector3 a,Vector3 b,float t,float radius,int metal){
        Vector3 p=Vector3.Lerp(a,b,t),d=(b-a).normalized;
        Rod(p-d*radius*.24f,p+d*radius*.24f,radius,radius,Leather,12);
        Rod(p-d*radius*.08f,p+d*radius*.08f,radius*1.025f,radius*1.025f,metal,12);
    }
    void Orb(Vector3 p,float w,float h,int color,int n=8){
        Rod(p-Vector3.up*h,p-Vector3.up*h*.45f,0,w*.9f,color,n);
        Rod(p-Vector3.up*h*.45f,p+Vector3.up*h*.45f,w*.9f,w,color,n);
        Rod(p+Vector3.up*h*.45f,p+Vector3.up*h,w,0,color,n);
    }
    void Bell(Vector3 top,float size,float length){
        float swing=layer==8?.045f:.09f;
        Vector3 hang=V(Mathf.Sin(anim*.083f+top.x)*swing,-1,Mathf.Sin(anim*.079f+top.z)*swing);
        if(layer!=8&&bellIndex<bells.Length)hang=Pendulum(top,length);
        Vector3 bottom=top+hang.normalized*length;
        Rod(top,bottom,.12f*size,.09f*size,Brass,4);
        Rod(bottom,bottom-Vector3.up*size*1.6f,.27f*size,size,Brass,9);
        Rod(bottom-Vector3.up*size*1.5f,bottom-Vector3.up*size*1.8f,size,1.1f*size,Trim,9);
        Orb(bottom-Vector3.up*size*1.92f,size*.3f,size*.35f,Trim,5);
    }
    Vector3 ClothUV(Vector3 p,int skin,bool back){
        if(back){
            if(skin==1)return RearUV(p);
            return V(.48f+p.x*.0013f,.39f+p.y*.002f,skin);
        }
        return skin==1?V(.495f-p.x/56f,.052f+p.y/56f,skin):V(.564f-p.x/132f,.026f+p.y/126f,skin);
    }
    Vector3 RearUV(Vector3 p){
        // Rear photograph: keep the central seam centered on x=0.
        // The hood tip corresponds to the top of the original silhouette.
        return V(.5f+p.x*.0136f,.043f+p.y*.0172f,7);
    }
    void Band(int skin,float y,float w,float depth,float y2,float w2,float depth2,int tint,
              float folds=0,float rag=0,float lean=0,float lean2=0,int n=20){
        int segments=n*2;
        for(int i=0;i<=segments;i++){
            float r=Tau*i/segments,s=Mathf.Sin(r),c=Mathf.Cos(r);
            float ripple=1+folds*Mathf.Sin(7*r+anim*.053f);
            float hem=.5f-.5f*Mathf.Cos(n*.5f*r);
            Vector3 low=V(w*s*ripple,y-rag*hem*(.74f+.25f*Mathf.Cos(r*3)),depth*c*ripple+lean);
            Vector3 top=V(w2*s,y2,depth2*c+lean2);
            float light=.86f+.12f*s+.05f*Mathf.Cos(7*r);
            bool back=skin==1?c<0:c<-.12f;
            // Duplicate the seam so a triangle never blends two texture layers.
            if(i>0){
                float last=r-Tau/segments;
                bool prev=skin==1?Mathf.Cos(last)<0:Mathf.Cos(last)<-.12f;
                Color32 shade=Shade(tint,Mathf.Min(light,1));
                int k=vertices.Count;
                Vertex(low,shade,ClothUV(low,skin,prev));Vertex(top,shade,ClothUV(top,skin,prev));
                triangles.Add(k-2);triangles.Add(k);triangles.Add(k+1);
                triangles.Add(k+1);triangles.Add(k-1);triangles.Add(k-2);
                if(back==prev)continue;
            }
            Color32 lit=Shade(tint,Mathf.Min(light,1));
            Vertex(low,lit,ClothUV(low,skin,back));Vertex(top,lit,ClothUV(top,skin,back));
        }
    }
    void Shadow(Point p,float size){
        Place(p,1.2f,-Mathf.PI*.5f);
        for(int i=0;i<18;i++){
            Vector3 a=Polar(size,0,i*Tau/18),b=Polar(size,0,(i+1)*Tau/18);
            a.z*=.71f;b.z*=.71f;
            Quad(Vector3.zero,a,b,Vector3.zero,0x171326);
        }
    }
    void Pilgrim(Point p,float aim,int col,bool ghost,bool dodge,Frame pose){
        if(!ghost)Shadow(p,13*Battle.PilgrimScale);
        Gait motion=pose.gait;
        int tick=sceneGame!=null&&!isReplay?sceneGame.frame:Mathf.RoundToInt(anim);
        Garment fabric=Suit(ghost,tick);
        bool live=sceneGame!=null&&!isReplay&&!ghost;
        float tired=live?Mathf.Clamp01((32-sceneGame.stamina)/20):0;
        float weak=live?Mathf.Clamp01((.35f-sceneGame.hp/(float)sceneGame.maxHP)*16):0;
        float breath=Mathf.Sin(anim*.058f)+tired*1.45f*Mathf.Sin(anim*.139f);
        float load=pose.reload;
        float head=aim;
        Discharge shot=LastShot(slot);
        int since=shot.tick==0?999:tick-shot.tick;
        bool fired=since==0;
        if(fired)aim=head=shot.heading;
        if(ghost&&!isReplay&&sceneGame!=null){
            // A jammed echo or one without a target never mimics a recorded muzzle kick.
            motion.kick=Mathf.Pow(.77f,since);
            motion.elbow=since<18?Mathf.Min(1,since*.43f)*Mathf.Pow(.79f,Mathf.Max(0,since-2)):0;
            motion.shoulder=since<20?Mathf.Min(1,Mathf.Max(0,since-1)*.24f)*Mathf.Pow(.8f,Mathf.Max(0,since-5)):0;
        }
        bool roll=pose.rollFrame>0;
        float cycle=motion.cycle;
        float gait=Mathf.Clamp01(motion.travel.Length/3.3f);
        float air=Mathf.Sqrt(Mathf.Clamp01(pose.lift/Battle.JumpPeak));
        float land=Mathf.Sin(motion.landing*Mathf.PI);
        float weight=gait*(1-air);
        float sway=Mathf.Sin(cycle*Tau)*weight;
        sway+=.62f*Mathf.Sin(anim*.026f+slot)*(1-gait)*(1-air);
        float bob=.22f*breath+weight*(.83f*Mathf.Cos(2*cycle*Tau)-1.13f)-4.6f*land;
        if(roll)bob=0;
        if(!fired&&sceneGame!=null&&(!ghost||!pose.tracking)&&!(since<7&&shot.green))aim=pose.gait.heading;
        Place(p,pose.lift,aim);
        model=model*Matrix4x4.Scale(Vector3.one*Battle.PilgrimScale);
        Vector3 direction=Quaternion.Inverse(Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0))
            *V(motion.travel.x,0,-motion.travel.y).normalized;
        Vector3 lag=Quaternion.Inverse(Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0))
            *V(motion.cloth.x,0,-motion.cloth.y)/3.65f;
        float lateral=direction.x*gait;
        float shoulderLag=Mathf.Clamp(lag.x-lateral,-1,1);
        // The bullet leaves on tick zero. Hands, elbows, then shoulders
        // peak at different times and settle under the weight of the barrel.
        float ageGun=since==999?999:Mathf.Max(0,since-1+blend);
        float wrist=(FadeStep(ageGun,0,2.6f)-FadeStep(ageGun,2.6f,11));
        float fold=(FadeStep(ageGun,1,4.5f)-FadeStep(ageGun,4.5f,14));
        float back=(FadeStep(ageGun,1.8f,6)-FadeStep(ageGun,6,17));
        float recoil=roll?0:Mathf.Max(wrist,Mathf.Min(1,motion.kick)*.35f);
        float brace=roll?0:Mathf.Max(motion.ready,Mathf.Clamp01((24-since)/10f)*Mathf.Clamp01((since+1)/4f));
        if(!roll&&since<28)brace=Mathf.Max(brace,1-FadeStep(ageGun,19,28));
        float transferShot=roll?0:back*(1-air);
        Vector3 brake=Vector3.ClampMagnitude(lag-direction*gait,1)*(1-air)*(roll?0:1);
        float loading=(FadeStep(load,0,.15f)-FadeStep(load,.88f,1))*(roll?0:1);
        if(fired||shot.green&&since<8)loading=0;
        brace=Mathf.Max(brace,loading);
        float fatigue=tired*6+weak*8;
        float gaze=Mathf.Clamp(Mathf.DeltaAngle(aim*Mathf.Rad2Deg,head*Mathf.Rad2Deg),-32,32);
        Impact hit=pose.impact;
        float clockHit=hit.age+blend;
        // Render the launch on the articulated body only. A skill must
        // not grant the jump immunity of a deliberate player jump.
        float uFlight=Mathf.Clamp01(clockHit/(hit.Fall?16:12));
        float throwHeight=hit.Toss*4*uFlight*(1-uFlight);
        if(throwHeight>0)model=Matrix4x4.Translate(Vector3.up*(throwHeight*Unit))*model;
        float floor=hit.Fall?(FadeStep(clockHit,1,14)-FadeStep(clockHit,19,32)):0;
        float rise=hit.Fall?Mathf.Sin(Mathf.PI*Mathf.InverseLerp(18,36,clockHit)):0;
        if(hit.Down){loading=0;brace*=1-floor;}
        float power=hit.grade/3f;
        float tHit=hit.grade==0?1:Mathf.Clamp01((hit.age+blend)/hit.Duration);
        float jolt=(.55f+.45f*Mathf.SmoothStep(0,1,tHit*6))*
            (1-Mathf.SmoothStep(0,1,(tHit-.16f)/.7f))*(.4f+.6f*power);
        float settle=power*Mathf.Sin(Mathf.PI*Mathf.Clamp01((tHit-.5f)*2));
        float tilt=(jolt-.23f*settle)*(1-floor);
        float sideHit=Mathf.Sin(hit.angle-aim),forwardHit=Mathf.Cos(hit.angle-aim);
        bob-=jolt*4.2f;
        float tuck=0;
        if(roll){
            float t=Mathf.Clamp01((pose.rollFrame-1+blend)/Battle.RollTime);
            tuck=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*5);
            float spin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.935f,t));
            Point d=Point.Dir(pose.rollAngle);
            Quaternion q=Quaternion.AngleAxis(360*spin,V(-d.y,0,-d.x));
            Vector3 pivot=World(p,Battle.PilgrimScale*(19+2.2f*Mathf.Sin(t*Mathf.PI)));
            model=Matrix4x4.TRS(pivot,q,Vector3.one)*Matrix4x4.Translate(-pivot)*model*
                Matrix4x4.Scale(V(1,1-.33f*tuck,1));
        }
        int tint=0xffffff;
        int metal=Trim;
        if(!ghost&&hit.grade!=0&&tHit<.44f){
            int fade=(int)(255*Mathf.SmoothStep(.14f,1,tHit/.44f));
            tint=0xff0000|(fade<<8)|fade;metal=0xff7241;
        }
        int firstBody=vertices.Count;
        Matrix4x4 legBase=model,fromWorld=model.inverse;
        // Keep a rear three-quarter silhouette. Firing narrows the stance
        // so both wrists can reach the unchanged gameplay muzzle.
        float lineUp=Mathf.SmoothStep(0,1,brace);
        float plantTurn=motion.strideYaw*(1-tuck)*(1-floor);
        float yawStep=plantTurn*Mathf.Lerp(1,.89f,lineUp);
        float sideRun=Mathf.SmoothStep(0,1,Mathf.Abs(plantTurn)/Gait.MaxRunYaw);
        float swingRun=sideRun*weight*(1-lineUp);
        float armBeat=Mathf.Cos(cycle*Tau+.14f);
        float weightShift=1.05f*Mathf.Lerp(sway,-Mathf.Sin(cycle*Tau+.25f),swingRun);
        Quaternion hips=Quaternion.Euler(0,yawStep,0);
        Vector3 away=V(sideHit,0,forwardHit);
        Vector3 stride=Quaternion.Inverse(hips)*direction;
        Vector3 pelvis=hips*V(weightShift,0,0)+V(.23f*motion.bank,24+bob-.84f*motion.shoulder-.6f*weak-.93f*swingRun,-.7f*land)+brake*1.1f;
        pelvis+=V(-.9f*brace,-1.1f*brace-.84f*transferShot,-1.36f*transferShot)*(1-air);
        pelvis=Vector3.Lerp(pelvis,Vector3.up*9.7f-away*1.6f,floor)-Vector3.up*(3.5f*rise);
        for(int j=-1;j<=1;j+=2){
            // The stance foot travels back at ground speed. The returning foot
            // lifts over the floor and meets it before the next weight transfer.
            float phase=Mathf.Repeat(cycle+(j>0?.5f:0),1);
            // The heel leaves the ground first. Fold the knee behind the
            // runner, then extend the lower leg for a low forward landing.
            float contact=.38f-.064f*swingRun;
            float swing=Mathf.Clamp01((phase-contact)/(1-contact));
            float reach=phase<contact?(contact*.5f-phase)*84:84*contact*(Mathf.SmoothStep(0,1,swing)-.5f);
            float heelLift=Mathf.Sin(Mathf.PI*Mathf.Pow(swing,.69f));
            float raise=Mathf.Lerp(Mathf.Pow(Mathf.Sin(Mathf.PI*swing),2),heelLift*heelLift,swingRun);
            reach-=swingRun*(2.3f*raise+1.2f);
            Vector3 hip=pelvis+hips*V(3.5f*j,-.58f*j*sway,-j*sway*1.45f);
            // Keep a lane for each foot, even when reversing during a step.
            float width=Mathf.Lerp(4.6f,3.35f,swingRun);
            float sweep=Mathf.Clamp(stride.x*reach*weight*.46f,-width+1.85f,width-1.85f);
            Vector3 boot=V(width*j+sweep,3+raise*weight*(8-.75f*swingRun),stride.z*reach*weight);
            boot.z+=stride.x*j*weight*3.5f;
            boot+=V(0,j>0?9:3,j>0?7:-8)*air;
            boot.z+=j*(1.7f*(1-weight)+land*2);
            boot=hips*boot;
            boot.z-=j*brace*(1-gait)*(1-air)*3.4f;
            boot+=V(sideHit*(j>0?7:-2)+j*2,0,forwardHit*(j>0?8:-4))*jolt*(1-air);
            boot=Vector3.Lerp(boot,V(j*4,9,-5),tuck);
            int foot=j>0?1:0;
            boot+=brake*(j>0?6:-1);
            boot=Vector3.Lerp(boot,V(j*5,3+(j==1?1:0),j*2)-away*(j==1?18:13),floor);
            bool plant=phase<contact&&gait>.42f&&air==0&&!roll&&jolt<.1f;
            if(plant){
                if(!fabric.planted[foot])fabric.feet[foot]=model.MultiplyPoint3x4(boot);
                Vector3 lockAt=fromWorld.MultiplyPoint3x4(fabric.feet[foot]);
                boot+=Vector3.ClampMagnitude(lockAt-boot,5)*Mathf.Clamp01((contact-phase)*17);
            }
            fabric.planted[foot]=plant;
            Vector3 shin=boot-hip;
            Vector3 bend=Vector3.ProjectOnPlane(Vector3.Lerp(hips*V(j*.18f,0,1),V(.23f*j,1,.1f),floor),shin).normalized;
            Vector3 knee=(hip+boot)*.5f+bend*Mathf.Sqrt(Mathf.Max(1,12.25f*12.25f-shin.sqrMagnitude*.25f));
            fabric.leg[3*foot]=hip;fabric.leg[3*foot+1]=knee;fabric.leg[3*foot+2]=boot;
            Rod(hip,knee,3.7f,2.55f,Black,10);
            Joint(knee,2.73f,Leather);
            Rod(knee,boot,2.65f,1.9f,Leather,10);
            Cuff(knee,boot,.17f,2.83f,Brass);
            Cuff(knee,boot,.72f,2.28f,Brass);
            Joint(boot,2.05f,Leather);
            Vector3 toe=boot+V(j*.4f,-.65f-raise*weight+land*.62f,0)
                +4*Vector3.Lerp(hips*Vector3.Lerp(Vector3.forward,V(stride.x,0,Mathf.Abs(stride.z)),.66f*gait).normalized,Vector3.up,floor);
            float toeDown=raise*swingRun;
            toe+=hips*V(0,-2.3f*toeDown,-.8f*toeDown);
            Vector3 heel=boot-hips*V(0,-.85f*toeDown,2);
            Rod(heel,toe,2.2f,1.9f,Black,10);
            Joint(toe,1.9f,Leather);
            Rod(heel-1.65f*Vector3.up,toe-Vector3.up,1.39f,1.24f,Black,10);
        }
        // Pivot the spine independently from the legs and counter-rotate the shoulders.
        float chestYaw=plantTurn*Mathf.Lerp(1,.43f,lineUp);
        float swingYaw=Mathf.Lerp(sway*3,-2.8f*armBeat,swingRun);
        float twist=Mathf.Clamp(chestYaw+swingYaw+shoulderLag*1.35f,-Gait.MaxRunYaw,Gait.MaxRunYaw);
        Quaternion intoChest=Quaternion.Euler(0,-twist,0);
        Vector3 localTravel=intoChest*direction*gait;
        Vector3 localLag=intoChest*lag;
        float lean=loading*3+localTravel.z*Mathf.Lerp(10,10.8f,sideRun)+land*14+air*7+tuck*23+breath*.85f-motion.shoulder*9+brace*6+fatigue+brake.magnitude*5;
        lean+=Mathf.Clamp(localTravel.z-localLag.z,-1,1)*3.5f;
        float bank=motion.bank*Mathf.Cos(twist*Mathf.Deg2Rad);
        float balance=Mathf.Clamp(-bank-1.55f*sway,-6.6f,6.6f);
        float pitchBody=lean+forwardHit*tilt*24+rise*14-10.5f*transferShot;
        Quaternion torso=Quaternion.Euler(pitchBody*(1-floor),twist+sideHit*tilt*15-recoil*3+loading*12+brace*6-transferShot*6,
            (balance-sideHit*tilt*26)*(1-floor));
        Quaternion topple=Quaternion.AngleAxis(floor*83,Vector3.Cross(Vector3.up,away));
        model=model*Matrix4x4.TRS(pelvis,topple*torso,Vector3.one)*Matrix4x4.Translate(Vector3.down*24);
        // Solve in torso coordinates, using the combat muzzle as the end of the barrel.
        float support=brace*(1-Mathf.Clamp01(air*4));
        float armSwing=Mathf.Lerp(sway,armBeat,swingRun);
        Vector3 restHand=V(8+1.8f*swingRun,21+1.4f*sway+swingRun*(5.8f+2*armBeat),5+swingRun*2+armSwing*5.5f);
        // Both hands share a single world-space grip even when the pelvis
        // is turning. Rotate the long barrel about the wrist after ignition.
        Matrix4x4 localGun=model.inverse*legBase;
        Vector3 upBore=localGun.MultiplyVector(V(0,.5f*wrist-.038f*fold,1)).normalized;
        Vector3 bore=Vector3.Slerp(V(.08f,-.92f+.31f*swingRun,.38f+.4f*swingRun).normalized,upBore,brace);
        Vector3 raised=V(8.8f-.95f*fold,36+3.25f*wrist+.88f*fold,11.5f-4.5f*fold-1.1f*back);
        Vector3 grip=Vector3.Lerp(restHand,localGun.MultiplyPoint3x4(raised),brace);
        grip=Vector3.Lerp(grip,V(8,33,7),Mathf.Max(tuck,jolt));
        if(fired||isReplay&&pose.fire){
            if(!fired||ghost&&sceneGame!=null&&sceneGame.formation>=1&&tick<25)shot=Battle.Muzzle(pose,aim);
            Matrix4x4 inv=model.inverse;
            Vector3 tip=inv.MultiplyPoint3x4(World(shot.tip,shot.height));
            bore=inv.MultiplyVector(World(shot.tip+Point.Dir(shot.heading),0)-World(shot.tip,0)).normalized;
            grip=tip-bore*BarrelSpan;
        }
        if(!fired&&floor>0)grip=Vector3.Lerp(grip,V(10,30,7),floor);
        WheelPose wheel=CycleGun(pose,load,loading,ref grip,ref bore);
        for(int j=-1;j<=1;j+=2){
            float push=Mathf.Max(motion.shoulder,transferShot)*(j>0?1:support);
            Vector3 arm=V(7*j,35+breath*.38f-weak*1.8f+push*.85f,-2.9f*push);
            Vector3 other=V(-7-9*air,20+10*air+Mathf.Abs(sway)*2,2-8*sway-5*air);
            other=Vector3.Lerp(other,V(-9.2f,25-3.4f*armBeat,3.5f-10*armBeat),swingRun);
            other=Vector3.Lerp(other,V(-6,35,7),Mathf.Max(tuck,jolt));
            Vector3 handle=grip-wheel.up*1.42f-wheel.side*2.04f+bore*.36f;
            Vector3 hand=j>0?grip:Vector3.Lerp(other,handle,support);
            arm+=V(-j*1.9f,.7f,j<0?2.2f:.5f)*support;
            if(j<0){
                hand=Vector3.Lerp(hand,wheel.guide,loading);
                hand=Vector3.Lerp(hand,V(-12,23,-3),Mathf.Clamp01(floor+rise));
            }
            Vector3 delta=hand-arm;
            Vector3 axis=Vector3.ProjectOnPlane(V(j*.67f,-1,-.72f),delta).normalized;
            float bend=Mathf.Sqrt(Mathf.Max(1,9.65f*9.65f-delta.sqrMagnitude*.25f));
            Vector3 elbow=(arm+hand)*.5f+axis*bend;
            elbow+=V(j*1.75f,1.75f,-1.12f)*fold*brace;
            Joint(arm,3.5f,Black);Rod(arm,elbow,3.4f,2.5f,Black,10);
            Joint(elbow,2.52f,Leather);Rod(elbow,hand,2.5f,1.6f,Leather,10);
            Cuff(elbow,hand,.16f,2.66f,metal);Cuff(elbow,hand,.76f,2.02f,Brass);
            Joint(hand,1.9f,Black);
        }
        if(support>.84f&&loading<.12f){
            for(int n=0;n<3;n++){
                Vector3 finger=grip-wheel.up*(.9f+n*.68f)+bore*1.32f;
                Rod(finger-wheel.side*2.5f,finger+wheel.side*.9f,.44f,.37f,Leather,6);
            }
            Rod(grip-wheel.side*2.9f,grip+bore*1.5f-wheel.side*1.6f,.57f,.48f,Black,5);
        }
        Revolver(pose,wheel,grip,bore,load,recoil,metal,ghost);
        Band(1,18,8,5.6f,34,7,5,tint,.08f,4);
        Band(1,24,7,5.8f,26,7,5.7f,0xffd7af);
        // Keep the front fabric strips and use a single curved cape on the rear.
        for(int i=0;i<13;i++){
            float a=.8f+i*.39f;
            if(Mathf.Cos(a)<0)continue;
            float trail=2+gait*5+Mathf.Sin(anim*.09f+i)*1.4f;
            Vector3 l=Polar(8,35,a-.28f),r=Polar(8,35,a+.28f);
            Vector3 end=Polar(11,9+Mathf.Cos(4*a)*3,a)-V(0,0,trail);
            Vector3 mid=Polar(12,18+Mathf.Sin(i)*3,a+.29f)-V(0,0,trail);
            Quad(l,r,mid,end,tint,.9f,V(.36f,.64f,1),V(.45f,.66f,1),V(.45f,.34f,1),V(.37f,.29f,1));
            if(i%3==0)Rod(l,end,.38f,.08f,metal,4);
        }
        BackCloak(fabric,tick,pose,legBase,aim+twist*Mathf.Deg2Rad,localLag,localTravel,tuck,recoil,jolt,tint,ghost);
        Band(1,31,11.5f,7.3f,39,6,5.7f,tint,.08f,3);
        Band(1,36,8.6f,7.4f,40,6,5.8f,tint);
        Vector3 heart=model.MultiplyPoint3x4(V(0,34,0));
        if(ghost)Mantle(localLag,gait);
        // Leave a little view toward the crosshair, but let the cowl turn
        // with the runner. Cancel shoulder swing at the neck while aiming.
        float neck=gaze-sway*5+motion.shoulder*2+loading*10-brace*6+transferShot*5;
        neck+=Mathf.Lerp(-chestYaw*.061f-swingYaw*.7f,-twist,lineUp);
        neck=Mathf.Clamp(twist+neck,-Gait.MaxRunYaw,Gait.MaxRunYaw)-twist;
        model=model*Matrix4x4.Translate(Vector3.up*39)
            *Matrix4x4.Rotate(Quaternion.Euler((ghost?11*(1-recovery):0)+loading*11-lean*.52f+motion.shoulder*2+weak*6+Mathf.Sin(anim*.058f-.7f),Mathf.Clamp(neck,-34,34),-balance*.46f))
            *Matrix4x4.Translate(Vector3.down*39);
        Band(1,40,6,6,45,5,5,Bone);
        Band(1,39,6.5f,6.6f,45,6.2f,6.3f,tint,0,0,-.7f,.6f);
        Band(1,45,6.2f,6.3f,47,5.9f,5.85f,tint,0,0,.6f,.48f);
        Band(1,47,5.9f,5.85f,49,4.95f,4.8f,tint,0,0,.48f,0);
        Band(1,49,4.95f,4.8f,51,3.35f,3.25f,tint,0,0,0,-.6f);
        Band(1,51,3.35f,3.25f,52.5f,1.35f,1.4f,tint,0,0,-.6f,-1.4f);
        Band(1,52.5f,1.35f,1.4f,53,0,0,tint,0,0,-1.4f,-1.6f);
        for(int i=-1;i<=1;i+=2){
            for(int k=0;k<8;k++){
                float a=k/8f,b=(k+1)/8f;
                Vector3 Mask(float u,float v){
                    float x=u*(2.9f+1.4f*v);
                    return V(i*x,40.7f+5.7f*v+u*(1.7f-3.1f*v),
                        7.7f-1.75f*u*u-.55f*v+.35f*Mathf.Sin(v*Mathf.PI));
                }
                for(int row=0;row<4;row++){
                    float y=row*.25f;
                    Quad(Mask(a,y),Mask(b,y),Mask(b,y+.25f),Mask(a,y+.25f),Bone,1-.24f*a*a-.07f*(1-y));
                }
            }
            Rod(V(3.4f*i,44.8f,6.68f),V(.66f*i,43.8f,7.88f),.26f,.55f,Black,8);
            Orb(V(1.56f*i,44.08f,7.97f),.21f,.31f,Trim,6);
            Rod(V(5.7f*i,41,3),V(0,49,5),.43f,.22f,metal,5);
        }
        if(ghost){
            for(int side=-1;side<=1;side+=2){
                Vector3 peak=V(0,46.3f,7.52f),nose=V(0,41,8.1f);
                Vector3 temple=V(4.15f*side,45,6.1f);
                Rod(peak,temple,.13f,.07f,Brass,4);
                Rod(temple,nose,.09f,.067f,Black,4);
                Rod(peak,V(1.46f*side,44.42f,7.94f),.085f,.047f,Black,4);
                Rod(V(1.46f*side,44.42f,7.94f),nose,.057f,.025f,Black,4);
            }
        }
        Bell(V(5,36,5.5f),1.3f,4);
        if(ghost)FinishEcho(firstBody,heart,p,aim,pose);

        if(floor>0)for(int i=firstBody;i<vertices.Count;i++){
            Vector3 q=vertices[i];
            if(q.y<.013f)vertices[i]=V(q.x,.013f,q.z);
        }
    }
    void Dial(Vector3 hub,float radius,float time,int bronze){
        for(int i=0;i<36;i++){
            if(i==4||i==29||i==30)continue;
            float a=-1.8f+i*.1f,b=a+.096f;
            Vector3 u=V(Mathf.Sin(a),Mathf.Cos(a),0),v=V(Mathf.Sin(b),Mathf.Cos(b),0);
            float shift=(i<4||i>=30)?.12f:0;
            Vector3 x=hub+u*(radius*(1+shift)),y=hub+v*(radius*(1+shift));
            Vector3 j=hub+u*(radius*(.29f+shift)),k=hub+v*(radius*(.29f+shift));
            Quad(j,k,y,x,0x8f592e,.8f+.16f*Mathf.Sin(i),V(.46f,.88f,2),V(.48f,.84f,2),V(.55f,.925f,2),V(.47f,.936f,2));
            Quad(x,y,y-V(0,0,3),x-V(0,0,3),bronze,.64f);
            Rod(x,y,.8f,.8f,bronze,4);
            Rod(j,k,.65f,.65f,bronze,4);
            Rod(Vector3.Lerp(j,x,.54f),Vector3.Lerp(k,y,.54f),.48f,.48f,bronze,4);
            if(i%3==0)Rod(j,x,.62f,.62f,bronze,4);
        }
        Rod(hub+V(0,0,2),hub+V(Mathf.Sin(time),Mathf.Cos(time),.05f)*radius*1.12f,2.3f,.07f,Trim,6);
    }
    BossPose visualPose;
    Point replayTarget,rootStep;
    float rootPhase;
    void TimeGate(Point p,float open,float turn,int color){
        if(open<=0)return;
        float radius=54*open*Battle.WardenScale;
        FaceClock(p,radius,open,GateField,false);
        // FaceClock switches to world space. Re-anchor every ember to its gate.
        for(int i=0;i<24;i++){
            float a=i*Tau/24+turn;
            Point d=Point.Dir(a);
            float life=Mathf.Repeat(anim*.023f+.618f*i,1);
            float pulse=Mathf.Sin(life*Mathf.PI)*open;
            Point q=p+d*(radius*(.96f-life*.14f));
            Flake(q,3+life*life*19*open,pulse*.81f,pulse*(4+i%3),a,color);
        }
    }
    void TraceMotion(Battle b){
        if(b.PortalVisible){
            float open=Mathf.Clamp01((46-b.age)/10f);
            TimeGate(b.portal,open,-b.age*.048f,Gold);
            TimeGate(b.origin,Mathf.Clamp01((36-b.age)/10f),b.age*.055f,0xbc7140);
        }
        if(b.pattern==Art.Hunt&&b.age<=b.beat){
            for(int i=0;i<30;i++){
                Point q=b.EchoTrail(i/30f);
                Box(q.x,q.y,4,3,3,1,Violet);
            }
        }
        if(b.pattern==Art.Reverse&&b.age<b.beat){
            int start=b.frame-b.age-1;
            int last=Mathf.Min(b.age,61);
            for(int i=0;i<last;i+=3){
                Point q=b.record.frames[start+i].bossAt;
                int color=b.Rewinding?Gold:Violet;
                Box(q.x,q.y,5,4,4,2,color);
                if(i%15==0)Ring(q,22,3,1.5f,color,16);
            }
        }
        if(b.pattern==Art.Hand&&b.age>=44&&b.age<b.beat)
            Ring(b.landing,38,4,1.5f,Gold,24);
        if(b.pattern==Art.Feint&&b.age>=b.beat+26&&b.age<b.beat+55)
            Line(b.core,b.FeintCenter,5,4,Gold);
    }
    void Warden(Point c,bool midnight,bool phase){
        int form=isReplay?replayForm:sceneGame==null?1:sceneGame.finishProgress>0?sceneGame.form:sceneGame.VisibleForm;
        if(form>=2){
            if(!visualPose.vanished)NewWarden(c,form,midnight);
            return;
        }
        PrepareWarden();
        BossPose motion=visualPose;
        float slump=0;
        if(sceneGame!=null&&!isReplay){
            float danger=Mathf.Clamp01(1-sceneGame.bossHP/(.36f*sceneGame.rules.bossHP));
            float twitch=danger*Mathf.Pow(Mathf.Max(0,Mathf.Sin(anim*.11f)),7)*Mathf.Sin(anim*1.7f);
            motion.bank+=twitch*4.7f;motion.lean+=twitch*2;
            if(motion.exposed&&!midnight)slump=Mathf.Clamp01(Mathf.Min(sceneGame.OpeningLeft,sceneGame.OpeningTicks-sceneGame.OpeningLeft)/11f);
            if(sceneGame.finishProgress>0)slump=FadeStep(sceneGame.finishProgress,.46f,.64f);
            motion.lean+=slump*8;
        }
        if(motion.vanished)return;
        Shadow(c,49*Battle.WardenScale);
        float aim=isReplay?(replayTarget-c).Angle:sceneGame==null?1.2f:(sceneGame.pos-c).Angle;
        if(motion.oriented)aim=motion.heading;
        float pulse=Mathf.Sin(anim*.056f);
        float h=(3+2*pulse)*Battle.WardenScale+motion.height;
        Place(c,h,aim);
        model=model*Matrix4x4.Scale(Vector3.one*Battle.WardenScale);
        Matrix4x4 basePose=model;
        float curl=Mathf.Clamp01(motion.height/62f);
        float plant=motion.coil;
        // Convert ground travel into the boss's local axes. Groups of roots
        // reach ahead, plant, then push back as the body passes over them.
        float speed=rootStep.Length;
        float stride=speed>25?0:Mathf.Clamp01(speed/2f)*(1-curl);
        Vector3 travel=Quaternion.Inverse(Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0))
            *V(rootStep.x,0,-rootStep.y).normalized;
        float rush=sceneGame!=null&&!isReplay&&sceneGame.RushActive?
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(sceneGame.beat-Battle.RushTicks,sceneGame.beat-4,sceneGame.age)):0;
        bool open=motion.exposed||midnight;
        // Inertia is applied above the planted roots. The collision center stays put.
        Vector3 recoilLocal=Quaternion.Inverse(Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0))
            *V(motion.recoil.x,0,-motion.recoil.y);
        float transfer=stride*Mathf.Sin(rootPhase*Tau);
        float dip=stride*(1-Mathf.Cos(rootPhase*Tau*2))*1.52f;
        float strain=(1-plant)*stride;
        motion.bank+=transfer*3.1f-recoilLocal.x*14;
        motion.lean+=recoilLocal.z*14+strain*travel.z*3;
        int trim=open?0xffea92:phase?0xff8749:Trim;
        int tint=open?0xffe090:phase?0xffaca4:0xfff9ee;
        for(int i=0;i<20;i++){
            float a=Tau*i/20;
            Vector3 root=Polar(13,49,a),knee=Polar(25,19+5*Mathf.Cos(i*7),a+.16f);
            Vector3 ankle=Polar(39,4,a-.06f),tip=Polar(49+Mathf.Cos(i*15+anim*.04f)*6,0,a+.24f);
            float flick=Mathf.Sin(anim*.14f+i*2.2f);
            knee+=Polar(9*plant-6*curl,5*curl,a);
            ankle+=Polar(14*plant-16*curl,8*curl,a);
            tip+=Polar(22*plant-26*curl,(14+7*flick)*curl,a);
            float step=rootPhase*Tau+i*2.4f;
            float travelPhase=Mathf.Repeat(step/Tau+.25f,1);
            float reach=travelPhase<.5f?24-96*travelPhase:Mathf.SmoothStep(-24,24,2*travelPhase-1);
            float lift=Mathf.Max(0,-Mathf.Sin(Tau*travelPhase));
            Vector3 push=(travel*reach+Vector3.up*(15*lift*lift))*stride;
            tip+=push;ankle+=push*.82f;knee+=push*.46f;
            if(rush>0&&Mathf.Cos(a)>.52f){
                ankle+=V(0,16,19)*rush;tip+=V(0,20,38)*rush;
            }
            root.y-=13*plant+dip;
            root.x+=transfer*2+recoilLocal.x*2;
            root.z+=recoilLocal.z*2;
            PlantRoot(i,travelPhase,curl,rush,ref tip,ref ankle,ref knee);
            Root(root,knee,ankle,tip);
        }
        model=basePose*Matrix4x4.TRS(V(transfer*2,-dip,0),Quaternion.Euler(motion.lean*.35f,transfer*3,motion.bank*.4f),V(1+.13f*plant,1-.24f*plant,1+.13f*plant));
        Band(2,13,37,31,55,18,14,tint,.15f,10,0,0,28);
        Band(2,31,32,25,69,16,14,tint,.12f,10,0,0,26);
        model=model*Matrix4x4.Translate(Vector3.up*54)*Matrix4x4.Rotate(Quaternion.Euler(motion.lean*.65f,motion.twist*18-transfer*5,motion.bank*.6f))*Matrix4x4.Translate(Vector3.down*54);
        Band(2,53,25,21,85,13,12,tint,.12f,9);
        Band(2,69,28,19,90,12,11,tint,.12f,9);
        Band(2,81,19,16,94,9,8,tint);
        for(int j=-1;j<=1;j+=2){
            float angle=j*(1.2f+.2f*pulse);
            Vector3 shoulder=V(16*j,73,1),elbow=V(36*j,60+12*j+4*pulse,3),wrist=V(51*j,60+19*j+7*pulse,14);
            float reach=motion.arms*(1-motion.summon);
            float counter=stride*Mathf.Sin(rootPhase*Tau)*j;
            elbow.z+=counter*5;wrist.z+=counter*9;
            elbow=Vector3.Lerp(elbow,V(36*j,87,2),reach);
            wrist=Vector3.Lerp(wrist,V(44*j,111,10),reach);
            wrist.z+=motion.lean*.54f;
            wrist+=V(-recoilLocal.x*6,-j*transfer*2-motion.recoil.Length*4,-recoilLocal.z*7);
            elbow=Vector3.Lerp(elbow,V(28*j,67,29),rush);
            wrist=Vector3.Lerp(wrist,V(20*j,64,60),rush);
            elbow=Vector3.Lerp(elbow,V(24*j,51,6),slump);
            wrist=Vector3.Lerp(wrist,V(25*j,31,13),slump);
            if(motion.summon>0){
                float up=motion.arms;
                Vector3 elbowGoal=j<0?Vector3.Lerp(V(-26,57,14),V(-32,83,16),up):V(29,60,-5);
                Vector3 handGoal=j<0?Vector3.Lerp(V(-25,42,35),V(-28,108,30),up):V(43,45,7);
                elbow=Vector3.Lerp(elbow,elbowGoal,motion.summon);
                wrist=Vector3.Lerp(wrist,handGoal,motion.summon);
            }
            Joint(shoulder,7.2f,Black);Joint(elbow,4.65f,0x554037);Joint(wrist,3.9f,Leather);
            Rod(shoulder,elbow,7,4,Black,12);
            Rod(elbow,wrist,4.6f,3.7f,0x5c4337,12);
            Cuff(shoulder,elbow,.50f,6.12f,Brass);
            Cuff(elbow,wrist,.26f,4.79f,Brass);
            Rod(Vector3.Lerp(elbow,wrist,.72f),wrist,5,4.5f,Brass,14);
            Cuff(elbow,wrist,.82f,5.02f,Trim);
            for(int k=0;k<4;k++){
                Vector3 knuckle=wrist+V((5+k)*j,k*3-5,k*2);
                Vector3 nail=knuckle+V(j*(6+Mathf.Sin(k)*4),j*(k+4)+pulse*2,4+k*2);
                Rod(wrist,knuckle,2.4f,1.6f,0x624438,6);
                if(j<0&&motion.summon>0){
                    float up=motion.arms;
                    knuckle=Vector3.Lerp(knuckle,wrist+V((k-1.5f)*3,up*3,6),motion.summon);
                    nail=Vector3.Lerp(nail,knuckle+V(k-1.5f,-4+11*up,9-up*4),motion.summon);
                }
                Rod(knuckle,nail,1.65f,.1f,0x382627,5);
            }
            Matrix4x4 torso=model;
            float swing=motion.bank*1.5f+motion.arms*j*19+stride*11*Mathf.Sin(rootPhase*Tau+j*1.5f);
            model=torso*Matrix4x4.Translate(wrist)*Matrix4x4.Rotate(Quaternion.Euler(-motion.lean*1.4f,0,-swing))*Matrix4x4.Translate(-wrist);
            Bell(wrist,2.6f,12+4*pulse);
            model=torso;
            Bell(V(16*j,76,13),2.1f,15-6*j);
            for(int i=0;i<4;i++){
                Vector3 stem=V(6*j,94,0),branch=V((13+3*i)*j,100+Mathf.Cos(i*2)*6,1);
                Vector3 fork=branch+V((2+i)*j,7+i*3,1);
                Rod(stem,branch,2.2f,1.5f,0x362b31,5);
                Rod(branch,fork,1.7f,.12f,0x503830,5);
            }
            Rod(V(17*j,80,11),V(0,65,20),.83f,.62f,trim,5);
            for(int i=0;i<3;i++){
                Vector3 a=Polar(18,77-i*5,angle),b=V((39+7*i)*j,68-9*i,-13),q=V((58+4*i)*j,70-9*i+6*Mathf.Sin(i+anim*.06f),-34);
                q+=V(j*7,12+7*Mathf.Sin(anim*.052f+i+j),-12)*curl;
                q.y-=slump*15;
                Quad(a,b,q,b+V(0,-8,0),tint,.82f,V(.49f,.52f,2),V(.32f,.55f,2),V(.21f,.51f,2),V(.32f,.48f,2));
            }
        }
        Orb(V(0,96,3),10,12,Black,12);
        Rod(V(0,84,14),V(0,102,7),.28f,8.4f,Bone,12);
        Rod(V(0,102,7),V(0,107,5),8.4f,2,Bone,12);
        for(int i=-1;i<=1;i++){
            Vector3 q=V(i*3.5f,96,15-Mathf.Abs(i)*1.25f);
            Orb(q,1.22f,5-Mathf.Abs(i)*2,Black,6);
            Orb(q+V(0,0,1),.59f,3.65f-Mathf.Abs(i)*1.6f,phase?0xff4c28:0xffac39,5);
        }
        Bell(V(0,68,20),5,6);
        Bell(V(0,82,17),2.1f,5);
        float needle=.86f+.65f*Mathf.Sin(anim*.018f);
        if(!isReplay&&sceneGame!=null&&sceneGame.pattern!=Art.None){
            float windup=Mathf.Clamp01(sceneGame.age/(float)sceneGame.beat);
            needle=-1.66f+Tau*(.22f*windup+1.36f*windup*windup);
            if(sceneGame.Rewinding){
                float turn=62f/sceneGame.beat;
                needle=2*(-1.66f+Tau*(.22f*turn+1.36f*turn*turn))-needle;
            }
            if(sceneGame.CastingRewind)needle=-Tau*Mathf.Pow(sceneGame.age/(float)Battle.Windup,1.65f);
            if(sceneGame.Stasis)needle=0;
        }
        if(sceneGame!=null&&!isReplay&&sceneGame.finishProgress>0){
            float t=sceneGame.finishProgress;
            needle-=Tau*5*FadeStep(t,.1f,.5f);
            Dial(V(0,102,-4),30,needle,Trim);
            return;
        }
        Dial(V(0,102,-4),30,needle,trim);
        if(open){
            // A single clock surrounding the entire body counts down the opportunity.
            Ring(c,55*Battle.WardenScale,4,3,Gold);
            int ticks=12;
            if(motion.exposed&&!isReplay&&sceneGame!=null&&sceneGame.Exposed)
                ticks=Mathf.CeilToInt(12f*sceneGame.OpeningLeft/sceneGame.OpeningTicks);
            for(int i=0;i<12;i++){
                Point ray=Point.Dir(-Mathf.PI*.5f+i*Tau/12)*Battle.WardenScale;
                Line(c+ray*58,c+ray*(i%3==0?74:68),5,i<ticks?4:2,i<ticks?0xfff0a6:Brass);
            }
        }else Ring(c,56,2.3f,1.7f,phase?Pink:Brass);
    }
    Vector3[] land,landUV;
    Color32[] landColors;
    int[] landFaces;
    float lastScale;
    void Forest(int time,float scale){
        if(land==null||scale!=lastScale){
            lastScale=scale;
            Terrain(scale);
            land=vertices.ToArray();landUV=uvs.ToArray();landColors=colors.ToArray();landFaces=triangles.ToArray();
        }else{
            vertices.AddRange(land);colors.AddRange(landColors);uvs.AddRange(landUV);triangles.AddRange(landFaces);
        }
        Place(Battle.Boss,0,-Mathf.PI*.5f);
        for(int i=0;i<145;i++){
            float r=120+(i*177)%720;
            Vector3 point=Polar(r,10+(time*.19f+i*137)%245,i*2.39f+.015f*Mathf.Sin(i+time*.018f));
            Rod(point,point+V(.8f,1.85f,.2f),.5f+.56f*Mathf.Abs(Mathf.Sin(i+time*.035f)),.1f,i%3==0?0xffde9c:0xf07c58,3);
        }
    }
    void Terrain(float scale){
        Place(Battle.Boss,0,-Mathf.PI*.5f);
        float w=480*scale,h=320*scale;
        Quad(V(-w,0,-h),V(w,0,-h),V(w,0,h),V(-w,0,h),0xfff9f5,1,V(0,0,3),V(1,0,3),V(1,1,3),V(0,1,3));
        Ring(Battle.Boss,179,.6f,1.8f,0x995d31);
        Ring(Battle.Boss,168,.6f,1,0xb5844b);
        for(int i=0;i<60;i++){
            float a=i*Mathf.PI/30;
            Point q=Battle.Boss+Point.Dir(a)*159;
            Box(q.x,q.y,1,i%5==0?21:8,2,0,0xc08a44,a);
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<30;i++){
                float x=(i-14.5f)*w/15,z=(i-14.5f)*h/15;
                Box(480+x,320+s*(h-15*scale),9,w/15-1,30*scale,18,0x403043);
                Box(480+s*(w-15*scale),320+z,9,30*scale,h/15-1,18,0x403043);
            }
        }
        for(int i=0;i<64;i++){
            float a=i*Tau/64,b=(i+1)*Tau/64;
            layer=6;
            Quad(Polar(2280,-450,a),Polar(2280,-450,b),Polar(2280,1850,b),Polar(2280,1850,a),White);
            Quad(Polar(2280,1850,a),Polar(2280,1850,b),Vector3.up*1850,Vector3.up*1850,White);
            layer=0;
            float u=Mathf.PingPong(i/8f,1),v=Mathf.PingPong((i+1)/8f,1);
            Quad(Polar(1650,-230,a),Polar(1650,-230,b),Polar(1650,238,b),Polar(1650,238,a),0xffffff,1,V(u,.77f,4),V(v,.77f,4),V(v,1,4),V(u,1,4));
        }
        layer=5;
        for(int i=0;i<30;i++){
            float a=i*Tau/30,r=scale*(1/Mathf.Max(Mathf.Abs(Mathf.Sin(a))/480,Mathf.Abs(Mathf.Cos(a))/320))+92;
            Point p=Battle.Boss+Point.Dir(a-Mathf.PI/2)*r;
            Place(p,-24,a-Mathf.PI/2);
            Rod(V(0,-55,0),V(0,29,0),130,89,0x503428,7);
            if(i%5==2||i%5==3){
                int stone=0x62483b;
                float top=124+i%3*21;
                for(int j=-1;j<=1;j+=2){
                    Vector3 q=V(j*60,0,0);
                    Rod(q,q+V(0,41,0),30,25,stone,8);
                    Rod(q+V(0,41,0),q+V(0,top,0),17,16,stone,9);
                    Rod(q+V(0,top-9,0),q+V(0,top+3,0),24,21,0x936448,8);
                }
                for(int k=0;k<13;k++){
                    if(i%2==0&&k>6&&k<10)continue;
                    float t=k*Mathf.PI/13;
                    Vector3 x=V(Mathf.Cos(t)*60,top+Mathf.Sin(t)*60,0);
                    t+=Mathf.PI/13;
                    Rod(x,V(Mathf.Cos(t)*60,top+Mathf.Sin(t)*60,0),18,17,0x75523f,6);
                }
            }else{
                float bend=38*Mathf.Sin(i*7),top=145+65*Mathf.Sin(i*5);
                Vector3 mid=V(bend,top*.6f,0),fork=V(-bend*.4f,top,0);
                Rod(Vector3.zero,mid,38,19,0x432b24);
                Rod(mid,fork,20,14,0x412920);
                for(int k=0;k<7;k++){
                    int side=k%2==0?1:-1;
                    Vector3 q=k<2?mid:fork;
                    Vector3 elbow=q+V((51+k*6)*side,20+k*10,Mathf.Sin(i+k)*49);
                    Vector3 end=elbow+V(38*side,38+5*k,10);
                    Rod(q,elbow,11,6,0x422920,5);
                    Rod(elbow,end,6,2,0x442920,5);
                    Rod(end,end+V(35*side,39,-14),2,.1f,0x432921,4);
                    Rod(elbow,elbow+V(-18*side,39,13),3,.1f,0x432820,4);
                }
            }
        }
        layer=0;
    }
}
}
