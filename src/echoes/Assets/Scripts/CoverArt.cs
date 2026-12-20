using UnityEngine;

namespace EchoRoom {
public sealed partial class ArenaMesh {
    // Build separate rings for the worn edges of each basalt boulder.
    void Boulder(Vector3 center,float r,float height,int seed){
        const int n=11;
        for(int row=0;row<5;row++){
            float h=row==0?-4:height*(row==1?.18f:row==2?.68f:row==3?.93f:1);
            float width=r*(row==0?.93f:row==1?1:row==2?.89f:row==3?.61f:0);
            int k=vertices.Count;
            for(int i=0;i<n;i++){
                float a=i*Tau/n+seed;
                float noise=Mathf.Sin(a*3+seed)+.48f*Mathf.Sin(a*5);
                Vector3 p=center+Polar(width*(1+.095f*noise),h+noise*width*.14f,a);
                p.x+=h*.08f;
                float light=.41f+.11f*row+.13f*Mathf.Cos(a-.6f)+.065f*noise;
                Vertex(p,Shade(row>=3?0x9c7760:0x826561,light),V(0,0,8));
            }
            if(row>0)JoinRing(k-n,n);
        }
    }
    void DeadTree(float r){
        Vector3 split=V(-6,87,2),neck=V(9,149,6);
        Rod(Vector3.down*4,split,r,r*.62f,0x543733,12);
        Rod(split,neck,r*.63f,13,0x614037,10);
        Rod(neck,V(-4,204,-7),13,2,0x4e3332,8);
        for(int j=0;j<7;j++){
            float a=j*Tau/7;
            Rod(Polar(11,31,a),Polar(r*1.45f,1,a+.21f),11,1,0x684438,7);
            Vector3 branch=Vector3.Lerp(split,neck,j/7f);
            Vector3 fork=branch+Polar(41,18+j*2,a);
            Rod(branch,fork,9,4,0x573634);
            Rod(fork,fork+Polar(21,39,a+.55f),4.5f,.4f,0x432932,6);
            Rod(fork,fork+Polar(32,24,a-.55f),3,.3f,0x5d3932,5);
            if(j%2==0)Bell(fork,3.4f,16);
        }
        Rod(V(-3,42,1),V(-3,46,1),27,27,Brass,14);
        Rod(V(-3,51,1),V(-3,53,1),26,26,Trim,14);
    }
    void Obstacles(Battle b){
        bool warning=b!=null&&b.pattern==Art.Erase&&b.age<=b.beat&&!isReplay;
        sightOccluder=freeView;
        layer=8;
        int i=0;
        foreach(Cover cover in Battle.Covers){
            Place(cover.center,0,i*1.77f);
            float r=cover.radius;
            if(cover.tree)DeadTree(r);
            else{
                Boulder(Vector3.zero,r,74,i+2);
                Boulder(V(-24,0,-12),r*.58f,44,i+1);
                Boulder(V(19,0,21),r*.47f,34,i+5);
                for(int k=0;k<3;k++)Rod(V(-9+k*7,75,-5),V(-8+k*7,78,-5),2,1.3f,Trim,5);
            }
            for(int k=0;k<6;k++)Boulder(Polar(r+5,0,k*2.4f),4+k%4,5+k%3,k+i);
            Ring(cover.center,r,1.7f,1.5f,warning?Cyan:Brass,32);
            i++;
        }
        layer=0;
        sightOccluder=false;
        if(warning)EraseWarning(b);
    }
    static Point Rim(Point start,Point dir){
        float x=Mathf.Abs(dir.x)<.0001f?3000:((dir.x>0?1152:-192)-start.x)/dir.x;
        float y=Mathf.Abs(dir.y)<.0001f?3000:((dir.y>0?752:-112)-start.y)/dir.y;
        return start+dir*Mathf.Min(x,y);
    }
    void EraseWarning(Battle b){
        float progress=b.age/(float)b.beat;
        FaceClock(b.core,1670,progress,EclipseField,false,0,Tau,1.85f);
        // The two tangents to the same collision circle delimit its shelter.
        foreach(Cover cover in Battle.Covers){
            Point delta=cover.center-b.core;
            float a=delta.Angle,half=Mathf.Asin(Mathf.Clamp01(cover.radius/delta.Length));
            float tangent=Mathf.Sqrt(Mathf.Max(0,delta.Length*delta.Length-cover.radius*cover.radius));
            Point previous=default(Point),near=default(Point);
            for(int j=0;j<=32;j++){
                Point d=Point.Dir(a-half+2*half*j/32);
                Point start=b.core+d*tangent,end=Rim(b.core,d);
                if(j!=0){
                    corners[0]=World(near,2.55f);corners[1]=World(start,2.55f);
                    corners[2]=World(end,2.55f);corners[3]=World(previous,2.55f);
                    Face(0,1,2,3,0x12625b,1);
                }
                if(j==0||j==32)Line(start,end,3.1f,3,Cyan);
                previous=end;near=start;
            }
        }
        Ring(b.pos,24,4,3,b.Sheltered?Cyan:Scarlet,32);
        Ring(b.core,62*Battle.WardenScale+160*(1-progress),6,4,Scarlet);
        Place(b.core,0,0);
        model=model*Matrix4x4.Scale(Vector3.one*Battle.WardenScale);
        Orb(V(0,152,0),9+progress*23,9+progress*23,Scarlet,16);
        Orb(V(0,152,0),10,10,White,12);
        for(int j=0;j<12;j++){
            float a=Tau*j/12+anim*.025f;
            Rod(Polar(35,152,a),Polar(50,152,a),1,.35f,Gold,5);
        }
    }
}
}

