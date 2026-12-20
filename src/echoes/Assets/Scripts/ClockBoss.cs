using System;

namespace EchoRoom {
public enum Art { None, Hand, Sweep, Reverse, Past, Rift, Feint, Bell, Hunt, Stop, Collapse, Pollute, Toll, Chains, Invert, Consume, Erase, HealthRewind, Ram, Summon }

[Serializable]
public struct BossPose {
    public float height, lean, bank, arms, coil,twist,summon;
    public Point recoil;
    public bool vanished,oriented,exposed;
    public float heading;
    public bool Valid {get{return summon>=0&&summon<=1&&Math.Abs(twist)<=1.001f&&recoil.Length<=1.001f&&Math.Abs(heading)<=12 && height>=0 && height<=92 && Math.Abs(lean)<=30 &&
        Math.Abs(bank)<=22 && arms>=0 && arms<=1 && coil>=0 && coil<=1;}}
}

public partial class Battle {
    public BossPose pose;
    public Point portal, landing;
    Point huntOffset;
    int trailStart,trailEnd;
    public bool PortalVisible {get{return IsBlink && age<46;}}
    bool IsBlink {get{return pattern==Art.Hand || pattern==Art.Past || pattern==Art.Hunt || pattern==Art.Stop;}}
    public bool InFlight {get{return pose.height>27 || pose.vanished;}}
    public bool Rewinding {get{return pattern==Art.Reverse && age>=62 && age<beat;}}
    public bool Vaulting {get{return pattern==Art.Hand && age>=beat-31 && age<beat;}}
    int side;
    Point pivot, retreat, counter;
    float arcAngle, arcRadius;
    static Point Mix(Point a,Point b,float t){return a+(b-a)*t;}
    static float Progress(int t,int from,int to){
        return Math.Max(0,Math.Min(1,(t-from)/(float)(to-from)));
    }
    static float Ease(int t,int from,int to){
        float x=Progress(t,from,to);
        return x*x*(3-2*x);
    }
    static float Arch(float t){return 4*t*(1-t);}
    // Choose the side with enough space for both the root spread and the approach.
    Point Flank(Point target,float turn,float radius){
        float start=(origin-target).Angle;
        Point a=Bounds(target+Point.Dir(start+side*turn)*radius,116);
        Point b=Bounds(target+Point.Dir(start-side*turn)*radius,116);
        if((a-target).Length<radius*.78f || (a-origin).Length<100){
            if((b-target).Length+(b-origin).Length*.25f>(a-target).Length+(a-origin).Length*.25f){
                side=-side;
                return b;
            }
        }
        return a;
    }
    void PlanMotion(){
        side=round%2==0?1:-1;
        pivot=pos;
        if(pattern==Art.Hunt){
            // Read ahead on the echo's tape, then meet the echo at the chime.
            var tape=echoes[hunt].tape.frames;
            trailEnd=frame+beat;
            trailStart=Math.Min(tape.Count-1,trailEnd+120);
            pivot=tape[trailStart].Pos;
        }
        if(IsBlink){
            float reach=pattern==Art.Stop?310:pattern==Art.Hand?214:235;
            // The side step spans two hour marks on the dial.
            portal=Flank(pivot,(float)(PI/3),reach);
            if(pattern==Art.Past){
                Point memory=Bounds(anchor,116);
                if((memory-pos).Length>=104 && (memory-origin).Length>=90)portal=memory;
                else portal=Bounds(memory+Point.Dir((portal-memory).Angle)*151,116);
            }
            if(pattern==Art.Hunt){
                Point start=Bounds(pivot+Point.Dir((portal-pivot).Angle)*118,116);
                portal=start;
                huntOffset=start-pivot;
            }
            landing=Bounds(pivot+Point.Dir((portal-pivot).Angle)*72,116);
        }
        if(pattern==Art.Sweep || pattern==Art.Reverse){
            arcAngle=(origin-pivot).Angle;
            arcRadius=(origin-pivot).Length;
            Flank(pivot,1.35f,195);
        }
        if(pattern==Art.Bell || pattern==Art.Feint){
            landing=Flank(pivot,.41f,pattern==Art.Bell?152:125);
        }
    }
    void Blink(){
        if(age==20)Play("veil");
        pose.coil=Ease(age,9,22)-Ease(age,34,43);
        pose.arms=Ease(age,0,19)-Ease(age,34,44);
        pose.vanished=age>=22 && age<34;
        if(age==28)core=portal;
    }
    void Vault(){
        int launch=beat-31;
        float t=Progress(age,launch,beat);
        float impact=Arch(Progress(age,beat,beat+16));
        pose.height=76*Arch(t);
        pose.lean=19*Arch(t)+18*impact;
        pose.arms=Ease(age,launch-8,launch+12)-Ease(age,beat-9,beat);
        pose.coil=Arch(Progress(age,launch-9,launch))*.46f+impact*.6f;
        core=Mix(portal,landing,Ease(age,launch,beat));
        if(age==launch)Play("skip");
    }
    void Pendulum(){
        int end=pattern==Art.Reverse?62:beat-16;
        float t=Ease(age,0,end);
        float angle=arcAngle+side*(pattern==Art.Reverse?1.85f:1.24f)*t;
        float r=arcRadius+(184-arcRadius)*t+42*Arch(t);
        core=Bounds(pivot+Point.Dir(angle)*r,116);
        pose.bank=-side*17*Arch(t);
        pose.lean=10*Arch(t);
        pose.arms=t;
        if(pattern==Art.Sweep && age>=end){
            int tick=Math.Max(0,age-beat);
            float cut=Arch(Progress(tick%48,0,32));
            pose.bank=(tick/48%2==0?1:-1)*cut*21;
            pose.lean=15*cut;
            pose.arms=1-cut;
            if(age>=beat && tick%48==0)Play("blade");
        }
    }
    void FeintStep(){
        if(age<=beat){
            core=Mix(origin,landing,Ease(age,0,beat-8));
            pose.arms=Ease(age,0,beat-6);
            return;
        }
        int t=age-beat;
        if(t==1){
            retreat=Bounds(landing+Point.Dir((landing-pos).Angle+.45f*side)*147,116);
            if((retreat-landing).Length<55)retreat=Flank(pos,1.07f,256);
        }
        if(t==26){
            counter=Bounds(pos+Point.Dir((retreat-pos).Angle)*84,116);
            Play("veil");
        }
        core=t<26?Mix(landing,retreat,Ease(t,1,20)):Mix(retreat,counter,Ease(t,40,55));
        pose.height=32*Arch(Progress(t,1,20));
        pose.lean=-14*Arch(Progress(t,1,20))+26*Arch(Progress(t,39,57));
        pose.coil=.55f*Arch(Progress(t,24,40));
        pose.arms=1-Ease(t,0,10)+Ease(t,24,40)-Ease(t,51,59);
        if(t==40)Play("skip");
    }
    public Point FeintCenter {get{return pattern==Art.Feint && age>=beat+26?counter:core;}}
    public Point EchoTrail(float progress){
        int index=trailStart-(int)Math.Round((trailStart-trailEnd)*progress);
        return Bounds(echoes[hunt].tape.frames[index].Pos+huntOffset,116);
    }
    void ActMotion(){
        if(pattern==Art.Ram){RushPose();return;}
        if(pattern==Art.Summon){SummonPose();return;}
        if(pattern==Art.HealthRewind){RewindPose();return;}
        if(pattern==Art.Erase){
            pose.arms=Ease(age,0,80)-Ease(age,beat-12,beat);
            pose.lean=-16*pose.arms;
            pose.coil=.5f*Ease(age,beat-40,beat);
            if(age==beat-60)Play("pressure");
            return;
        }
        if(Ritual){
            pose.arms=Ease(age,0,32)-Ease(age,beat-10,beat);
            pose.lean=-7*pose.arms;
            pose.bank=5*pose.arms*(float)Math.Sin(age*.06);
            if(age==beat-60&&(pattern==Art.Pollute||pattern==Art.Consume))anchor=pos;
            return;
        }
        if(IsBlink && age<44){Blink();return;}
        switch(pattern){
            case Art.Hand: Vault();break;
            case Art.Sweep:
                Pendulum();
                if(age<=beat-16)facing=(pos-core).Angle;
                break;
            case Art.Reverse:
                if(age<62)Pendulum();
                else if(age<=beat){
                    int sample=frame-age+(int)Math.Round(61*(1-Ease(age,62,beat)));
                    core=record.frames[sample].bossAt;
                    pose.bank=side*16*Arch(Progress(age,62,beat));
                    pose.arms=1-Ease(age,beat-8,beat);
                }
                break;
            case Art.Feint:FeintStep();break;
            case Art.Bell:
                float t=Progress(age,beat-42,beat);
                core=Mix(origin,landing,Ease(age,beat-42,beat));
                pose.height=91*Arch(t);
                pose.arms=Ease(age,beat-44,beat-21)-Ease(age,beat-9,beat);
                pose.lean=-10*Arch(t)+20*Arch(Progress(age,beat,beat+18));
                pose.coil=.42f*Arch(Progress(age,beat-53,beat-42))+.7f*Arch(Progress(age,beat,beat+18));
                if(age==beat-40)Play("skip");
                break;
            case Art.Rift:
            case Art.Collapse:
                pose.arms=Ease(age,0,beat-12)-Ease(age,beat-8,beat);
                pose.coil=.55f*Arch(Progress(age,beat-8,beat+13));
                pose.lean=17*pose.coil;
                if(age>beat)pose.bank=6*(float)Math.Sin((age-beat)*PI/(Delay(1)-beat));
                break;
            case Art.Hunt:
                core=EchoTrail(Ease(age,44,beat));
                pose.arms=Ease(age,44,beat)-Ease(age,beat,beat+20);
                pose.height=20*pose.arms;
                break;
            case Art.Past:
            case Art.Stop:
                pose.arms=Ease(age,44,Math.Max(45,beat-4))-Ease(age,beat,beat+22);
                pose.height=15*pose.arms;
                break;
        }
    }

    public readonly bool roaming;
    public float Scale {get{return roaming?1.5f:1;}}
    public float Wall {get{return 32*Scale;}}
    public Point core=Boss,anchor,origin;
    public Point Map(Point p){return Boss+(p-Boss)*Scale;}
    Point Bounds(Point p,float inset){
        if(!roaming)return p.Clamp(inset);
        float x=720-inset-16,y=480-inset-16;
        Point result=new Point(480+Math.Max(-x,Math.Min(x,p.x-480)),320+Math.Max(-y,Math.Min(y,p.y-320)));
        return OutsideCover(result,inset==116?39:inset==52?26:12);
    }
    public int Stage {get{return bossHP*5<=rules.bossHP?3:bossHP*2<=rules.bossHP?2:1;}}
    public Art pattern,practice;
    public int age,beat,hunt=-1;
    public float facing;
    int stageAtStart=1,index,rest=78,round;
    public static readonly string[] ArtNames={"추격","멈춰진 초침","시계 베기","시간 역행","과거의 처형","시간 균열","가짜 빈틈","종말의 종","잔재 사냥","시간 정지","시계 붕괴","기억 오염","검은 종소리","망각의 사슬","반전된 기억","자아 침식","시간 말소","체력 역행","추의 강타","시계탑 소환"};
    static readonly Art[][] sequences={
        new[]{Art.Hand,Art.Summon,Art.Ram,Art.Sweep,Art.Past,Art.Rift,Art.Bell,Art.Ram,Art.Summon},
        new[]{Art.Pollute,Art.Ram,Art.Toll,Art.Summon,Art.Feint,Art.Hunt,Art.Consume,Art.Stop,Art.Chains,Art.Sweep,Art.Rift,Art.Hand,Art.Past,Art.Bell},
        new[]{Art.Erase,Art.Ram,Art.Consume,Art.Summon,Art.Reverse,Art.Chains,Art.Collapse,Art.Pollute,Art.Feint,Art.Toll,Art.Stop,Art.Hunt,Art.Sweep,Art.Bell,Art.Rift}
    };
    public const float SweepReach=270,HandRadius=114,RiftWidth=52;
    public float WaveRadius {get{return Math.Max(0,age-beat)*11;}}
    public bool TimeStopped {get{return pattern==Art.Stop&&age>=54&&age<beat;}}
    public bool FrozenShot(Shot s){return Stasis||(!s.green&&TimeStopped)||(pattern==Art.Reverse&&age>=62&&age<beat&&s.owner==-1);}
    public float Blade(int pass){
        float k=Math.Max(0,Math.Min(1,(age-beat-pass*48)/32f));
        return facing+(pass%2==0?1:-1)*(k*3.6f-1.8f);
    }
    public int Passes {get{return stageAtStart>1?3:2;}}
    public int Delay(int lane){return beat+lane*(stageAtStart==3?12:17);}
    public bool Vertical {get{return Math.Abs(Math.Cos(facing))>.7;}}
    static float FitLanes(float value,float center,float half){
        float outer=half-RiftWidth*.5f;
        float offset=Math.Max(-outer,Math.Min(outer,value-center));
        while(offset+228>outer)offset-=114;
        while(offset-228< -outer)offset+=114;
        return center+offset;
    }
    public float Lane(int lane){return (Vertical?anchor.x:anchor.y)+(lane-2)*114;}
    public float Wedge(int n){return (float)(-PI/2+n*PI/6);}
    public int Sector(Point p){
        double k=(p-Boss).Angle+PI/2+PI/12;
        return (int)Math.Floor((k+2*PI)/(PI/6))%12;
    }
    // Count simulation ticks after the final impact, never during the windup.
    public int OpeningTicks {
        get{
            switch(pattern){
                case Art.Ram:case Art.Rift:return FPS;
                case Art.Hand:case Art.Reverse:return FPS*3/2;
                case Art.Bell:case Art.Collapse:case Art.Erase:case Art.HealthRewind:return FPS*2;
                default:return 0;
            }
        }
    }
    public int LastImpact {get{return pattern==Art.Rift?Delay(4):pattern==Art.Collapse?Delay(11):beat;}}
    public int OpeningLeft {
        get{
            int elapsed=age-LastImpact;
            return midnight||elapsed<=0?0:Math.Max(0,OpeningTicks-elapsed+1);
        }
    }
    public bool Exposed {get{return OpeningLeft>0;}}
    public int EndAt {
        get{
            if(Ritual&&interrupted)return age;
            switch(pattern){
                case Art.Sweep:return beat+48*(Passes-1)+35;
                case Art.Ram:case Art.Hand:case Art.Reverse:case Art.Rift:case Art.Collapse:case Art.Erase:case Art.HealthRewind:
                    return LastImpact+OpeningTicks;
                case Art.Bell:return beat+156;
                case Art.Hunt:return beat+66;
                case Art.Chains:return beat+4*FPS;
                case Art.Stop:return beat+32;
                case Art.Feint:return beat+74;
                default:return beat+19;
            }
        }
    }
    public string Tip {
        get{
            if(Ritual)return RitualTip;
            switch(pattern){
                case Art.Ram:return age<beat-RushTicks?"돌진 경로에서 옆으로 이탈":"강타  ·  옆으로 구르기";
                case Art.Summon:return age>=beat?"시계탑 파괴 가능":"손을 들어 시계탑 소환";
                case Art.Hand:return age<44?"시계문 이동  ·  금빛 문을 확인":age<beat?"뿌리 도약  ·  시계판에서 이탈":"착지  ·  반격 기회";
                case Art.Sweep:return age<beat-16?"진자 이동  ·  측면 베기 준비":"바늘을 점프로 넘기";
                case Art.Past:return age<44?"기억의 문  ·  과거 위치로 이동":"3초 전 위치에서 벗어나기";
                case Art.Rift:return "빛나는 선 사이로 이동";
                case Art.Feint:return age<beat?"첫 타를 회피":"반동 돌진  ·  두 번째 원에서 이탈";
                case Art.Bell:return age<beat?"종의 낙하  ·  착지 지점 주의":"파동을 향해 점프";
                case Art.Reverse:return age<62?"탄 사이로 이동":age<beat?"발자취 역행  ·  탄 복귀 준비":"보스로 돌아가는 탄 주의";
                case Art.Hunt:return "잔재 "+(hunt+1).ToString("00")+" 경로 역주행  ·  결속으로 보호";
                case Art.Stop:return TimeStopped?"시간 정지 · 탄 사이로 이동":"탄의 진행 방향 확인";
                case Art.Collapse:return "12시부터 시계 방향으로 폭발";
                case Art.HealthRewind:return age>=beat&&!rewindBlocked?"체력 복구  +"+restoredHP:rewindBlocked?"회복 저지 성공":Stasis?"시간 정지  ·  회복 예정 +"+PotentialHeal:
                    "회복 저지  ·  직접 피해 "+interruptDamage+" / "+InterruptGoal;
                case Art.Erase:return Sheltered?"엄폐 중  ·  발동까지 유지":"즉사  ·  청록 구역으로 이동 / 순간 구르기";
                default:return "";
            }
        }
    }
    public void Practice(Art selected){
        if(!roaming||midnight||practice==selected)return;
        bondLock=0;corruptionTarget=-1;drift=new Point();pose=new BossPose();pattern=Art.None;practice=selected;age=0;rest=25;
        shots.RemoveAll(s=>s.owner==-1);
    }
    const int HuntBeat=104;
    void StartArt(){
        if(stageAtStart!=Stage){stageAtStart=Stage;index=0;}
        Art[] seq=sequences[Stage-1];
        bool allowed=practice!=Art.None&&practice!=Art.HealthRewind&&Stage>=RequiredStage(practice);
        pattern=allowed?practice:seq[index++%seq.Length];
        if(!allowed&&IsRitual(pattern)&&ChooseEcho(Art.Pollute)<0)
            pattern=seq[index++%seq.Length];
        round++;age=0;hunt=-1;anchor=pos;origin=core;facing=(pos-core).Angle;
        ChooseRitual();
        if(pattern==Art.Hunt){
            for(int i=0;i<echoes.Count;i++){
                Echo e=echoes[i];
                if(Active(e)&&e.tape.frames.Count>frame+HuntBeat&&(hunt<0||e.tape.frames.Count>echoes[hunt].tape.frames.Count))hunt=i;
            }
            if(hunt<0)pattern=Art.Past;
        }
        beat=Stage==1?66:Stage==2?54:44;
        switch(pattern){
            case Art.Ram:beat=86;PlanRush();break;
            case Art.Summon:beat=90;landing=SummonSite();break;
            case Art.Hand:beat=86+(round*37)%91;break;
            case Art.Rift:
                // Shift the entire five-line sequence away from the wall.
                anchor=new Point(FitLanes(pos.x,480,672),FitLanes(pos.y,320,432));
                break;
            case Art.Past:
                // At impact this sample will be exactly 180 simulation ticks old.
                beat=Math.Min(180,Math.Max(70,Math.Max(beat,180-frame)));
                anchor=record.frames[frame+beat-180].Pos;break;
            case Art.Feint:beat=40;break;
            case Art.Hunt:beat=HuntBeat;break;
            case Art.Reverse:beat=104;break;
            case Art.Stop:beat=117;break;
            case Art.Collapse:beat=70;break;
            case Art.Erase:beat=210;break;
        }
        if(Ritual)PlanRitual();
        PlanMotion();
        if(pattern==Art.Ram||pattern==Art.Summon||pattern==Art.Collapse||pattern==Art.Rift)
            Play("grind");
    }
    // Smooth only the displayed upper body. The weapon, damage and timing
    // remain on the combat clock even during a quick change of direction.
    void FinishPose(){
        BossPose prev=frame>0?record.frames[frame-1].bossPose:new BossPose();
        if(Exposed){
            // Plant the roots and keep the impact facing even if the player circles.
            float weight=Ease(age-LastImpact,0,8)*Ease(OpeningLeft,0,10);
            pose.exposed=true;
            pose.oriented=prev.oriented;
            pose.heading=prev.heading;
            pose.lean=22*weight;
            pose.coil=.64f*weight;
            return;
        }
        float target=pattern==Art.Ram?facing:pattern==Art.Summon?(landing-core).Angle:(pos-core).Angle;
        if(pattern==Art.Sweep){
            int pass=Math.Max(0,Math.Min(Passes-1,(age-beat+15)/48));
            target=Blade(pass);
        }
        float diff=target-prev.heading;
        float turn=(float)Math.Atan2(Math.Sin(diff),Math.Cos(diff));
        float limit=pattern==Art.Sweep?.15f:.098f;
        float angle=prev.heading+Math.Max(-limit,Math.Min(limit,turn*.34f));
        pose.oriented=true;
        pose.heading=!prev.oriented||prev.vanished?target:(float)Math.Atan2(Math.Sin(angle),Math.Cos(angle));
        pose.arms=prev.arms+Math.Max(-.13f,Math.Min(.13f,pose.arms-prev.arms));
        pose.bank=prev.bank+Math.Max(-3f,Math.Min(3f,pose.bank-prev.bank));
        pose.lean=prev.lean+Math.Max(-3f,Math.Min(3f,pose.lean-prev.lean));
    }
    Point drift;
    void Pursue(int remaining){
        Point delta=pos-core;
        float distance=delta.Length;
        float near=1-Progress((int)distance,125,178);
        float far=Progress((int)distance,185,277);
        float bias=1.32f+.83f*near-1.1f*far;
        float speed=(2.1f+1.8f*far)*Ease(remaining,0,10);
        Point desired=Point.Dir(delta.Angle+(round%2==0?bias:-bias))*speed;
        drift+=(desired-drift)*.28f;
        Point before=core;
        core=Bounds(core+drift,116);
        drift=core-before;
        pose.lean=drift.Length*2;
        pose.bank=(round%2==0?-1:1)*drift.Length*(1-far)*2;
    }
    void StepClock(){
        pose=new BossPose();
        if(TryHealthRewind()){RewindPose();return;}
        if(pattern==Art.HealthRewind&&rewindBlocked&&age<beat)age=beat;
        if(pattern!=Art.None&&age>=EndAt){
            // Heavy moves have already paid their recovery time.
            rest=pattern==Art.Bell?0:OpeningTicks>0?24:Stage==1?66:Stage==2?48:34;
            age=0;pattern=Art.None;corruptionTarget=-1;
        }
        if(pattern==Art.None){
            if(rest-->0){
                int recovery=Stage==1?50:Stage==2?36:27;
                if(round==0 || rest<=recovery)Pursue(rest);
                return;
            }
            drift=new Point();StartArt();
        }else age++;
        if(Exposed){
            if(age==LastImpact+1)Play("chime");
            return;
        }
        // The wave can still reach the far wall after the boss gets up.
        if(pattern==Art.Bell&&age>beat+OpeningTicks)Pursue(EndAt-age);
        else ActMotion();
        if(pattern==Art.Hunt)anchor=echoes[hunt].tape.frames[Math.Min(frame,echoes[hunt].tape.frames.Count-1)].Pos;
        if(age==beat-12)Play("tick");
    }
    bool Inside(Point p,float height){
        float d=(p-core).Length;
        switch(pattern){
            case Art.Hand:return age==beat&&(p-anchor).Length<=HandRadius&&!Obstructed(anchor,p);
            case Art.Past:return age==beat&&(p-anchor).Length<=108&&!Obstructed(anchor,p);
            case Art.Feint:return ((age==beat&&d<=155)||(age==beat+59&&d<=256))&&!Obstructed(core,p);
            case Art.Sweep:
                int pass=(age-beat)/48;
                if(age<beat||pass>=Passes||(age-beat)%48>32||height>=25||d>SweepReach||Obstructed(core,p))return false;
                return Math.Cos((p-core).Angle-Blade(pass))>=Math.Cos(.075+9/Math.Max(d,45));
            case Art.Rift:
                for(int i=0;i<5;i++)if(age==Delay(i)&&Math.Abs((Vertical?p.x:p.y)-Lane(i))<=RiftWidth/2)return true;
                return false;
            case Art.Bell:return age>=beat&&height<25&&Math.Abs((p-landing).Length-WaveRadius)<=12&&!Obstructed(landing,p);
            case Art.Collapse:return age==Delay(Sector(p));
        }
        return false;
    }
    void Strike(){
        if(pattern==Art.Ram){RushStrike();return;}
        if(pattern==Art.Summon){SummonTurret();return;}
        if(pattern==Art.HealthRewind)return;
        if(pattern==Art.Erase){Erase();return;}
        if(Ritual){RitualStrike();return;}
        if(Exposed&&pattern!=Art.Bell)return;
        if(pattern==Art.None){
            if(rest==28&&frame>100){
                Play("volley");
                for(int i=-1;i<=1;i++){
                    Point dir=Point.Dir((pos-core).Angle+i*.27);
                    if(!Obstructed(core,core+dir*48))shots.Add(new Shot{owner=-1,pos=core+dir*48,v=dir*(2.8f*rules.bossSpeed/100)});
                }
            }
            return;
        }
        if(age==beat&&pattern!=Art.Sweep)
            Play(pattern==Art.Bell?"bell":pattern==Art.Reverse?"rewind":pattern==Art.Stop?"freeze":
                 pattern==Art.Rift||pattern==Art.Collapse?"rupture":"slam");
        if(pattern==Art.Feint&&age==beat+59)Play("slam");
        if(pattern==Art.Rift||pattern==Art.Collapse)
            for(int i=1;i<(pattern==Art.Rift?5:12);i++)if(age==Delay(i))Play("land");
        if(pattern==Art.Reverse||pattern==Art.Stop){
            if(age==0||age==23||age==43)Ring(16,facing+age*.022,pattern==Art.Reverse?205:172,pattern);
            if(age==beat&&pattern==Art.Reverse)foreach(Shot s in shots)if(s.owner==-1)s.returning=true;
            return;
        }
        if(pattern==Art.Hunt){
            Echo e=echoes[hunt];
            if(age>=beat&&(age-beat)%30==0&&!e.ended&&e.saved==0){
                if(Obstructed(core,e.body.Pos)){Say("엄폐로 잔재 보호");Play("restore");}
                else if(e.bound){Say("결속으로 잔재 보호");Play("restore");}
                else Interfere(e,false);
            }
            return;
        }
        if(stageAtStart==3&&age==beat-22)Ring(10,facing,125);
        if(Inside(pos,lift))SkillHit();
        if(Stage>=2&&OpeningTicks>0)
            foreach(Echo e in echoes)if(Active(e)&&Inside(e.body.Pos,e.body.lift))Interfere(e,false);
    }
}
}
