using UnityEngine;
using System.Collections.Generic;

namespace EchoRoom {
// Local model coordinates are measured in recording units. Positive Z is forward.
// Texture 1 = player, 2 = boss, 3 = ground, 4 = horizon, 5 = distant stone, 6 = sky, 7 = player rear.
public sealed partial class ArenaMesh {
    readonly List<Vector3> uvs=new List<Vector3>(75000);
    Matrix4x4 model;
    int anim,layer;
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
    void Rod(Vector3 a,Vector3 b,float r,float end,int color,int sides=7){
        Vector3 axis=(b-a).normalized;
        Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Vector3.forward:Vector3.up).normalized;
        Vector3 v=Vector3.Cross(axis,u);
        Vector3 prev=u;
        for(int i=1;i<=sides;i++){
            float k=Tau*i/sides;
            Vector3 q=u*Mathf.Cos(k)+v*Mathf.Sin(k);
            float l=.76f+.19f*q.y+.13f*q.x+.12f*q.z;
            Quad(a+prev*r,a+q*r,b+q*end,b+prev*end,color,l);
            prev=q;
        }
    }
    void Orb(Vector3 p,float w,float h,int color,int n=8){
        Rod(p-Vector3.up*h,p-Vector3.up*h*.45f,0,w*.9f,color,n);
        Rod(p-Vector3.up*h*.45f,p+Vector3.up*h*.45f,w*.9f,w,color,n);
        Rod(p+Vector3.up*h*.45f,p+Vector3.up*h,w,0,color,n);
    }
    void Bell(Vector3 top,float size,float length){
        Vector3 bottom=top-Vector3.up*length;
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
        Vector3 a=V(0,y,depth+lean),d=V(0,y2,depth2+lean2);
        for(int i=1;i<=n;i++){
            float r=Tau*i/n,s=Mathf.Sin(r),c=Mathf.Cos(r);
            float ripple=1+folds*Mathf.Sin(7*r+anim*.053f);
            Vector3 b=V(w*s*ripple,y-rag*(i%2)*(.74f+.25f*Mathf.Cos(r*3)),depth*c*ripple+lean);
            Vector3 e=V(w2*s,y2,depth2*c+lean2);
            bool back=skin==1?Mathf.Cos(r-Mathf.PI/n)<0:c<-.12f;
            Quad(a,b,e,d,tint,.83f+.14f*s+.06f*Mathf.Cos(7*r),ClothUV(a,skin,back),ClothUV(b,skin,back),ClothUV(e,skin,back),ClothUV(d,skin,back));
            a=b;d=e;
        }
    }
    void Shadow(Point p,float size){
        Place(p,1.2f,-Mathf.PI*.5f);
        for(int i=0;i<18;i++){
            Vector3 a=Polar(size,0,i*Tau/18),b=Polar(size,0,(i+1)*Tau/18);
            a.z*=.71f;b.z*=.71f;
            Quad(Vector3.zero,a,b,Vector3.zero,0x36221f);
        }
    }
    void BackCloak(float gait,int tint){
        // A continuous flared cape with a rounded hem and gentle cloth motion.
        // Widths and image-space heights follow the supplied rear artwork.
        const int segments=20;
        float[] heights={37,33,29,23,16,10};
        float[] halfWidths={8.1f,11.4f,10.6f,11.2f,12.1f,13.0f};
        float[] depths={7.5f,8.7f,9.0f,9.9f,11.4f,12.1f};
        Vector3 CapePoint(int row,int col){
            float a=Mathf.PI*.39f+Mathf.PI*1.22f*col/segments;
            float t=row/(float)(heights.Length-1);
            float swing=t*(gait*3.6f+Mathf.Sin(anim*.09f)*.8f);
            float fold=Mathf.Sin(a*9+anim*.025f)*.55f*t;
            float hem=row==heights.Length-1?3.6f*Mathf.Abs(Mathf.Sin(a)):0;
            return V(Mathf.Sin(a)*halfWidths[row],heights[row]+hem,
                Mathf.Cos(a)*depths[row]-swing+fold);
        }
        for(int row=0;row<heights.Length-1;row++){
            for(int i=0;i<segments;i++){
                Vector3 a=CapePoint(row,i),b=CapePoint(row,i+1);
                Vector3 c=CapePoint(row+1,i+1),d=CapePoint(row+1,i);
                float light=.94f+.06f*Mathf.Sin(i*Mathf.PI/segments);
                Quad(a,b,c,d,tint,light,RearUV(a),RearUV(b),RearUV(c),RearUV(d));
            }
        }
    }
    void Pilgrim(Point p,float aim,int col,bool ghost,bool dodge,Frame pose){
        Shadow(p,13);
        float gait=0;
        if(sceneGame!=null&&!isReplay&&!ghost&&sceneGame.record.frames.Count>=2){
            var tape=sceneGame.record.frames;
            gait=Mathf.Min(1,(p-tape[tape.Count-2].Pos).Length*.3f);
        }
        if(ghost)gait=.47f;
        bool roll=pose.rollFrame>0;
        float step=pose.lift>0?.64f:gait*Mathf.Sin(anim*.28f);
        float bob=roll?0:Mathf.Abs(step)*1.4f+.26f*Mathf.Sin(anim*.073f);
        Place(p,pose.lift+bob,aim);
        if(roll){
            float t=Mathf.SmoothStep(0,1,pose.rollFrame/(float)Battle.RollTime);
            Vector3 pivot=World(p,19);
            Point d=Point.Dir(pose.rollAngle);
            Quaternion q=Quaternion.AngleAxis(360*t,V(-d.y,0,-d.x));
            model=Matrix4x4.TRS(pivot,q,Vector3.one)*Matrix4x4.Translate(-pivot)*model*
                Matrix4x4.Scale(V(1,.71f,1));
        }
        int tint=ghost?0x92cfff:0xffffff;
        int metal=ghost?col:Trim;
        for(int j=-1;j<=1;j+=2){
            Vector3 hip=V(3.5f*j,25,0),knee=V(4*j,13+Mathf.Max(0,j*step)*4,2+j*step*5);
            Vector3 boot=V(5*j,3+Mathf.Max(0,j*step)*4,j*step*8);
            Rod(hip,knee,3.7f,2.55f,Black);
            Rod(knee,boot,2.65f,1.9f,Leather);
            Rod(knee,knee-Vector3.up*1.2f,2.8f,2.8f,Brass);
            Rod(boot-V(0,0,2),boot+V(0,-.65f,4),2.2f,1.9f,Black);
            Orb(boot+V(0,-.65f,4),1.87f,1.9f,Leather,6);
            Vector3 arm=V(7*j,35,0),elbow=V(j*8,27,j>0?5:-step*4),hand=V(j*6,j>0?30:20,j>0?13:3);
            Rod(arm,elbow,3.4f,2.5f,Black);
            Rod(elbow,hand,2.5f,1.6f,Leather);
            Rod(elbow,Vector3.Lerp(elbow,hand,.16f),2.7f,2.7f,metal);
            Orb(hand,1.85f,2,Black,6);
            if(j>0){
                Rod(hand,hand+V(0,2,9),1.34f,1.2f,Brass);
                Rod(hand+V(0,2,8),hand+V(0,2,10),1.52f,1.49f,metal);
                if(pose.fire)Orb(hand+V(0,2,12),1.5f,1.5f,0xffedaa);
            }
        }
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
        BackCloak(gait,tint);
        Band(1,31,11.5f,7.3f,39,6,5.7f,tint,.08f,3);
        Band(1,36,8.6f,7.4f,40,6,5.8f,tint);
        Band(1,40,6,6,45,5,5,Bone);
        Band(1,39,6.5f,6.6f,45,6.2f,6.3f,tint,0,0,-.7f,.6f);
        Band(1,45,6.2f,6.3f,49,4.6f,4.7f,tint,0,0,.6f,0);
        Band(1,49,4.6f,4.7f,53,.03f,.03f,tint,0,0,0,-1.6f);
        for(int i=-1;i<=1;i+=2){
            Vector3 cheek=V(4*i,44,5.4f),brow=V(0,47.6f,6.4f),chin=V(0,40,7.5f);
            Quad(cheek,brow,chin,V(3*i,42,6.3f),Bone,i<0?.76f:1);
            Rod(V(3*i,44.8f,6.6f),V(.52f*i,43.5f,7.2f),.48f,.29f,Black,5);
            Rod(V(5.7f*i,41,3),V(0,49,5),.43f,.22f,metal,5);
        }
        Bell(V(5,36,5.5f),1.3f,4);
        if(ghost||dodge||pose.lift>0)Ring(p,13+pose.lift*.12f,2.6f,dodge?2.2f:1.2f,col,24);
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
    BossPose replayPose;
    Point replayTarget, rootStep;
    void TimeGate(Point p,float open,float turn,int color){
        if(open<=0)return;
        Place(p,0,-Mathf.PI*.5f);
        float radius=54*open;
        Ring(p,radius,4,2.5f,color,36);
        for(int i=0;i<12;i++){
            float angle=i*Tau/12+turn;
            Vector3 inner=Polar(radius*.7f,5,angle);
            Vector3 outer=Polar(radius,5,angle);
            Rod(inner,outer,1.7f,1.1f,color,4);
            float height=(i%3==0?101:48)*open;
            Vector3 firefly=Polar(radius,height*(.68f+.26f*Mathf.Sin(angle*3+anim*.15f)),angle);
            Rod(firefly-Vector3.up*(12*open),firefly,.22f,1.4f,color,4);
            Orb(firefly,1.6f,2.4f,0xfff3cf,5);
        }
        Rod(V(0,4,0),Polar(radius,4,turn*3),2,.6f,color,4);
    }
    void TraceMotion(Battle b){
        if(b.PortalVisible){
            float open=Mathf.Clamp01((46-b.age)/10f);
            TimeGate(b.portal,open,-b.age*.048f,Gold);
            TimeGate(b.origin,Mathf.Clamp01((36-b.age)/10f),b.age*.055f,Violet);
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
        if(b.pattern==Art.Bell&&b.age<b.beat)
            Ring(b.landing,53,4,3,Gold,36);
        if(b.pattern==Art.Feint&&b.age>=b.beat+26&&b.age<b.beat+55)
            Line(b.core,b.FeintCenter,5,4,Gold);
    }
    void Warden(Point c,Point weak,bool midnight,bool phase){
        BossPose motion=isReplay?replayPose:sceneGame==null?default(BossPose):sceneGame.pose;
        if(motion.vanished)return;
        Shadow(c,49);
        float aim=isReplay?(replayTarget-c).Angle:sceneGame==null?1.2f:(sceneGame.pos-c).Angle;
        if(!isReplay&&sceneGame!=null&&sceneGame.pattern==Art.Sweep)aim=sceneGame.Blade(Mathf.Clamp((sceneGame.age-sceneGame.beat+15)/48,0,sceneGame.Passes-1));
        float pulse=Mathf.Sin(anim*.056f);
        float h=3+2*pulse+motion.height;
        Place(c,h,aim);
        Matrix4x4 basePose=model;
        float curl=Mathf.Clamp01(motion.height/62f);
        float plant=motion.coil;
        // Convert ground travel into the boss's local axes. Groups of roots
        // reach ahead, plant, then push back as the body passes over them.
        float speed=rootStep.Length;
        float stride=speed>25?0:Mathf.Clamp01(speed/2f)*(1-curl);
        Vector3 travel=Quaternion.Inverse(Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0))
            *V(rootStep.x,0,-rootStep.y).normalized;
        int trim=phase?0xff8749:Trim;
        int tint=phase?0xffaca4:0xfff9ee;
        for(int i=0;i<20;i++){
            float a=Tau*i/20;
            Vector3 root=Polar(13,49,a),knee=Polar(25,19+5*Mathf.Cos(i*7),a+.16f);
            Vector3 ankle=Polar(39,4,a-.06f),tip=Polar(49+Mathf.Cos(i*15+anim*.04f)*6,0,a+.24f);
            float flick=Mathf.Sin(anim*.14f+i*2.2f);
            knee+=Polar(9*plant-6*curl,5*curl,a);
            ankle+=Polar(14*plant-16*curl,8*curl,a);
            tip+=Polar(22*plant-26*curl,(14+7*flick)*curl,a);
            float step=anim*.31f+i*2.4f;
            float lift=Mathf.Max(0,Mathf.Cos(step));
            Vector3 push=(travel*(14*Mathf.Sin(step))+Vector3.up*(13*lift))*stride;
            tip+=push;ankle+=push*.82f;knee+=push*.46f;
            root.y-=13*plant;
            Rod(root,knee,6,4.3f,0x563e36,5);
            Rod(knee,ankle,4.5f,2.3f,0x715045,5);
            Rod(ankle,tip,2.5f,.1f,0x412e31,5);
        }
        model=basePose*Matrix4x4.TRS(Vector3.zero,Quaternion.Euler(motion.lean*.35f,0,motion.bank*.4f),V(1+.13f*plant,1-.24f*plant,1+.13f*plant));
        Band(2,13,37,31,55,18,14,tint,.15f,10,0,0,28);
        Band(2,31,32,25,69,16,14,tint,.12f,10,0,0,26);
        model=model*Matrix4x4.Translate(Vector3.up*54)*Matrix4x4.Rotate(Quaternion.Euler(motion.lean*.65f,0,motion.bank*.6f))*Matrix4x4.Translate(Vector3.down*54);
        Band(2,53,25,21,85,13,12,tint,.12f,9);
        Band(2,69,28,19,90,12,11,tint,.12f,9);
        Band(2,81,19,16,94,9,8,tint);
        for(int j=-1;j<=1;j+=2){
            float angle=j*(1.2f+.2f*pulse);
            Vector3 shoulder=V(16*j,73,1),elbow=V(36*j,60+12*j+4*pulse,3),wrist=V(51*j,60+19*j+7*pulse,14);
            float reach=motion.arms;
            elbow=Vector3.Lerp(elbow,V(36*j,87,2),reach);
            wrist=Vector3.Lerp(wrist,V(44*j,111,10),reach);
            wrist.z+=motion.lean*.54f;
            Rod(shoulder,elbow,7,4,Black);
            Rod(elbow,wrist,4.6f,3.7f,0x5c4337);
            Rod(Vector3.Lerp(elbow,wrist,.72f),wrist,5,4.5f,Brass);
            for(int k=0;k<4;k++){
                Vector3 knuckle=wrist+V((5+k)*j,k*3-5,k*2);
                Vector3 nail=knuckle+V(j*(6+Mathf.Sin(k)*4),j*(k+4)+pulse*2,4+k*2);
                Rod(wrist,knuckle,2.4f,1.6f,0x624438,6);
                Rod(knuckle,nail,1.65f,.1f,0x382627,5);
            }
            Matrix4x4 torso=model;
            float swing=motion.bank*1.5f+motion.arms*j*19;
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
            needle=Mathf.Lerp(-1.66f,1.66f,windup);
            if(sceneGame.Rewinding)needle=-needle;
        }
        Dial(V(0,102,-4),30,needle,trim);
        // A floating sigil tracks the actual damage multiplier.
        Place(weak,(midnight?61:38)+motion.height,aim);
        float size=midnight?14:7;
        Orb(Vector3.zero,size,size*1.3f,0xffba28);
        for(int i=0;i<4;i++){
            Vector3 a=V(Mathf.Sin(i*Mathf.PI/2),Mathf.Cos(i*Mathf.PI/2),0);
            Vector3 b=V(a.y,-a.x,0);
            Rod(a*size*1.65f,b*size*1.65f,.63f,.63f,0xffef95,4);
        }
        Orb(V(0,0,size*.65f),size*.6f,size*.75f,0xfff7d0);
        Ring(c,56,2.3f,1.7f,phase?Pink:Brass);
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
        for(int i=0;i<95;i++){
            float r=240+(i*177)%560;
            Vector3 point=Polar(r,16+(time*.25f+i*137)%205,i*2.39f+.015f*Mathf.Sin(i+time*.018f));
            Rod(point,point+V(1,2,1),1.4f,.1f,i%3==0?Trim:0xd98d46,3);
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
                Box(480+x,320+s*(h-15*scale),9,w/15-1,30*scale,18,0x614538);
                Box(480+s*(w-15*scale),320+z,9,30*scale,h/15-1,18,0x614538);
            }
        }
        for(int i=0;i<64;i++){
            float a=i*Tau/64,b=(i+1)*Tau/64;
            layer=6;
            Quad(Polar(2280,-450,a),Polar(2280,-450,b),Polar(2280,1850,b),Polar(2280,1850,a),White);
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
