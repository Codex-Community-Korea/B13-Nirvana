using System;

namespace EchoRoom {
public partial class Battle {
    public const int TurnThreshold=70, CleanseCost=100;
    public const float CleanseRadius=94, MemoryRadius=118;
    public const int GreenDelay=4*FPS;
    public int greenWait, bondLock, castHP, corruptionTarget=-1;
    public bool interrupted;
    public Point[] crystals=new Point[2];
    public int[] crystalHP=new int[2];
    public Point flashAt;
    public int flashLeft;
    public float greenAngle;
    int nextInversion;
    public int ReturnTicks {get{return Math.Max(1,rules.returnSeconds)*FPS;}}
    public static bool IsRitual(Art art){return art>=Art.Pollute&&art<=Art.Consume;}
    public bool Ritual {get{return IsRitual(pattern);}}
    public int FallenCount {
        get{int n=0;foreach(Echo e in echoes)if(e.fallen)n++;return n;}
    }
    public bool CanCorrupt {get{return roaming&&!midnight&&Stage>=2;}}
    public static bool Active(Echo e){return !e.ended&&e.saved==0&&!e.fallen;}
    int ChooseEcho(Art art){
        int best=-1,score=-1;
        for(int i=0;i<echoes.Count;i++){
            Echo e=echoes[i];
            if(!Active(e)||e.grace>0||e.tape.frames.Count<=frame+30)continue;
            if(art==Art.Invert&&e.taint<TurnThreshold)continue;
            int value=art==Art.Consume?contribution[i]:e.taint;
            if(best<0||value>score||(score==value&&e.tape.frames.Count>echoes[best].tape.frames.Count)){
                best=i;score=value;
            }
        }
        return best;
    }
    public Echo RitualTarget {get{return Ritual&&corruptionTarget>=0?echoes[corruptionTarget]:null;}}
    public Point ChainNode {get{return RitualTarget==null?core:Mix(core,RitualTarget.body.Pos,.55f);}}
    public string RitualTip {
        get{
            string id=(corruptionTarget+1).ToString("00");
            if(interrupted)return "타락 저지 성공";
            if(age>=beat&&pattern!=Art.Chains)return "시전 종료  ·  잔재 상태 확인";
            switch(pattern){
                case Art.Toll:return "붉은 결정 파괴  ·  남은 결정 "+((crystalHP[0]>0?1:0)+(crystalHP[1]>0?1:0));
                case Art.Chains:return bondLock>0?"결속 차단  ·  사슬의 결정을 쏴서 해제":"사슬의 붉은 결정을 공격";
                case Art.Invert:return "잔재 "+id+" 강제 타락  ·  E 정화탄";
                case Art.Consume:return "잔재 "+id+" 보호  ·  사슬의 결정 공격";
                default:return "잔재 "+id+" 오염  ·  보스에게 "+castHP+" 피해로 저지";
            }
        }
    }
    void ChooseRitual(){
        interrupted=false;corruptionTarget=-1;castHP=0;
        if(!CanCorrupt)return;
        if(pattern!=Art.Erase&&practice==Art.None&&frame>=nextInversion&&ChooseEcho(Art.Invert)>=0)
            pattern=Art.Invert;
        if(!Ritual)return;
        corruptionTarget=ChooseEcho(pattern);
        if(corruptionTarget<0){
            if(practice==Art.Invert){
                // Practice still requires a valid second-phase target.
                int i=ChooseEcho(Art.Pollute);
                if(i>=0){echoes[i].taint=Math.Max(80,echoes[i].taint);corruptionTarget=i;}
            }
            if(corruptionTarget<0){pattern=Art.Past;return;}
        }
        if(pattern==Art.Invert)nextInversion=frame+FPS*9;
    }
    void PlanRitual(){
        switch(pattern){
            case Art.Pollute:beat=150;castHP=120;break;
            case Art.Toll:
                beat=5*FPS;
                for(int i=0;i<2;i++){
                    float angle=(core-pos).Angle+(i==0?-.49f:.49f);
                    crystals[i]=Bounds(pos+Point.Dir(angle)*195,52);
                    if((crystals[i]-pos).Length<80||(i==1&&(crystals[0]-crystals[1]).Length<80))
                        crystals[i]=Bounds(pos+Point.Dir((Boss-pos).Angle+(i==0?-.68f:.68f))*170,52);
                    crystalHP[i]=20;
                }
                break;
            case Art.Chains:beat=90;castHP=30;break;
            case Art.Invert:beat=90;castHP=100;break;
            case Art.Consume:beat=3*FPS;castHP=30;break;
        }
    }
    void CancelRitual(){
        if(interrupted)return;
        if(pattern==Art.Chains)bondLock=0;
        interrupted=true;
        Play("chime");
    }
    void Taint(Echo e,int amount){
        if(!CanCorrupt||!Active(e)||e.grace>0)return;
        e.taint=Math.Min(100,e.taint+amount);
        if(e.taint<100)return;
        if(FallenCount>=(Stage==3?2:1)){e.taint=99;return;}
        e.fallen=true;e.fallenAge=0;e.purified=0;e.bound=false;e.jam=e.shield=0;
        e.nextAttack=Math.Min(2*FPS,ReturnTicks/3);
        Play("jam");Say("잔재 타락  ·  초록색 E 정화탄 또는 일반 사격");
    }
    void Heal(Echo e){
        if(e.ended)return;
        if(e.fallen)e.cleansing=Echo.CleanseTicks;
        e.fallen=false;e.taint=e.jam=e.fallenAge=e.purified=0;
        e.grace=3*FPS;e.shield=FPS;e.pulse=30;
        if(e==RitualTarget&&pattern!=Art.Toll)CancelRitual();
    }
    void TurnBack(Echo e){
        Heal(e);Play("restore");Say("잔재 복귀  ·  각인 회복");
    }
    void ResetCorruption(){
        bondLock=0;corruptionTarget=-1;
        foreach(Echo e in echoes)if(!e.ended&&(e.fallen||e.taint>0))Heal(e);
        shots.RemoveAll(s=>s.owner==-3);
    }
    void UpdateEchoTimers(){
        if(greenWait>0)greenWait--;
        if(flashLeft>0)flashLeft--;
        if(bondLock>0)bondLock--;
        foreach(Echo e in echoes){
            if(e.grace>0)e.grace--;
            if(e.pulse>0)e.pulse--;
            if(e.cleansing>0)e.cleansing--;
            if(e.fallen&&++e.fallenAge>=ReturnTicks)TurnBack(e);
        }
    }
    void HostileFire(Echo e){
        if(e.fallenAge<e.nextAttack||e.body.rollFrame>0)return;
        Point delta=pos-e.body.Pos;
        e.nextAttack=e.fallenAge+FPS/3;
        Launch(new Shot{owner=-3,seeker=e,v=Point.Dir(delta.Angle)*5,lift=e.body.lift},echoes.IndexOf(e),e.body);
        Play("enemyShot");
    }
    void RitualStrike(){
        if(!CanCorrupt||interrupted||age>beat)return;
        Echo e=RitualTarget;
        if(pattern!=Art.Toll&&(e==null||!Active(e)||e.grace>0)){
            CancelRitual();return;
        }
        switch(pattern){
            case Art.Pollute:case Art.Consume:
                if(age>0&&age%(beat/5)==0){Taint(e,14);Play("drain");}
                if(age==beat&&(pos-anchor).Length<=MemoryRadius){
                    if(Dodging){
                        foreach(Echo other in echoes)if(Active(other))other.taint=Math.Max(0,other.taint-10);
                        Say("침식 회피  ·  타락도 감소");
                    }else if(Hurt("기억 파괴",25,pos-anchor))Taint(e,25);
                }
                break;
            case Art.Invert:
                if(e.taint<TurnThreshold){CancelRitual();return;}
                if(age==beat)Taint(e,100);
                break;
            case Art.Toll:
                if(age==beat){
                    int amount=(crystalHP[0]>0?8:0)+(crystalHP[1]>0?7:0);
                    foreach(Echo other in echoes)Taint(other,amount);
                    Play("toll");
                }
                break;
            case Art.Chains:
                if(age==beat){Play("chains");bondLock=4*FPS;foreach(Echo other in echoes)other.bound=false;}
                break;
        }
    }
    bool HitRitual(Shot s){
        if(!Ritual||interrupted||age>beat&&bondLock==0)return false;
        if(pattern==Art.Toll){
            for(int i=0;i<2;i++)if(crystalHP[i]>0&&(s.pos-crystals[i]).Length<=26){
                crystalHP[i]-=rules.damage;
                if(crystalHP[0]<=0&&crystalHP[1]<=0)CancelRitual();
                return true;
            }
        }
        if((pattern==Art.Consume||pattern==Art.Chains)&&(s.pos-ChainNode).Length<=29){
            castHP-=rules.damage;
            if(castHP<=0)CancelRitual();
            return true;
        }
        return false;
    }
    // A small launch correction only. No post-launch steering or boss lock.
    public float GreenDirection(float angle){
        float closest=(float)(PI/30),correction=0;
        foreach(Echo e in echoes){
            if(e.ended||e.saved>0||(!e.fallen&&e.taint==0&&e.jam==0&&e!=RitualTarget))continue;
            Point d=e.body.Pos-pos;
            if(d.Length<1||Obstructed(pos,e.body.Pos))continue;
            float offset=d.Angle-angle;
            float delta=(float)Math.Atan2(Math.Sin(offset),Math.Cos(offset));
            if(Math.Abs(delta)>=closest)continue;
            closest=Math.Abs(delta);
            correction=delta/3;
        }
        return angle+correction;
    }
    void ShootGreen(float angle){
        if(greenWait>0||rollFrame>0)return;
        angle=GreenDirection(angle);
        Launch(new Shot{owner=6,green=true,v=Point.Dir(angle)*16,lift=lift},6,frame<record.frames.Count?record.frames[frame]:Body);
        greenWait=GreenDelay;Play("green");
        greenAngle=angle;
    }
    bool GreenHit(Shot s){
        foreach(Echo e in echoes){
            if(e.ended||e.saved>0||(s.pos-e.body.Pos).Length>25)continue;
            if(!e.fallen&&e.jam==0&&e.taint==0&&e!=RitualTarget)continue;
            if(Obstructed(s.pos,e.body.Pos))continue;
            flashAt=e.body.Pos;flashLeft=30;
            foreach(Echo ally in echoes)
                if(!ally.ended&&ally.saved==0&&(ally.body.Pos-flashAt).Length<=CleanseRadius&&!Obstructed(flashAt,ally.body.Pos))Heal(ally);
            Play("restore");Say("정화탄 명중  ·  주변 잔재 정화");
            return true;
        }
        return false;
    }
}
}

