using System;

namespace EchoRoom {
public struct WardenHit {
    public Point outward,center;
    public Point Contact {get{return center+outward*(25*Battle.WardenScale);}}
    public float height,force;
    public int at;
    public bool critical,linked;
}
public partial class Battle {
    // Visual scale about the foot pivot. Combat distances stay in arena units.
    public const float WardenScale=1.3f;
    // Bound the number of simultaneous bursts even with six rapid-fire tapes.
    public readonly WardenHit[] impacts=new WardenHit[12];
    int impactCursor,lastClang=-10;
    Point recoil,impulse;
    float twist,spin;
    static Point LimitMotion(Point v,float max){
        float length=v.Length;
        return length>max?v*(max/length):v;
    }
    void RecordBossHit(Shot s,bool linked){
        if(!roaming)return;
        Point ray=s.v.Length>.001f?Point.Dir(s.v.Angle):Point.Dir((core-s.pos).Angle);
        Point radial=s.pos-core;
        Point outward=Point.Dir((radial-ray*25).Angle);
        bool critical=Exposed||midnight;
        float energy=(s.owner==6?1f:.54f)*(Exposed?1.65f:midnight?1.2f:1f)*(linked?1.22f:1f);
        float offCenter=(ray.y*radial.x-ray.x*radial.y)/50;
        float turn=Math.Abs(offCenter)<.11f?(impactCursor%2==0?.24f:-.24f):offCenter;
        impulse=LimitMotion(impulse+ray*(.215f*energy),.52f);
        spin=Math.Max(-.48f,Math.Min(.48f,spin+turn*.4f*energy));
        impacts[impactCursor++%impacts.Length]=new WardenHit{
            at=frame,center=core,outward=outward,force=energy,linked=linked,critical=critical,
            height=pose.height+WardenScale*(51+(frame*7+s.owner*11)%29-11*pose.coil)
        };
        if(frame-lastClang>=5){
            Play(linked?"resonate":critical?"crit":"armor");lastClang=frame;
        }
    }
    void RecoilPose(){
        // A damped spring moves only the torso, leaving the combat pivot planted.
        if(pose.vanished){impulse=recoil=new Point();spin=twist=0;return;}
        impulse=impulse*.74f-recoil*.082f;
        recoil=LimitMotion(recoil+impulse,1);
        spin=spin*.77f-twist*.068f;
        twist=Math.Max(-1,Math.Min(1,twist+spin));
        if(impulse.Length+recoil.Length<.001f)impulse=recoil=new Point();
        if(Math.Abs(spin)+Math.Abs(twist)<.001f)spin=twist=0;
        pose.recoil=recoil;pose.twist=twist;
    }
}
}
