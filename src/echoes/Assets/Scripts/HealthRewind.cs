using System;

namespace EchoRoom {
public partial class Battle {
    public const int Windup=2*FPS, FreezeDuration=3*FPS, InterruptGoal=100;
    readonly int[] hpHistory=new int[5*FPS];
    public bool rewindUsed,rewindBlocked;
    public int interruptDamage,rewindGoal,restoredHP;
    public bool Stasis {get{return pattern==Art.HealthRewind&&!rewindBlocked&&age>=Windup&&age<beat;}}
    public bool CastingRewind {get{return pattern==Art.HealthRewind&&age<Windup&&!rewindBlocked;}}
    public int PotentialHeal {get{return Math.Max(0,Math.Min(rules.bossHP/10,Math.Min(rules.bossHP,rewindGoal)-bossHP));}}

    bool TryHealthRewind(){
        if(rewindUsed||bossHP<=0||bossHP*10>rules.bossHP*3||Exposed||midnight||
           (practice!=Art.None&&practice!=Art.HealthRewind))return false;
        // Stasis stops the loop. Reserve the windup, heal tick and 2s opening.
        if(MidnightAt-frame<Windup+1+2*FPS)return false;
        rewindUsed=true;
        rewindGoal=frame<hpHistory.Length?rules.bossHP:hpHistory[frame%hpHistory.Length];
        interruptDamage=restoredHP=0;rewindBlocked=false;
        pattern=Art.HealthRewind;age=0;beat=Windup+FreezeDuration;
        drift=new Point();bondLock=0;hunt=corruptionTarget=-1;
        origin=core;anchor=pos;facing=(pos-core).Angle;
        Play("chime");return true;
    }
    void RewindPose(){
        pose.arms=Ease(age,0,40)-Ease(age,beat-10,beat);
        pose.lean=-12*pose.arms;
        if(age==Windup)Play("freeze");
        if(age==beat&&!rewindBlocked){
            restoredHP=PotentialHeal;
            bossHP+=restoredHP;
            Say("체력 역행  ·  보스 체력 +"+restoredHP);
            Play("rewind");
        }
    }
    void InterruptHeal(int damage){
        if(!CastingRewind)return;
        interruptDamage+=damage;
        if(interruptDamage<InterruptGoal)return;
        rewindBlocked=true;
        Say("체력 역행 저지  ·  회복 취소");
        Play("restore");
    }
}
}

