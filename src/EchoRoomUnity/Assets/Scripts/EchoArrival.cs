using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    // These outlines belong only to the pre-fight scene. They never overwrite a
    // recorded sample or supply positions to the combat simulation.
    Point ArrivalOffset(Battle b,int index,Point recorded){
        if(b.formation<1||b.frame>=25||index<0||index>=b.echoes.Count||isReplay)return new Point();
        return (WingEnd(b,index)-recorded)*(1-FadeStep(b.frame-1+blend,0,24));
    }
    Point WingEnd(Battle b,int index){
        Point front=Point.Dir(b.formationHeading),right=new Point(-front.y,front.x);
        Point wing=Wing(index,b.echoes.Count);
        return Battle.Spawn+right*wing.x+front*wing.y;
    }
    static Point Wing(int index,int count){
        int row=index/2;
        float sign=index%2==0?1:-1;
        return new Point(sign*(29+row*21),5+row*20+(count==1?2:0));
    }
    void Vapour(Point p,Point right,float h,float radius,float alpha,float seed){
        if(alpha<.01f)return;
        float k=Motif(23,alpha);
        h+=Mathf.Sin(seed*3.7f+anim*.04f)*1.9f;
        Point edge=right*radius;
        model=Matrix4x4.identity;
        Quad(World(p-edge,h-radius),World(p+edge,h-radius),World(p+edge,h+radius),World(p-edge,h+radius),
            White,1,V(-1,-1,k),V(1,-1,k),V(1,1,k),V(-1,1,k));
    }
    void Arrival(Battle b,bool mist=false){
        float t=b.formation;
        if(t<0||t>=2||b.echoes.Count==0||isReplay)return;
        float savedTime=anim;
        anim=Mathf.Min(t,1)*90+Mathf.Max(0,t-1)*25;
        Point front=Point.Dir(b.frame>0?b.formationHeading:b.aim),right=new Point(-front.y,front.x);
        for(int j=b.echoes.Count-1;j>=0;j--){
            slot=j;
            float u=t-.083f*(j/2);
            if(u<=0)continue;
            float path=FadeStep(u,0,.81f);
            Point wing=Wing(j,b.echoes.Count);
            float sign=Mathf.Sign(wing.x);
            Point lane=right*wing.x+front*wing.y;
            Point start=Battle.Spawn;
            Point end=start+lane*path+front*(4*Mathf.Sin(path*Mathf.PI)+5*FadeStep(u,0,.13f)*(1-path));
            // At the first sliver of separation the entire hood, robe and feet
            // already exist inside the hero. No threshold or vertical reveal.
            float opacity=FadeStep(u,0,.21f);
            // A low rolling plume connects the two silhouettes. The upper
            // wisps peel away as the hood and shoulders become visible.
            if(mist){
                for(int k=0;k<16;k++){
                    float v=k/15f;
                    float speed=Mathf.Repeat(.612f*k+anim*.013f+.13f*j,1);
                    float density=FadeStep(u,.01f,.21f)*(1-FadeStep(u,.40f+.33f*v,1.05f))*(1-speed*.71f);
                    Point q=start+(end-start)*v+right*(3.2f*Mathf.Sin(k*1.87f+anim*.048f));
                    q+=front*(Mathf.Cos(k*3.4f+anim*.04f)*3);
                    float y=4+speed*(25+v*6);
                    Vapour(q,right,y,4+4*v+speed*5,density*.49f,k);
                }
                continue;
            }
            float stride=Mathf.Sin(path*Mathf.PI);
            Frame shade=new Frame(end,front.Angle,false,false);
            shade.gait=new Gait{heading=shade.aim,travel=right*(sign*stride*1.4f),cloth=right*(sign*stride*3),
                cycle=path*(1+j/2*.25f),strideYaw=sign*stride*13,bank=sign*stride*3};
            echoAlpha=opacity;
            drift=right*(-sign*Mathf.Min(path*Mathf.Abs(wing.x)*.46f,7*stride+1.4f));
            Actor(end,shade.aim,Gold,true,false,shade,true);
            drift=new Point();echoAlpha=1;
        }
        anim=savedTime;slot=6;
    }
}
}
