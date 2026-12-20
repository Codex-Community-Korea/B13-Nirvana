using System;
namespace EchoRoom {
public struct Discharge {
    public int tick,slot;
    public bool green,hostile,midnight;
    public Point tip;
    public float height,heading;
}
public partial class Battle {
    public const int BaseChambers=6;
    public int Capacity {get{return BaseChambers+2*buff[CylinderMark]+enhanced[CylinderMark];}}
    public int Ammo {get{return Math.Max(0,Capacity-spent);}}
    int spent,loadTicks,loadDuration,greenHold;
    public bool Reloading {get{return loadDuration>0;}}
    public float LoadProgress {get{return Reloading?loadTicks/(float)loadDuration:0;}}
    public float LoadSeconds {get{return (loadDuration-loadTicks)/(float)FPS;}}
    void BeginLoad(){
        loadTicks=0;
        loadDuration=Math.Max(30,(int)Math.Round(rules.reloadSeconds*FPS));
    }
    void Trigger(ref Frame sample,bool trigger,bool manual,bool green){
        if(impact.Down){
            sample.chambers=Capacity;sample.spent=spent;sample.reload=LoadProgress;
            sample.fire=false;return;
        }
        if(greenHold>0)greenHold--;
        if(green&&rollFrame==0)greenHold=9;
        if(!Reloading&&(Ammo==0||manual&&spent>0))BeginLoad();
        if(Reloading&&rollFrame==0&&greenHold==0){
            int t=++loadTicks;
            if(t==(int)Math.Round(loadDuration*.19))Play("swing");
            if(t==(int)Math.Round(loadDuration*.34))Play("extract");
            if(t==(int)Math.Round(loadDuration*.66))Play("insert");
            if(t==(int)Math.Round(loadDuration*.86))Play("lock");
            if(t>=loadDuration){
                spent=loadDuration=loadTicks=0;
            }
        }
        sample.fire=trigger&&rollFrame==0&&!Reloading&&Ammo>0&&frame>=next;
        if(sample.fire){
            spent++;
            if(Ammo==0)BeginLoad();
        }
        sample.chambers=Capacity;
        sample.spent=spent;
        sample.reload=LoadProgress;
    }
    public float finishProgress;
    public readonly Discharge[] reports=new Discharge[64];
    int cursor;
    public const float GunSide=8.8f*PilgrimScale;
    public static Discharge Muzzle(Frame actor,float angle){
        float ready=actor.gait.ready;
        return new Discharge{heading=angle,tip=actor.Pos+Point.Dir(angle)*((21+2*ready)*PilgrimScale)+Point.Dir(angle+PI/2)*GunSide,
            height=actor.lift+(31+5*ready)*PilgrimScale};
    }
    // The pose is available before the trigger tick. Never wait for an animation event.
    void Launch(Shot shot,int slot,Frame actor){
        Discharge fire=Muzzle(actor,shot.v.Angle);
        fire.slot=slot;fire.tick=frame+1;fire.green=shot.green;fire.hostile=shot.owner==-3;
        fire.midnight=midnight;
        reports[cursor++%reports.Length]=fire;
        shot.support=slot!=6&&actor.chambers==0;
        shot.pos=fire.tip;shot.bore=fire.height-actor.lift;
        shot.origin=actor.Pos;shot.fresh=true;
        shots.Add(shot);
    }
    // Check the space in front of the actor too, so that a barrel crossing a
    // wall or a point-blank target cannot shoot through it.
    bool AtBarrel(Shot s,bool friendly){
        Point muzzle=s.pos;
        s.fresh=false;
        for(int i=1;i<=3;i++){
            Point p=s.origin+(muzzle-s.origin)*(i/3f);
            if(Obstructed(s.origin,p))return true;
            s.pos=p;
            if(s.green?GreenHit(s):friendly?FriendlyHit(s):EnemyHit(s))return true;
        }
        s.pos=muzzle;
        return false;
    }
}
}
