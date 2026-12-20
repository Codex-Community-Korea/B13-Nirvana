using System;

namespace EchoRoom {
public struct Cover {
    public Point center;
    public float radius;
    public bool tree;
    public Cover(float x,float y,bool oak){
        center=new Point(x,y);tree=oak;radius=oak?32:42;
    }
    public bool Blocks(Point origin,Point point){
        Point ray=point-origin,delta=center-origin;
        float length2=ray.x*ray.x+ray.y*ray.y;
        if(length2<.01f)return false;
        float t=(delta.x*ray.x+delta.y*ray.y)/length2;
        if(t<=0||t>=1)return false;
        return (delta-ray*t).Length<=radius;
    }
}
public partial class Battle {
    public static readonly Cover[] Covers={
        new Cover(306,106,true),new Cover(654,106,false),
        new Cover(306,534,false),new Cover(654,534,true),
        new Cover(62,320,true),new Cover(898,320,false)
    };
    // Tests the swept segment, including the end point. A short ray that ends
    // inside a trunk must not be able to emerge on the next simulation tick.
    public static bool Obstructed(Point a,Point b){
        Point d=b-a;
        float length2=d.x*d.x+d.y*d.y;
        foreach(Cover c in Covers){
            Point v=c.center-a;
            float t=length2<.0001f?0:Math.Max(0,Math.Min(1,(d.x*v.x+d.y*v.y)/length2));
            Point r=v-d*t;
            if(r.x*r.x+r.y*r.y<=c.radius*c.radius)return true;
        }
        return false;
    }
    public static float ClearReach(Point origin,Point unit,float range){
        foreach(Cover c in Covers){
            Point v=c.center-origin;
            float along=v.x*unit.x+v.y*unit.y,side=v.x*unit.y-v.y*unit.x;
            float h=c.radius*c.radius-side*side;
            if(h<0)continue;
            float half=(float)Math.Sqrt(h);
            if(along+half>=0)range=Math.Min(range,Math.Max(0,along-half));
        }
        return range;
    }
    public bool Sheltered {get{return Obstructed(core,pos);}}
    public bool InCover {
        get{
            switch(pattern){
                case Art.Bell:return Obstructed(landing,pos);
                case Art.Hand:case Art.Past:return Obstructed(anchor,pos);
                case Art.Feint:return Obstructed(age<beat+28?core:FeintCenter,pos);
                case Art.Sweep:case Art.Ram:case Art.Erase:return Sheltered;
                default:return false;
            }
        }
    }
    public static Point OutsideCover(Point p,float clearance){
        foreach(Cover obstacle in Covers){
            Point d=p-obstacle.center;
            if(d.Length<obstacle.radius+clearance)
                p=obstacle.center+Point.Dir(d.Angle)*(obstacle.radius+clearance);
        }
        return p;
    }
    public static int RequiredStage(Art art){
        return art==Art.Erase?3:IsRitual(art)||art==Art.Hunt?2:1;
    }
    void Erase(){
        if(age!=beat||Stage<3)return;
        Play("erase");
        if(Sheltered||Dodging||grace>0||rules.invincible){
            Say(Sheltered?"엄폐 성공":Dodging?"시간 말소 회피":"무적 모드");
            Play("restore");return;
        }
        // This attack bypasses health, damage scaling and hit recovery.
        Recoil(pos-core,hp);
        cause=ArtNames[(int)pattern];lastHit=hp;hp=0;hitUntil=frame+48;Play("hurt");
    }
}
}

