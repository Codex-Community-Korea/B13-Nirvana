using System;

namespace EchoRoom {
public partial class Battle {
    public const int RushTicks=20, TurretLimit=4;
    public const int FinalWarning=72, FinalWidth=23;
    public int midnightStart,midnightPeriod,finalTick=-100;
    public Point finalAim;
    public float finalAngle;
    public bool FinalVisible {get{return midnight&&roaming&&finalTick>=0&&finalTick<FinalWarning+17;}}
    void LastStand(){
        int elapsed=frame-midnightStart;
        int cycle=elapsed/midnightPeriod;
        finalTick=elapsed%midnightPeriod-18;
        pose=new BossPose{oriented=true,heading=(pos-core).Angle};
        if(finalTick==0){
            finalAim=pos;finalAngle=(float)(PI/4+cycle*PI/6);
            Play("chime");
        }
        if(!FinalVisible||Limit-frame+finalTick<=FinalWarning){
            finalTick=-1;return;
        }
        pose.arms=Ease(finalTick,0,40)-Ease(finalTick,FinalWarning-9,FinalWarning+1);
        pose.lean=-13*pose.arms+21*Arch(Progress(finalTick,FinalWarning-6,FinalWarning+15));
        pose.coil=.54f*Arch(Progress(finalTick,FinalWarning-5,FinalWarning+15));
        if(finalTick==FinalWarning-12)Play("tick");
        if(finalTick!=FinalWarning)return;
        Play("midnight");
        Point offset=pos-finalAim;
        for(int i=0;i<2;i++){
            Point axis=Point.Dir(finalAngle+i*PI/2);
            if(Math.Abs(offset.x*axis.y-offset.y*axis.x)>FinalWidth)continue;
            SkillHurt("최후의 발악",rules.power.lastStand,pos-core,Art.None,true);
            break;
        }
    }
    public Point windback;
    public int summons;
    static readonly int[] TowerKeys={2,5,9,10}; // Corresponding A-D slots in old recordings.
    bool rushResolved;

    void PlanRush(){
        rushResolved=false;
        Point dir=Point.Dir(facing);
        windback=Bounds(origin-dir*66,116);
        facing=(anchor-windback).Angle;
        dir=Point.Dir(facing);
        // Cut the telegraphed path short at the first tree, rock or outer wall.
        landing=windback;
        float reach=Math.Min(410,Math.Max(0,(anchor-windback).Length-68));
        for(float d=0;d<reach;d+=3){
            Point next=windback+dir*Math.Min(reach,d+3);
            if((Bounds(next,116)-next).Length>.05f)break;
            landing=next;
        }
    }
    void RushPose(){
        int launch=beat-RushTicks;
        float dash=Ease(age,launch,beat);
        float load=Ease(age,0,launch-6);
        core=age<launch?Mix(origin,windback,load):Mix(windback,landing,dash);
        pose.coil=.74f*load*(1-Arch(dash));
        pose.lean=-10*load+36*Ease(age,launch-7,launch+5);
        pose.bank=side*(14*load-27*dash);
        pose.arms=load*(1-dash);
        if(age==launch)Play("skip");
    }
    public bool RushActive {get{return pattern==Art.Ram&&age>=beat-RushTicks&&age<=beat;}}
    void RushStrike(){
        if(age==beat)Play("ram");
        if(!RushActive||rushResolved)return;
        Point forward=Point.Dir(facing),delta=pos-core;
        float ahead=delta.x*forward.x+delta.y*forward.y;
        if(ahead<0||Math.Abs(delta.x*forward.y-delta.y*forward.x)>62||delta.Length>99)return;
        if(Sheltered)return;
        rushResolved=true;
        if(Dodging){Play("chime");return;}
        SkillHurt(ArtNames[(int)pattern],rules.power.ram,forward,Art.Ram);
    }
    // Score several rings inside the arena, avoiding the walls, other towers
    // and the player's current route. The marked site stays fixed until arrival.
    Point SummonSite(){
        float best=float.MinValue;
        Point site=Boss;
        for(int i=0;i<48;i++){
            double a=(i%16)*PI/8+summons*2.4;
            float radius=148+82*(i/16);
            Point p=Boss+Point.Dir(a)*radius;
            float player=(pos-p).Length,fromBoss=(core-p).Length;
            if(player<157||fromBoss<118||Math.Abs(p.y-Boss.y)>285)continue;
            bool blocked=false,sight=true;
            foreach(Cover obstacle in Covers){
                if((obstacle.center-p).Length<obstacle.radius+67)blocked=true;
                if(obstacle.Blocks(p,pos))sight=false;
            }
            foreach(Enemy e in enemies)if((e.pos-p).Length<140)blocked=true;
            if(blocked)continue;
            float score=(sight?300:0)-Math.Abs(player-285)-Math.Abs(fromBoss-234)*.38f;
            if(score>best){site=p;best=score;}
        }
        return site;
    }
    void SummonPose(){
        // Lower the empty hand first. A single upward pull drives the tower.
        float set=Ease(age,0,26)-Ease(age,beat+3,beat+19);
        float pull=Ease(age,beat-26,beat-5)-Ease(age,beat+3,beat+19);
        pose.summon=set;
        pose.arms=pull;
        pose.bank=5*set-10*pull;
        pose.lean=9*set-19*pull;
        pose.coil=.29f*(set-pull);
        if(age==beat-23)Play("swing");
    }
    void SummonTurret(){
        if(age!=beat)return;
        if(enemies.Count>=TurretLimit)enemies.RemoveAt(0);
        // Stable slot IDs let a recorded shot select the corresponding turret.
        int slot=summons++%TurretLimit;
        while(enemies.Exists(e=>e.key==TowerKeys[slot]))slot=(slot+1)%TurretLimit;
        enemies.Add(new Enemy{key=TowerKeys[slot],id=((char)('A'+slot)).ToString(),pos=landing,hp=120,wait=72});
        Play("tower");
    }
}
}
