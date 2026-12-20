using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoRoom {
// Coordinates are in recording pixels on XZ. All cube faces share a single dynamic mesh.
public sealed partial class ArenaMesh {
    readonly List<Vector3> vertices=new List<Vector3>(30000);
    readonly List<Color32> colors=new List<Color32>(30000);
    readonly List<int> triangles=new List<int>(45000);
    readonly Vector3[] corners=new Vector3[8];
    public readonly Mesh mesh;
    public const float Unit=1f/32;
    public const int Cyan=0x56f7ff,Gold=0xffd668,Pink=0xff4b90,Violet=0xb78aff,White=0xf2fdff;
    public static readonly int[] Palette={0x67c8ff,0x9891ff,0xe890ff,0xff9aab,0xffcb63,0x8df1be,0x4ffbff};
    public ArenaMesh(){
        mesh=new Mesh{name="Echo room geometry",hideFlags=HideFlags.DontSave};
        mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.MarkDynamic();
    }
    public static Vector3 World(Point p,float h){return new Vector3(p.x-480,h,320-p.y)*Unit;}
    public static Point FromWorld(Vector3 v){return new Point(v.x/Unit+480,320-v.z/Unit);}
    static Color32 Shade(int col,float shade){
        return new Color32((byte)((col>>16&255)*shade),(byte)((col>>8&255)*shade),(byte)((col&255)*shade),255);
    }
    void Face(int a,int b,int c,int d,int rgb,float shade){
        Color32 color=Shade(rgb,shade);int i=vertices.Count;
        vertices.Add(corners[a]);vertices.Add(corners[b]);vertices.Add(corners[c]);vertices.Add(corners[d]);
        for(int j=0;j<4;j++){colors.Add(color);uvs.Add(Vector3.zero);}
        triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
        triangles.Add(i+2);triangles.Add(i+3);triangles.Add(i);
    }
    // h is the top face height. The visual relief does not alter the XZ hit boxes.
    void Box(float x,float y,float h,float w,float d,float height,int rgb,float yaw=0){
        float cos=Mathf.Cos(yaw),sin=Mathf.Sin(yaw);
        for(int i=0;i<4;i++){
            float dx=(i==0||i==3?-.5f:.5f)*w,dy=(i<2?-.5f:.5f)*d;
            corners[i]=World(new Point(x+dx*cos-dy*sin,y+dy*cos+dx*sin),h);
            corners[i+4]=corners[i]-Vector3.up*(height*Unit);
        }
        Face(0,1,2,3,rgb,1);
        if(height<=0)return;
        Face(0,1,5,4,rgb,.52f);Face(1,2,6,5,rgb,.43f);
        Face(2,3,7,6,rgb,.67f);Face(3,0,4,7,rgb,.78f);
        Face(4,5,6,7,rgb,.35f);
    }
    void Line(Point a,Point b,float h,float width,int col){
        Point mid=(a+b)*.5f;
        Box(mid.x,mid.y,h,(a-b).Length+width*.25f,width,0,col,(b-a).Angle);
    }
    void Ring(Point p,float radius,float h,float w,int color,int segments=64){
        for(int i=0;i<segments;i++){
            float a=(i+.5f)*Mathf.PI*2/segments;
            Point q=p+Point.Dir(a)*radius;
            Box(q.x,q.y,h,w,2*radius*Mathf.Tan(Mathf.PI/segments)+.3f,0,color,a);
        }
    }
    void Border(Point p,float w,float d,float h,int color){
        for(int i=-1;i<=1;i+=2){
            Box(p.x+w*i/2,p.y,h,2,d,0,color);
            Box(p.x,p.y+d*i/2,h,w,2,0,color);
        }
    }
    // Distant clock towers sit beyond the playable floor and have no colliders.
    void Skyline(int f,bool phase){
        int light=phase?0xb44269:0x8161b6;
        for(int i=0;i<48;i++){
            float angle=i*Mathf.PI/24;
            Point dir=Point.Dir(angle),p=Battle.Boss+dir*(1150+i%3*72);
            float h=65+(i*89)%147;
            int stone=i%2==0?0x29264f:0x252344;
            Box(p.x,p.y,h,88,94,h+240,stone,angle);
            Box(p.x,p.y,h+10,101,107,10,0x383364,angle);
            Box(p.x,p.y,h+24,74,79,14,stone,angle);
            Point slit=p-dir*44.3f;
            Box(slit.x,slit.y,h-12,1,5,76,light,angle);
            if(i%4==0){
                Box(p.x,p.y,h+86,42,42,63,0x383064,angle);
                Box(p.x,p.y,h+111,20,20,25,light,angle);
                Box(p.x,p.y,h+140+7*Mathf.Sin(f*.03f+i),10,10,10,0xffd293,angle+f*.018f);
            }
            Point wall=Battle.Boss+dir*1340;
            Box(wall.x,wall.y,44,65,184,360,0x1b193a,angle);
            for(int k=0;k<3;k++){
                Point star=Battle.Boss+Point.Dir(angle+.04f*k)*1450;
                float glow=200+((i*101+k*79)%430)+12*Mathf.Sin(i+k+f*.012f);
                float size=k==1?5:3;
                Box(star.x,star.y,glow,size,size,size,k==1?light:0x504783);
            }
        }
    }
    void Room(int f,bool phase,bool three,bool follow,float scale){
        if(three){Forest(f,scale);return;}
        int floorStart=vertices.Count;
        int accent=phase?0xbc3469:0x7756e6;
        Box(480,320,-1,960,640,45,0x29244b);
        Box(480,320,-23,966,646,4,accent);
        for(int i=0;i<15;i++)for(int j=0;j<10;j++)
            Box(32+i*64,32+j*64,0,62.7f,62.7f,0,(i+j)%2==0?0x171a39:0x151834);
        for(int i=1;i<15;i++)for(int j=1;j<10;j++)Box(64*i,64*j,.2f,2,2,0,0x535485);
        for(int edge=0;edge<4;edge++){
            bool horizontal=edge<2;
            int count=horizontal?15:10;
            for(int i=0;i<count;i++){
                float x=horizontal?32+i*64:edge==2?16:944;
                float y=horizontal?(edge==0?16:624):32+i*64;
                bool door=Math.Abs(i-(count-1)/2f)<1;
                float h=door?4:follow||edge==1?7:three?28:4;
                Box(x,y,h,horizontal?62:30,horizontal?30:62,h+1,door?0x362863:0x373562);
                Box(x,y,h+.6f,horizontal?54:21,horizontal?21:54,0,0x27264c);
                Box(x,y,h+1,horizontal?42:4,horizontal?4:42,0,door?Cyan:accent);
            }
        }
        if(three){
            for(int i=0;i<4;i++){
                int x=(i%2==0?16:944),y=i<2?16:624;
                float h=follow?8:i<2?66:19;
                Box(x,y,h,36,36,h,0x534888);Box(x,y,h+4,29,29,4,accent);
                Box(x,y,h+9,24,24,5,0x26264c);Box(x,y,h+15,11,11,6,0xc2aeff);
            }
            for(int i=0;i<70;i++){
                float x=(i*311)%1440-240,y=(i*149)%1080-210;
                float h=-68+Mathf.Sin(i+f*.016f)*24;
                if(x>-24&&x<984&&y>-24&&y<664)continue;
                float size=5+i%18;
                Box(x,y,h,size,size,size,i%4==0?accent:0x292452,i+f*.008f);
            }
        }
        if(scale!=1)for(int i=floorStart;i<vertices.Count;i++){
            Vector3 v=vertices[i];v.x*=scale;v.z*=scale;vertices[i]=v;
        }
        Ring(Battle.Boss,185,.5f,2,0x453573);
        Ring(Battle.Boss,150,.5f,1,0x483778);
        Ring(Battle.Boss,93,.5f,2,0x3c3164);
        for(int i=0;i<60;i++){
            float a=i*Mathf.PI/30;Point q=Battle.Boss+Point.Dir(a)*166;
            Box(q.x,q.y,.8f,i%5==0?22:9,i%5==0?4:2,0,i%5==0?accent:0x524276,a);
        }
    }
    void Titan(int f,bool phase,bool midnight,bool three,Point center){
        if(three){figureLayer=10;Warden(center,midnight,phase);figureLayer=0;return;}
        float h=three?43+4*Mathf.Sin(f*.055f):13;
        int edge=phase?0xff387b:0xbb7aff,body=phase?0x8e2454:0x6832a8;
        Box(center.x+6,center.y+10,1,109,109,0,0x0b0a22);
        for(int i=0;i<12;i++){
            float a=f*.009f+i*Mathf.PI/6;
            Point p=center+Point.Dir(a)*72;
            Box(p.x,p.y,5,10,5,3,i%3==0?edge:body,a);
        }
        Box(center.x,center.y,h-7,94,94,h-10,body);
        Box(center.x,center.y,h-4,98,98,5,edge);
        if(three){
            Box(center.x,center.y,8,97,97,5,0x351952);
            for(int side=0;side<4;side++){
                float a=side*Mathf.PI/2;
                Point n=Point.Dir(a),axis=Point.Dir(a+Mathf.PI/2);
                Point face=center+n*47.5f;
                Box(face.x,face.y,28,2,68,18,0x311550,a);
                for(int j=-3;j<=3;j++){
                    Point notch=face+n*1.5f+axis*(j*9);
                    float span=j==0?13:j%2==0?7:4;
                    Box(notch.x,notch.y,19+span/2,2,j==0?5:3,span,j==0?Gold:edge,a);
                }
            }
        }
        Box(center.x,center.y,h,90,90,5,0x21113e);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            Box(center.x+39*i,center.y+39*j,h+4,19,19,10,body);
            Box(center.x+39*i,center.y+39*j,h+5,9,9,1,edge);
        }
        for(int i=-3;i<=3;i++)Box(center.x,center.y+i*(phase?5:2),h+.6f,62-12*Math.Abs(i),phase?5:2,0,Pink);
        Box(center.x,center.y,h+1,15,phase?26:12,0,0x170e37);
        Box(center.x,center.y,h+2,6,phase?23:10,0,White);
        if(visualPose.exposed||midnight)Ring(center,57,h+4,4,Gold);
    }
    void Actor(Point p,float aim,int col,bool ghost,bool dash,Frame pose=default(Frame),bool three=false){
        if(three){figureLayer=9;Pilgrim(p,aim,col,ghost,dash,pose);figureLayer=0;return;}
        bool rolling=three&&pose.rollFrame>0;
        float lift=three?pose.lift:0;
        float height=ghost?21:24;
        float turn=rolling?Mathf.SmoothStep(0,1,pose.rollFrame/(float)Battle.RollTime):0;
        float h=height+lift+(rolling?5*Mathf.Abs(Mathf.Sin(turn*4*Mathf.PI)):0);
        float shadow=24-lift*.13f;
        Box(p.x+3,p.y+5,2,shadow,shadow-2,0,0x080c25);
        if(lift>0||(!three&&pose.lift>0))Ring(p,13+pose.lift*.12f,2.5f,1.6f,col,20);
        int start=vertices.Count;
        float yaw=three?aim+Mathf.PI*.5f:0;
        Box(p.x,p.y,h,21,21,height-2,col,yaw);
        if(ghost)Box(p.x,p.y,h+.6f,16,16,0,0x283863,yaw);
        for(int i=-1;i<=1;i+=2){
            Point eye=p+Point.Dir(yaw)*(4*i);
            Box(eye.x,eye.y,h+1,3,7,0,ghost?col:0x0c1b37,yaw);
        }
        if(three){
            Point back=p-Point.Dir(aim)*10.6f;
            Box(back.x,back.y,h-5,13,2,9,0x112345,yaw);
            Box(back.x,back.y,h-7,7,2.3f,3,dash?Gold:col,yaw);
        }
        if(rolling){
            Vector3 center=World(p,h-height*.5f+1);
            Point dir=Point.Dir(pose.rollAngle);
            Vector3 axis=new Vector3(-dir.y,0,-dir.x);
            Quaternion rotation=Quaternion.AngleAxis(turn*360,axis);
            for(int i=start;i<vertices.Count;i++)vertices[i]=center+rotation*(vertices[i]-center);
            if(pose.dash)for(int i=-1;i<=1;i+=2){
                Point q=p+Point.Dir(pose.rollAngle+Math.PI/2)*(i*9);
                Line(q-dir*32,q-dir*12,4,2,ghost?col:Cyan);
            }
        }else{
            Point barrel=p+Point.Dir(aim)*15;
            Box(barrel.x,barrel.y,h-2,11,6,6,ghost?col:White,aim);
            if(dash)Border(p,31,31,h+1,White);
        }
    }
    // The moving encounter has a 1440 x 960 floor with a 48 px rim.
    static Point OnFloor(Point p){
        return new Point(Mathf.Clamp(p.x,-192,1152),Mathf.Clamp(p.y,-112,752));
    }
    void Arc(Point c,float radius,float a,float span,float h,int color,bool fill,bool stop=false){
        int count=Mathf.Max(12,Mathf.CeilToInt(span*radius/(stop?4:12)));
        Point Edge(float angle){
            Point d=Point.Dir(angle);
            float r=stop?Battle.ClearReach(c,d,radius):radius;
            if(d.x!=0)r=Mathf.Min(r,((d.x>0?1152:-192)-c.x)/d.x);
            if(d.y!=0)r=Mathf.Min(r,((d.y>0?752:-112)-c.y)/d.y);
            return c+d*Mathf.Max(0,r);
        }
        Point prev=Edge(a);
        for(int i=1;i<=count;i++){
            Point q=Edge(a+span*i/count);
            if(fill){
                corners[0]=World(c,h);corners[1]=World(prev,h);
                corners[2]=corners[3]=World(q,h);
                Face(0,1,2,3,color,1);
            }else if((q-prev).Length>.1f)Line(prev,q,h,3,color);
            prev=q;
        }
    }
    void Warning(Battle b){
        Point c=b.core,p=b.anchor;
        int t=b.age,wait=b.beat-t;
        if(b.pattern==Art.None)return;
        if(b.pattern==Art.Ram){RushTrail(b);return;}
        if(b.pattern==Art.Summon){Conjure(b);return;}
        TraceMotion(b);
        if(b.Ritual)RitualArt(b);
        if(b.pattern==Art.HealthRewind){
            if(t<b.beat){
                int duration=b.Stasis?Battle.FreezeDuration:Battle.Windup;
                int passed=b.Stasis?t-Battle.Windup:t;
                float angle=-Mathf.PI*.5f-Tau*passed/duration;
                int color=b.Stasis?Cyan:Violet;
                FaceClock(c,111,passed/(float)duration,GateField,false);
                for(int j=0;j<12;j++){
                    Point dir=Point.Dir(b.Wedge(j));
                    Line(c+dir*89,c+dir*104,5,3,color);
                }
                Needle(c,angle,102,6,4,White);
                Arc(c,114,-Mathf.PI*.5f,Tau*(1-passed/(float)duration),5,color,false);
            }
            return;
        }
        if(wait>0)Arc(c,79,-Mathf.PI/2,Mathf.PI*2*t/b.beat,4,Gold,false);
        switch(b.pattern){
            case Art.Hand:
                Seal(p,Battle.HandRadius,wait,b.beat,DialField);
                break;
            case Art.Past:
                Seal(p,108,wait,b.beat,MemoryField);
                if(wait>0)Flake(p,25+Mathf.Sin(anim*.1f)*6,6,31,anim*.07f,Violet);
                break;
            case Art.Feint:
                if(t<b.beat+28)Seal(c,155,wait,b.beat,DialField);
                else Seal(b.FeintCenter,256,wait+59,31,MemoryField);
                break;
            case Art.Sweep:BladeArt(b);break;
            case Art.Rift:
                for(int i=0;i<5;i++){
                    int left=b.Delay(i)-t;
                    if(left< -10)continue;
                    float line=b.Lane(i);
                    if(b.Vertical?(line< -192||line>1152):(line< -112||line>752))continue;
                    Point at=b.Vertical?new Point(line,320):new Point(480,line);
                    Point axis=b.Vertical?new Point(0,1):new Point(1,0);
                    int size=b.Vertical?432:672;
                    Fault(at,axis,size,size,Battle.RiftWidth/2,left,Fracture,2.37f);
                }
                break;
            case Art.Bell:
                if(wait>0){
                    float charge=Mathf.Clamp01(1-wait/(float)b.beat);
                    FaceClock(b.landing,76,charge,GateField);
                    Crown(b.landing,76,charge,wait,true,Gold);
                    for(int j=0;j<3;j++){
                        float s=Mathf.Repeat((wait+j*14)/42f,1);
                        Ring(b.landing,19+42*s,8+67*s,1.8f,0xffc474,48);
                    }
                }else ChimeWave(b);
                break;
            case Art.Hunt:{
                Echo e=b.echoes[b.hunt];if(e.ended||e.saved>0)break;
                int color=e.bound?Cyan:Pink;
                FaceClock(p,36,Mathf.Clamp01(t/(float)b.beat),MemoryField,false);
                Line(c,c+Point.Dir((p-c).Angle)*Battle.ClearReach(c,Point.Dir((p-c).Angle),(p-c).Length),14,t>=b.beat&&(t-b.beat)%30<7?11:2,color);
                Flake(p,62,5,25,anim*.1f,color);
                break;
            }
            case Art.Collapse:
                for(int i=0;i<12;i++){
                    float a=b.Wedge(i)-Mathf.PI/12;
                    int left=b.Delay(i)-t;
                    Point end=OnFloor(Battle.Boss+Point.Dir(a)*Mathf.Min(672/Mathf.Max(.01f,Mathf.Abs(Mathf.Cos(a))),432/Mathf.Max(.01f,Mathf.Abs(Mathf.Sin(a)))));
                    Line(Battle.Boss,end,3,2,0xc88568);
                    if(left>=-9&&left<=55){
                        FaceClock(Battle.Boss,800,1-left/55f,HourField,false,a,Mathf.PI/6,2.45f);
                        Needle(Battle.Boss,b.Wedge(i),ReachFloor(Battle.Boss,Point.Dir(b.Wedge(i)),780,false)*.86f,5,5,Gold);
                    }
                }
                break;
        }
    }
    // Rendering may run faster than the 60 Hz simulation. Blend only the poses,
    // keeping exact hit tests, input sampling and tape data on their original ticks.
    public static Frame Sample(List<Frame> tape,int index,float t){
        Frame b=tape[index];
        if(t>=1||index==0)return b;
        Frame a=tape[index-1];
        b.x=Mathf.Lerp(a.x,b.x,t);b.y=Mathf.Lerp(a.y,b.y,t);
        b.lift=Mathf.Lerp(a.lift,b.lift,t);
        if(b.reload>=a.reload)b.reload=Mathf.Lerp(a.reload,b.reload,t);
        b.gait.travel=a.gait.travel+(b.gait.travel-a.gait.travel)*t;
        b.gait.cloth=a.gait.cloth+(b.gait.cloth-a.gait.cloth)*t;
        b.gait.kick=Mathf.Lerp(a.gait.kick,b.gait.kick,t);
        b.gait.elbow=Mathf.Lerp(a.gait.elbow,b.gait.elbow,t);
        b.gait.shoulder=Mathf.Lerp(a.gait.shoulder,b.gait.shoulder,t);
        b.gait.ready=Mathf.Lerp(a.gait.ready,b.gait.ready,t);
        b.bossPose.recoil=a.bossPose.recoil+(b.bossPose.recoil-a.bossPose.recoil)*t;
        b.bossPose.twist=Mathf.Lerp(a.bossPose.twist,b.bossPose.twist,t);
        b.gait.roots=a.gait.roots+(b.gait.roots-a.gait.roots)*t;
        b.gait.bank=Mathf.Lerp(a.gait.bank,b.gait.bank,t);
        b.gait.strideYaw=Mathf.Lerp(a.gait.strideYaw,b.gait.strideYaw,t);
        b.gait.cycle=Mathf.Lerp(a.gait.cycle,b.gait.cycle,t);
        b.gait.rootCycle=Mathf.Lerp(a.gait.rootCycle,b.gait.rootCycle,t);
        b.gait.heading=Mathf.Lerp(a.gait.heading,b.gait.heading,t);
        if(b.gait.landing<=a.gait.landing)b.gait.landing=Mathf.Lerp(a.gait.landing,b.gait.landing,t);
        if(!a.bossPose.vanished&&!b.bossPose.vanished){
            b.bossAt=a.bossAt+(b.bossAt-a.bossAt)*t;
            b.bossPose.lean=Mathf.Lerp(a.bossPose.lean,b.bossPose.lean,t);
            b.bossPose.bank=Mathf.Lerp(a.bossPose.bank,b.bossPose.bank,t);
            b.bossPose.height=Mathf.Lerp(a.bossPose.height,b.bossPose.height,t);
            b.bossPose.coil=Mathf.Lerp(a.bossPose.coil,b.bossPose.coil,t);
            b.bossPose.summon=Mathf.Lerp(a.bossPose.summon,b.bossPose.summon,t);
            b.bossPose.arms=Mathf.Lerp(a.bossPose.arms,b.bossPose.arms,t);
            b.bossPose.heading=Mathf.LerpAngle(a.bossPose.heading*Mathf.Rad2Deg,b.bossPose.heading*Mathf.Rad2Deg,t)*Mathf.Deg2Rad;
        }
        return b;
    }
    public static Frame Latest(Battle b,float blend){
        var tape=b.record.frames;
        if(tape.Count>0)return Sample(tape,tape.Count-1,blend);
        Frame initial=b.Body;initial.bossAt=b.core;initial.bossPose=b.pose;
        initial.gait.heading=b.aim;
        return initial;
    }
    void DrawBattle(Battle b,bool three){
        int f=b.frame;
        Frame current=Latest(b,blend);
        rootStep=current.gait.roots;rootPhase=current.gait.rootCycle;
        visualPose=b.midnight||b.Stasis?b.pose:current.bossPose;
        if(b.finishProgress<=0)foreach(Mark mark in b.marks){
            if((b.roaming&&b.midnight)||mark.blocked||mark.done&&mark.t<f-14)continue;
            Point p=mark.Center;
            bool warning=b.phase&&mark.t-f<=90;
            if(warning){
                Point x=new Point(60*mark.scale,0),y=new Point(0,64*mark.scale);
                float k=Motif(BrandField,1-(mark.t-f)/90f);
                Etch(p-x-y,p+x-y,p+x+y,p-x+y,1.65f,V(-1,-1,k),V(1,-1,k),V(1,1,k),V(-1,1,k));
            }
            Border(p,118*mark.scale,126*mark.scale,1.6f,b.phase?Pink:0x55547c);
        }
        if(b.FinalVisible&&b.finishProgress<=0)FinalCross(b);
        if(!b.roaming)foreach(Wave w in Battle.Waves)if(!b.midnight&&w.f>f&&w.f-f<=60)
            Border(b.Map(w.pos),44,44,2,0xff8957);
        bool breaking=b.finishProgress>0&&b.finishProgress<1;
        if(breaking){
            int first=triangles.Count;
            float t=b.finishProgress;
            anim+=t*220;
            visualPose.vanished=false;visualPose.exposed=false;visualPose.summon=0;
            visualPose.height*=1-FadeStep(t,0,.19f);
            visualPose.heading=Mathf.LerpAngle(visualPose.heading*Mathf.Rad2Deg,(b.pos-b.core).Angle*Mathf.Rad2Deg,FadeStep(t,0,.2f))*Mathf.Deg2Rad;
            visualPose.oriented=true;
            visualPose.coil=FadeStep(t,.04f,.31f)*.86f;
            visualPose.arms=FadeStep(t,.13f,.36f)-FadeStep(t,.42f,.56f);
            visualPose.lean=18*FadeStep(t,.05f,.17f)-38*FadeStep(t,.22f,.43f)+48*FadeStep(t,.47f,.67f);
            visualPose.bank=4*Mathf.Sin(t*77)*FadeStep(t,.19f,.45f);
            Titan(f,b.phase,false,three,b.core);
            Shatter(b.core,t,first);
            return;
        }
        if(three&&b.bossHP>0)GateEcho(b);
        if(b.bossHP>0){
            if(b.roaming&&!b.midnight&&(!b.Exposed||b.pattern==Art.Bell||b.age-b.LastImpact<=12))Warning(b);
            // Tag only the boss mesh for the free camera's sight-line cutout.
            sightOccluder=freeView;
            Point center=freeView?current.bossAt:b.core;
            Titan(f,b.phase,b.midnight,three,center);

            sightOccluder=false;
        }
        foreach(Enemy e in b.enemies){
            if(b.roaming&&e.Turret&&three){
                Tower(e.pos,e.aim,1,Mathf.Clamp01(1-e.wait/22f));
                Box(e.pos.x,e.pos.y-21,51,32f*e.hp/120,2,0,0xb57645);
                continue;
            }
            float w=e.Turret?32:e.wait>0?29:24;
            int col=e.Turret?Pink:0xff8944;
            if(e.wait>0&&!e.Turret)Line(e.pos,e.pos+Point.Dir(e.aim)*210,2,3,0xd55032);
            Box(e.pos.x,e.pos.y,24,w,w,23,col,e.aim);
            Box(e.pos.x,e.pos.y,25,w*.55f,w*.55f,1,0x371837,e.aim);
            Line(e.pos,e.pos+Point.Dir(e.aim)*(e.Turret?25:14),26,6,col);
            Box(e.pos.x,e.pos.y-21,27,32f*e.hp/(e.Turret?120:40),3,0,col);
        }
        if(three){CleanseLight(b);WardenSparks(b);}
        // Draw the solid player first so a low-alpha copy inside the cloak
        // never cuts holes in the back of the player through the depth buffer.
        slot=6;
        bool casting=b.greenWait>Battle.GreenDelay-7&&LastShot(6).green;
        if(casting){current.tracking=true;current.fire=true;}
        Actor(current.Pos,casting?b.greenAngle:b.aim,b.inv%8>3||b.Dodging?White:Cyan,false,b.Dodging,current,three);
        if(three&&b.frame==0)Arrival(b);

        foreach(Echo e in b.echoes){
            if(b.frame==0&&b.formation>=0)continue;
            slot=b.echoes.IndexOf(e);
            if(three&&b.roaming&&e.fadedAt>=0){
                Farewell(e,Mathf.Max(.01f,f-e.fadedAt+blend));
                if(e.tape.effect==6)Ring(e.body.Pos,b.GuardianRange(e),1.8f,1,0x448fa5,48);
                continue;
            }
            if(e.ended)continue;
            Frame echo=e.body;
            if(e.saved==0&&f>0&&f<=e.tape.frames.Count)echo=Sample(e.tape.frames,f-1,blend);
            if(e.saved>0)echo.gait=new Gait{heading=e.body.aim};
            if(b.roaming){echo.tracking=true;echo.fire=e.body.fire;}
            Point p=echo.Pos;
            // The same silhouette eases onto the tape. Never spawn a second
            // model at the origin or mutate the recorded aim / hit positions.
            if(three&&f>0&&b.formation>=1&&b.frame<25){
                float a=FadeStep(b.frame-1+blend,0,24);
                p+=ArrivalOffset(b,slot,p);
                echo.x=p.x;echo.y=p.y;
                echo.gait.travel*=a;echo.gait.bank*=a;echo.gait.strideYaw*=a;
            }
            if(three)EchoAura(e,p);
            float visible=three&&!e.fallen&&e.cleansing==0?FadeStep((p-b.pos).Length,3,16):1;
            if(visible<.005f)continue;
            int col=e.fallen?Scarlet:e.saved>0?Gold:e.jam>0?Violet:e.bound?Cyan:0x77b3f8;
            if(e.fallen){echo.reload=0;echo.tracking=true;echo.fire=e.nextAttack-e.fallenAge==Battle.FPS/3;}
            if(e.bound)Line(b.pos,p,8,2,Cyan);
            if(e.saved==0){
                for(int k=f;k<Math.Min(e.tape.frames.Count,f+90);k+=6){
                    Frame future=e.tape.frames[k];Box(future.x,future.y,3,2,2,0,col);
                }
                if(e.tape.reason=="death"&&e.tape.frames.Count-f<=180&&e.tape.frames.Count>=b.rules.rescueMinTime*60)
                    Border(e.tape.frames[e.tape.frames.Count-1].Pos,38,38,3,Gold);
            }
            sightOccluder=freeView;
            echoAlpha=visible;
            recovery=e.fallen?0:e.cleansing>0?Mathf.Clamp01(1-(e.cleansing+1-blend)/Echo.CleanseTicks):1;
            float look=e.fallen?(b.pos-p).Angle:!b.roaming&&e.saved>0?(b.core-p).Angle:e.body.aim;
            if(three&&b.formation>=1&&f<25&&!echo.fire)look=Mathf.LerpAngle(b.formationHeading*Mathf.Rad2Deg,look*Mathf.Rad2Deg,FadeStep(f-1+blend,0,24))*Mathf.Deg2Rad;
            Actor(p,look,col,true,e.bound||e.body.dash,echo,three);
            sightOccluder=false;echoAlpha=recovery=1;
            if(e.jam>0)for(int k=0;k<3;k++)Box(p.x+Mathf.Sin(k+f)*6,p.y+5*k-5,24+(three?e.body.lift:0),25,2,0,Pink);
        }
        slot=6;
        if(three){HitSparks(b,current);GunEffects(b);}
        foreach(Shot s in b.shots){
            if(s.green&&three){GreenBullet(s);continue;}
            if(s.owner==-3){
                Line(s.pos,s.pos-s.v*4,s.bore+s.lift,5,Scarlet);
                Place(s.pos,s.bore+s.lift,0);
                Orb(Vector3.zero,6,6,Scarlet,7);Orb(V(0,3,0),3,3,0xffdfce,5);
                continue;
            }
            if(three){
                if(s.owner>=0)Tracer(s.pos-s.v*(1-blend),s.v.Angle,(s.bore>0?s.bore:32*Battle.PilgrimScale)+s.lift,s.owner==6);
                else EnemyRound(s,b.FrozenShot(s));
                continue;
            }
            if(b.FrozenShot(s)){
                float y=(s.bore>0?s.bore:21)+(three?s.lift:0);
                int stopped=s.owner>=0?Cyan:s.owner==-2?Pink:0xff9e62;
                float size=s.owner>=0?6:11;
                Box(s.pos.x,s.pos.y,y,size,size,size,stopped);
                Border(s.pos,size+5,size+5,y+1,White);
                Point to=b.pattern==Art.Reverse?b.core-s.pos:s.v;
                Line(s.pos,s.pos+Point.Dir(to.Angle)*32,y-7,2,stopped);
            }else if(s.owner>=0)Line(s.pos,s.pos-s.v,three?(s.bore>0?s.bore:32*Battle.PilgrimScale)+s.lift:16,s.owner==6?3:2,s.owner==6?0xffdc84:0x98dfff);
            else{
                int col=s.returning?0xff7652:s.owner==-2?Pink:s.v.Length>2.7f?Violet:0xff964c;
                float h=three&&s.owner==-2?26:20;
                Box(s.pos.x,s.pos.y,h,11,11,10,col,f*.04f);
                Box(s.pos.x,s.pos.y,h+1,5,5,1,White);
            }
        }
    }
    void Replay(List<Record> past,int f,bool three,Battle b){
        List<Frame> last=past[past.Count-1].frames;
        Frame current=last[Math.Min(f,last.Count-1)];
        visualPose=current.bossPose;replayTarget=current.Pos;replayForm=Mathf.Clamp(current.appearance,1,3);
        rootStep=current.gait.roots;rootPhase=current.gait.rootCycle;
        Point center=b.roaming?current.bossAt:Battle.Boss;
        Titan(f,false,false,three,center);
        for(int i=0;i<past.Count;i++){
            List<Frame> tape=past[i].frames;
            int col=Palette[i];
            for(int j=4;j<=f&&j<tape.Count;j+=4)Line(tape[j-4].Pos,tape[j].Pos,2+i*.2f,2,col);
            if(f>=tape.Count)continue;
            // For the most recent battle, show the headings actually fired by its echoes.
            List<EchoShot> shots=b.roaming&&i<b.echoes.Count&&past[i]==b.echoes[i].tape?b.echoes[i].playback:null;
            slot=i;Frame actor=tape[f];
            if(shots!=null&&f<shots.Count){actor.aim=shots[f].aim;actor.gait.heading=actor.aim;actor.fire=shots[f].fire;}
            Actor(actor.Pos,actor.aim,col,three&&i<past.Count-1,actor.dash,actor,three);
            for(int k=Math.Max(0,f-50);k<=f;k++){
                bool live=shots!=null&&k<shots.Count;
                if(!(live?shots[k].fire:tape[k].fire))continue;
                float heading=live?shots[k].aim:tape[k].aim;
                Discharge muzzle=Battle.Muzzle(tape[k],heading);
                Point q=(three?muzzle.tip:tape[k].Pos)+Point.Dir(heading)*((f-k)*(b.roaming?Battle.RoundSpeed:10));
                if(Math.Abs(q.x-480)<448*b.Scale&&Math.Abs(q.y-320)<288*b.Scale){
                    if(three)Tracer(q,heading,muzzle.height-Mathf.Min(tape[k].lift,4*(f-k)),i==past.Count-1);
                    else Box(q.x,q.y,16,5,5,5,col);
                }
            }
        }
    }
    public void Build(Battle game,bool three,int time,List<Record> replay,bool follow=false,float fraction=1){
        wakes.Clear();vertices.Clear();colors.Clear();triangles.Clear();uvs.Clear();
        slot=6;sceneGame=game;isReplay=replay!=null;freeView=follow&&!isReplay;
        blend=freeView?Mathf.Clamp01(fraction):1;
        anim=time-1+blend;
        rootStep=new Point();rootPhase=0;visualPose=default(BossPose);
        Room(time,game!=null&&game.phase,three,follow,game==null?1:game.Scale);
        if(three&&game!=null&&game.roaming&&!game.InCut&&game.finishProgress<=0)Obstacles(game);
        if(replay!=null)Replay(replay,time,three,game);
        else if(game!=null&&game.InCut&&three)Transformation(game);
        else if(game!=null)DrawBattle(game,three);
        else{
            Titan(time,true,false,three,Battle.Boss);
            if(three)Pilgrim(new Point(490,514),-1.65f,Cyan,false,false,new Frame());
            else for(int i=-2;i<=2;i++){
                Actor(new Point(480+60*i,510+12*Math.Abs(i)),(float)(-Math.PI/2-i*.25),i==0?Cyan:0x76a8fe,i!=0,false);
            }
            if(!three)for(int i=0;i<36;i++){
                Point q=Battle.Boss+Point.Dir(i*Math.PI/18+time*.004)*(118+i%2*25);
                Box(q.x,q.y,20,8,8,8,i%2==0?Pink:Violet,time*.02f);
            }
        }
        DrawWakes();
        // Draw the translucent vapour after the depth-writing actors.
        if(three&&game!=null&&game.frame==0&&game.formation>=0)Arrival(game,true);
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0,true);
    }
}
}

