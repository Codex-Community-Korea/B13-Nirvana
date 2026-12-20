using System;

namespace EchoRoom {
public struct EchoShot {
    public float aim;
    public bool fire;
}
public partial class Battle {
    public const int ReactionTicks=FPS/4;
    // 0 means a save from before target recording. -1 means no valid target.
    // Wave slots start at 2, so removing a dead enemy never changes other IDs.
    const int BossKey=1;
    static float WrapAngle(float a){return (float)Math.Atan2(Math.Sin(a),Math.Cos(a));}

    // Converge the muzzle on the shoulder camera ray at the depth of its
    // first intersection. Never turn toward the center of an off-axis target.
    float SightHeading(Point farPoint,float lateral=0){
        float angle=(farPoint-pos).Angle;
        if(sightOffset==0)return angle;
        Point ray=Point.Dir(angle);
        float depth=float.MaxValue;
        if(!pose.vanished)MeasureDepth(core,51,ray,ref depth);
        foreach(Enemy enemy in enemies)MeasureDepth(enemy.pos,20,ray,ref depth);
        foreach(Echo e in echoes)
            if(e.fallen||e.taint>0||e.jam>0||e==RitualTarget)MeasureDepth(e.body.Pos,25,ray,ref depth);
        if(depth==float.MaxValue)depth=240;
        float range=(float)Math.Sqrt(depth*depth+sightOffset*sightOffset);
        return angle+(float)(Math.Atan2(sightOffset,depth)-Math.Asin(lateral/range));
    }
    void MeasureDepth(Point center,float radius,Point ray,ref float nearest){
        Point d=center-pos;
        float depth=ray.x*d.x+ray.y*d.y;
        float side=ray.x*d.y-ray.y*d.x;
        if(depth>24&&depth<nearest&&Math.Abs(side-sightOffset)<=radius)nearest=depth;
    }
    void CaptureAim(ref Frame sample){
        bool available=bossHP>0&&!pose.vanished;
        sample.targetKey=available?BossKey:-1;
        float offset=WrapAngle(sample.aim-(core-sample.Pos).Angle);
        float distance=(core-sample.Pos).Length;
        if(!sample.tracking)foreach(Enemy enemy in enemies){
            if(enemy.hp<=0)continue;
            Point ray=enemy.pos-sample.Pos;
            float error=WrapAngle(sample.aim-ray.Angle);
            // Infer the intended enemy from the closest bearing, even for lead shots.
            if(available&&(Math.Abs(error)>Math.Abs(offset)||
               (Math.Abs(error)==Math.Abs(offset)&&ray.Length>=distance)))continue;
            sample.targetKey=enemy.key;offset=error;distance=ray.Length;available=true;
        }
        sample.aimError=available?offset:0;
    }
    bool FindAim(Frame sample,Point origin,out float angle){
        angle=sample.aim;
        if(sample.targetKey<0)return false;
        int key=sample.targetKey==0?BossKey:sample.targetKey;
        bool bossLive=bossHP>0&&!pose.vanished;
        bool found=bossLive;
        Enemy chosen=null;
        float nearest=bossLive?(core-origin).Length:float.MaxValue;
        if(key!=BossKey||!bossLive)foreach(Enemy enemy in enemies){
            if(enemy.hp<=0)continue;
            float distance=(enemy.pos-origin).Length;
            if(enemy.key!=key&&distance>=nearest)continue;
            chosen=enemy;nearest=distance;found=true;
            if(enemy.key==key)break;
        }
        if(!found)return false;
        Point target=chosen==null?core:chosen.pos;
        if(sample.tracking){
            int then=Math.Max(0,frame-ReactionTicks);
            if(chosen!=null)target=chosen.history[Math.Max(chosen.firstSeen,then)%chosen.history.Length];
            else if(then<record.frames.Count)target=record.frames[then].bossAt;
        }
        float error=sample.targetKey==0?WrapAngle(sample.aim-(sample.bossAt-sample.Pos).Angle):sample.aimError;
        angle=WrapAngle((target-origin).Angle+error);
        return true;
    }
    void ReplayAim(Echo e,int owner){
        bool saved=e.saved>0;
        Frame sample=saved?e.lastAim:e.body;
        if(!saved&&sample.fire)e.lastAim=sample;
        bool trigger=saved?(frame-e.saved)%15==0:sample.fire;
        float heading;
        bool target=FindAim(sample,e.body.Pos,out heading);
        e.body.aim=heading;
        e.body.fire=target&&trigger&&e.jam==0;
        if(e.body.fire)Fire(e.body.Pos,heading,owner,e.body.lift);
        e.playback.Add(new EchoShot{aim=heading,fire=e.body.fire});
    }
}
}
