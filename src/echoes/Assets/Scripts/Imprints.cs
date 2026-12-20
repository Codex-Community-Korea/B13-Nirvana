using System;
using System.Collections.Generic;

namespace EchoRoom {
// Match by combat tick and by target instance, never by reusable tower slot.
public sealed class HitPairs {
    readonly Queue<int> player=new Queue<int>(), echoes=new Queue<int>();
    public void Clear(){player.Clear();echoes.Clear();}
    public bool Pair(int now,bool direct){
        int oldest=now-Battle.FPS/2;
        while(player.Count>0&&player.Peek()<oldest)player.Dequeue();
        while(echoes.Count>0&&echoes.Peek()<oldest)echoes.Dequeue();
        Queue<int> other=direct?echoes:player;
        if(other.Count>0){other.Dequeue();return true;}
        (direct?player:echoes).Enqueue(now);
        return false;
    }
}
public partial class Battle {
    public const int MidnightTicks=8*FPS;
    public int MidnightAt {get{return Limit-MidnightTicks;}}
    public const int CylinderMark=10,ImprintCount=11;
    public readonly int[] enhanced=new int[ImprintCount];
    readonly HitPairs bossPairs=new HitPairs();
    public int resonanceUntil,resonanceBonus;
    public double Strength(int slot){return buff[slot]+.5*enhanced[slot];}
    public float FireRate {get{return rules.rate*(1+.25f*(float)Strength(0));}}
    double RecoveryScale {get{return Math.Pow(.6,buff[4]-enhanced[4])*Math.Pow(.4,enhanced[4]);}}
    public static bool Imprinted(Echo e){
        return e.tape.effect>=0&&(e.ended||(!e.fallen&&e.jam==0));
    }
    public float GuardianRange(Echo guardian){
        return rules.bondRadius*(guardian.saved>0?1.5f:1);
    }
    void Imprints(){
        bool resonating=buff[7]>0;
        Array.Clear(buff,0,buff.Length);
        Array.Clear(enhanced,0,enhanced.Length);
        foreach(Echo e in echoes){
            if(!Imprinted(e))continue;
            int slot=e.tape.effect;
            buff[slot]++;
            if(e.saved>0)enhanced[slot]++;
        }
        if(resonating&&buff[7]==0){
            bossPairs.Clear();
            foreach(Enemy enemy in enemies)enemy.pairs.Clear();
        }
    }
    int Damage(Shot s,int power,double multiplier,HitPairs target,out bool paired){
        paired=false;
        if(power<=0)return 0;
        if(s.pierced!=null&&s.pierced.Count>0)multiplier*=1+.5*enhanced[2];
        int normal=(int)Math.Floor(power*multiplier+.5);
        if(buff[7]==0||!target.Pair(frame,s.owner==6))return normal;
        paired=true;
        int boosted=(int)Math.Floor(power*multiplier*(1+.2*Strength(7))+.5);
        resonanceUntil=frame+36;
        resonanceBonus=boosted-normal;
        return boosted;
    }
}
}
