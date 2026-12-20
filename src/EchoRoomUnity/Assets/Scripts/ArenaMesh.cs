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
    void Titan(int f,bool phase,bool midnight,Point weak,bool three,Point center){
        if(three){Warden(center,weak,midnight,phase);return;}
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
        float w=midnight?78:24;
        Box(weak.x,weak.y,h+8,w,w,8,Gold);
        Box(weak.x,weak.y,h+9,w*.55f,w*.55f,1,0xfffadd);
    }
    void Actor(Point p,float aim,int col,bool ghost,bool dash,Frame pose=default(Frame),bool three=false){
        if(three){Pilgrim(p,aim,col,ghost,dash,pose);return;}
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
    void Arc(Point c,float radius,float a,float span,float h,int color,bool fill){
        int count=Mathf.Max(12,Mathf.CeilToInt(span*radius/12));
        Point Edge(float angle){
            Point d=Point.Dir(angle);
            float r=radius;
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
    void Zone(Point c,float radius,int ticks,int tint){
        if(ticks< -12)return;
        Arc(c,radius,0,2*Mathf.PI,2.25f,ticks<=0?0xd63755:0x632442,true);
        Arc(c,radius,0,2*Mathf.PI,2.6f,ticks<=12?White:tint,false);
        if(ticks>0){
            Arc(c,radius*(1-Mathf.Clamp01(ticks/90f)),0,2*Mathf.PI,2.8f,tint,false);
            for(int i=0;i<4;i++){
                Point d=Point.Dir(i*Mathf.PI/2);
                Line(c+d*10,c+d*27,3,3,Gold);
            }
        }else{
            for(int i=0;i<16;i++){
                Point q=OnFloor(c+Point.Dir(i*Mathf.PI/8)*radius);
                float h=(13+ticks)*(i%2==0?5:3);
                Box(q.x,q.y,h,6,6,h,Gold);
            }
        }
    }
    void Warning(Battle b){
        Point c=b.core,p=b.anchor;
        int t=b.age,wait=b.beat-t;
        int warn=wait<=12?Gold:0xff7255;
        if(b.pattern==Art.None)return;
        TraceMotion(b);
        if(wait>0)Arc(c,79,-Mathf.PI/2,Mathf.PI*2*t/b.beat,4,Gold,false);
        switch(b.pattern){
            case Art.Hand:
                Zone(p,Battle.HandRadius,wait,warn);
                if(wait>0){
                    Line(c,p,4,3,Gold);
                    // The last tick closes at twelve. Keep the sight line to the vault clear.
                    float elapsed=t/(float)b.beat;
                    for(int j=0;j<12;j++){
                        Point mark=Point.Dir(b.Wedge(j));
                        Line(p+mark*(j%3==0?83:94),p+mark*109,4,j%3==0?4:2,j<elapsed*12?Gold:0xc67265);
                    }
                    Point hand=Point.Dir(Tau*elapsed-Mathf.PI/2);
                    Line(p-hand*17,p+hand*93,5,3,wait<=12?White:Gold);
                }
                break;
            case Art.Past:
                Zone(p,108,wait,warn);
                if(wait>0)Box(p.x,p.y,26,22,22,22,Violet);
                break;
            case Art.Feint:
                if(t<b.beat+28)Zone(c,155,wait,warn);
                else Zone(b.FeintCenter,256,wait+59,Gold);
                break;
            case Art.Sweep:{
                int pass=Mathf.Clamp((t-b.beat+15)/48,0,b.Passes-1);
                bool active=t>=b.beat+pass*48&&t<=b.beat+pass*48+32;
                Arc(c,Battle.SweepReach,b.facing-1.8f,3.6f,2.3f,0x632442,true);
                Arc(c,Battle.SweepReach,b.facing-1.8f,3.6f,2.6f,0xff9268,false);
                for(int j=-1;j<=1;j+=2)Line(c,OnFloor(c+Point.Dir(b.facing+j*1.8f)*Battle.SweepReach),2.7f,2,0xff9268);
                float a=b.Blade(pass);
                Point end=OnFloor(c+Point.Dir(a)*Battle.SweepReach),mid=(end+c)*.5f;
                Box(mid.x,mid.y,20,(end-c).Length,active?17:9,10,active?Gold:Pink,a);
                Line(c,end,21,3,White);
                Box(end.x,end.y,26,17,17,20,Gold,a);
                break;
            }
            case Art.Rift:
                for(int i=0;i<5;i++){
                    int left=b.Delay(i)-t;
                    if(left< -10)continue;
                    float line=b.Lane(i);
                    if(b.Vertical?(line< -192||line>1152):(line< -112||line>752))continue;
                    float x=b.Vertical?line:480,y=b.Vertical?320:line;
                    float a=b.Vertical?Mathf.PI/2:0,len=b.Vertical?864:1344;
                    Box(x,y,2.5f,len,Battle.RiftWidth,0,left<=0?0xe83d68:0x662441,a);
                    Box(x,y,left<=0?42+left*3:3,len,left<=0?10:left<=18?7:2,left<=0?40+left*3:0,left<=18?Gold:Pink,a);
                }
                break;
            case Art.Bell:
                if(wait>0){
                    for(int j=0;j<3;j++)Arc(c,84+(wait+j*15)%45*3,0,Mathf.PI*2,4,Gold,false);
                }else{
                    float radius=b.WaveRadius;
                    for(int j=-1;j<=1;j++){
                        float r=radius+j*10;
                        if(r<0)continue;
                        Point a=c+new Point(r,0);
                        int n=Mathf.Max(64,Mathf.CeilToInt(r*.44f));
                        for(int i=1;i<=n;i++){
                            Point q=c+Point.Dir(i*2*Math.PI/n)*r;
                            if((q-OnFloor(q)).Length<1)Line(a,q,j==0?16:4,j==0?9:4,j==0?White:Gold);
                            a=q;
                        }
                    }
                }
                break;
            case Art.Hunt:{
                Echo e=b.echoes[b.hunt];if(e.ended||e.saved>0)break;
                int color=e.bound?Cyan:Pink;
                Ring(p,32,4,4,color);
                Line(c,p,14,t>=b.beat&&(t-b.beat)%30<7?11:2,color);
                Box(p.x,p.y,76,8,8,33,color);
                break;
            }
            case Art.Collapse:
                for(int i=0;i<12;i++){
                    float a=b.Wedge(i)-Mathf.PI/12;
                    int left=b.Delay(i)-t;
                    Point end=OnFloor(Battle.Boss+Point.Dir(a)*Mathf.Min(672/Mathf.Max(.01f,Mathf.Abs(Mathf.Cos(a))),432/Mathf.Max(.01f,Mathf.Abs(Mathf.Sin(a)))));
                    Line(Battle.Boss,end,3,2,0xc88568);
                    if(left>=-9&&left<=55){
                        Arc(Battle.Boss,900,a,Mathf.PI/6,2.45f,left<=0?0xffbc55:left<=15?0xbe345f:0x692951,true);
                        Point q=Battle.Boss+Point.Dir(b.Wedge(i))*190;
                        Box(q.x,q.y,5,95,7,1,Gold,b.Wedge(i));
                    }
                }
                break;
        }
    }
    void DrawBattle(Battle b,bool three){
        int f=b.frame;
        foreach(Mark mark in b.marks){
            if((b.roaming&&b.midnight)||mark.blocked||mark.done&&mark.t<f-14)continue;
            Point p=mark.Center;
            bool warning=b.phase&&mark.t-f<=90;
            if(warning)Box(p.x,p.y,1.2f,118*mark.scale,126*mark.scale,0,mark.done?Pink:f%16<8?0x902455:0x651f43);
            Border(p,118*mark.scale,126*mark.scale,1.6f,b.phase?Pink:0x55547c);
        }
        foreach(Wave w in Battle.Waves)if(!b.midnight&&w.f>f&&w.f-f<=60)
            Border(b.Map(w.pos),44,44,2,0xff8957);
        if(b.bossHP>0){
            if(b.roaming&&!b.midnight)Warning(b);
            // Tag only the boss mesh for the free camera's sight-line cutout.
            sightOccluder=freeView;
            Titan(f,b.phase,b.midnight,b.weak,three,b.core);
            sightOccluder=false;
        }
        foreach(Enemy e in b.enemies){
            float w=e.Turret?32:e.wait>0?29:24;
            int col=e.Turret?Pink:0xff8944;
            if(e.wait>0&&!e.Turret)Line(e.pos,e.pos+Point.Dir(e.aim)*210,2,3,0xd55032);
            Box(e.pos.x,e.pos.y,24,w,w,23,col,e.aim);
            Box(e.pos.x,e.pos.y,25,w*.55f,w*.55f,1,0x371837,e.aim);
            Line(e.pos,e.pos+Point.Dir(e.aim)*(e.Turret?25:14),26,6,col);
            Box(e.pos.x,e.pos.y-21,27,32f*e.hp/(e.Turret?120:40),3,0,col);
        }
        if(b.echoes.Count>0)Ring(b.pos,b.radius,2,1.2f,0x3676a5);
        foreach(Echo e in b.echoes){
            if(e.ended)continue;
            Point p=e.body.Pos;
            if(three&&(p-b.pos).Length<13)continue;
            int col=e.saved>0?Gold:e.jam>0?Violet:e.bound?Cyan:0x77b3f8;
            if(e.bound)Line(b.pos,p,8,2,Cyan);
            if(e.saved==0){
                for(int k=f;k<Math.Min(e.tape.frames.Count,f+90);k+=6){
                    Frame future=e.tape.frames[k];Box(future.x,future.y,3,2,2,0,col);
                }
                if(e.tape.reason=="death"&&e.tape.frames.Count-f<=180&&e.tape.frames.Count>=b.rules.rescueMinTime*60)
                    Border(e.tape.frames[e.tape.frames.Count-1].Pos,38,38,3,Gold);
            }
            Actor(p,e.saved>0||e.body.tracking?(b.core-p).Angle:e.body.aim,col,true,e.bound||e.body.dash,e.body,three);
            if(e.jam>0)for(int k=0;k<3;k++)Box(p.x+Mathf.Sin(k+f)*6,p.y+5*k-5,24+(three?e.body.lift:0),25,2,0,Pink);
        }
        Frame current=b.record.frames.Count>0?b.record.frames[b.record.frames.Count-1]:b.Body;
        Actor(b.pos,b.aim,b.inv%8>3||b.Dodging?White:Cyan,false,b.Dodging,current,three);
        foreach(Shot s in b.shots){
            if(b.FrozenShot(s)){
                float y=21+(three?s.lift:0);
                int stopped=s.owner>=0?Cyan:s.owner==-2?Pink:0xff9e62;
                float size=s.owner>=0?6:11;
                Box(s.pos.x,s.pos.y,y,size,size,size,stopped);
                Border(s.pos,size+5,size+5,y+1,White);
                Point to=b.pattern==Art.Reverse?b.core-s.pos:s.v;
                Line(s.pos,s.pos+Point.Dir(to.Angle)*32,y-7,2,stopped);
            }else if(s.owner>=0)Line(s.pos,s.pos-s.v,16+(three?s.lift:0),s.owner==6?5:3,s.owner==6?Cyan:0x98bafe);
            else{
                int col=s.returning?0xff7652:s.owner==-2?Pink:s.v.Length>2.7f?Violet:0xff964c;
                float h=three&&s.owner==-2?26:20;
                if(three){
                    Place(s.pos,h-5,f*.052f);
                    Orb(Vector3.zero,5.7f,7,col,6);
                    Orb(V(0,4,0),2.6f,3.5f,0xfff3c8,5);
                    Line(s.pos,s.pos-s.v*2.8f,h-5,3,col);
                }else{
                    Box(s.pos.x,s.pos.y,h,11,11,10,col,f*.04f);
                    Box(s.pos.x,s.pos.y,h+1,5,5,1,White);
                }
                if(three&&s.owner==-2)Box(s.pos.x,s.pos.y,54,3,3,28,Pink);
            }
        }
    }
    void Replay(List<Record> past,int f,bool three,Battle b){
        List<Frame> last=past[past.Count-1].frames;
        Frame current=last[Math.Min(f,last.Count-1)];
        replayPose=current.bossPose;replayTarget=current.Pos;
        if(f>0&&f<last.Count)rootStep=current.bossAt-last[f-1].bossAt;
        Point center=b.roaming?current.bossAt:Battle.Boss;
        Titan(f,false,false,center+Point.Dir(f*Math.PI/360+Math.PI/2)*49,three,center);
        for(int i=0;i<past.Count;i++){
            List<Frame> tape=past[i].frames;
            int col=Palette[i];
            for(int j=4;j<=f&&j<tape.Count;j+=4)Line(tape[j-4].Pos,tape[j].Pos,2+i*.2f,2,col);
            if(f>=tape.Count)continue;
            Actor(tape[f].Pos,tape[f].tracking?(center-tape[f].Pos).Angle:tape[f].aim,col,false,tape[f].dash,tape[f],three);
            for(int k=Math.Max(0,f-50);k<=f;k++)if(tape[k].fire){
                float heading=tape[k].tracking?(last[Math.Min(k,last.Count-1)].bossAt-tape[k].Pos).Angle:tape[k].aim;
                Point q=tape[k].Pos+Point.Dir(heading)*((f-k)*10);
                if(Math.Abs(q.x-480)<448*b.Scale&&Math.Abs(q.y-320)<288*b.Scale)Box(q.x,q.y,16+(three?Mathf.Max(0,tape[k].lift-4*(f-k)):0),5,5,5,col);
            }
        }
    }
    public void Build(Battle game,bool three,int time,List<Record> replay,bool follow=false){
        vertices.Clear();colors.Clear();triangles.Clear();uvs.Clear();
        sceneGame=game;anim=time;isReplay=replay!=null;freeView=follow&&!isReplay;
        rootStep=new Point();
        if(!isReplay && game!=null && game.record.frames.Count>=2)
            rootStep=game.core-game.record.frames[game.record.frames.Count-2].bossAt;
        Room(time,game!=null&&game.phase,three,follow,game==null?1:game.Scale);
        if(replay!=null)Replay(replay,time,three,game);
        else if(game!=null)DrawBattle(game,three);
        else{
            Titan(time,true,false,Battle.Boss+Point.Dir(time*.012)*49,three,Battle.Boss);
            if(three)Pilgrim(new Point(490,514),-1.65f,Cyan,false,false,new Frame());
            else for(int i=-2;i<=2;i++){
                Actor(new Point(480+60*i,510+12*Math.Abs(i)),(float)(-Math.PI/2-i*.25),i==0?Cyan:0x76a8fe,i!=0,false);
            }
            if(!three)for(int i=0;i<36;i++){
                Point q=Battle.Boss+Point.Dir(i*Math.PI/18+time*.004)*(118+i%2*25);
                Box(q.x,q.y,20,8,8,8,i%2==0?Pink:Violet,time*.02f);
            }
        }
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0,true);
    }
}
}

