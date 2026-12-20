using System;

namespace EchoRoom {
public enum Art { None, Hand, Sweep, Reverse, Past, Rift, Feint, Bell, Hunt, Stop, Collapse }

public partial class Battle {
    public readonly bool roaming;
    public float Scale {get{return roaming?1.5f:1;}}
    public float Wall {get{return 32*Scale;}}
    public Point core=Boss,anchor,origin;
    public Point Map(Point p){return Boss+(p-Boss)*Scale;}
    Point Bounds(Point p,float inset){
        if(!roaming)return p.Clamp(inset);
        float x=720-inset-16,y=480-inset-16;
        return new Point(480+Math.Max(-x,Math.Min(x,p.x-480)),320+Math.Max(-y,Math.Min(y,p.y-320)));
    }
    public int Stage {get{return bossHP*5<=rules.bossHP?3:bossHP*2<=rules.bossHP?2:1;}}
    public Art pattern,practice;
    public int age,beat,hunt=-1;
    public float facing;
    int stageAtStart=1,index,rest=78,round;
    public static readonly string[] ArtNames={"추격","멈춰진 초침","시계 베기","시간 역행","과거의 처형","시간 균열","가짜 빈틈","종말의 종","잔재 사냥","시간 정지","시계 붕괴"};
    static readonly Art[][] sequences={
        new[]{Art.Hand,Art.Sweep,Art.Past,Art.Rift,Art.Bell},
        new[]{Art.Feint,Art.Hunt,Art.Stop,Art.Sweep,Art.Rift,Art.Hand,Art.Past,Art.Bell},
        new[]{Art.Reverse,Art.Collapse,Art.Feint,Art.Stop,Art.Hunt,Art.Sweep,Art.Bell,Art.Rift}
    };
    public const float SweepReach=270,HandRadius=114,RiftWidth=52;
    public float WaveRadius {get{return Math.Max(0,age-beat)*11;}}
    public bool TimeStopped {get{return pattern==Art.Stop&&age>=54&&age<beat;}}
    public bool FrozenShot(Shot s){return TimeStopped||(pattern==Art.Reverse&&age>=62&&age<beat&&s.owner==-1);}
    public float Blade(int pass){
        float k=Math.Max(0,Math.Min(1,(age-beat-pass*48)/32f));
        return facing+(pass==0?1:-1)*(k*3.6f-1.8f);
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
    public int EndAt {
        get{
            switch(pattern){
                case Art.Sweep:return beat+48*(Passes-1)+35;
                case Art.Reverse:return beat+97;
                case Art.Rift:return Delay(4)+15;
                case Art.Bell:return beat+156;
                case Art.Hunt:return beat+66;
                case Art.Stop:return beat+32;
                case Art.Feint:return beat+74;
                case Art.Collapse:return Delay(11)+14;
                default:return beat+19;
            }
        }
    }
    public string Tip {
        get{
            switch(pattern){
                case Art.Hand:return "바닥 원이 차기 전에 이탈";
                case Art.Sweep:return "바늘을 점프로 넘기";
                case Art.Past:return "3초 전 위치에서 벗어나기";
                case Art.Rift:return "빛나는 선 사이로 이동";
                case Art.Feint:return age<beat+30?"첫 타를 회피":"추가타 주의 · 구르기";
                case Art.Bell:return "파동을 향해 점프";
                case Art.Reverse:return age<62?"탄 사이로 이동":age<beat?"곧 역행":"보스로 돌아가는 탄 주의";
                case Art.Hunt:return "잔재 "+(hunt+1).ToString("00")+" 옆에서 결속";
                case Art.Stop:return TimeStopped?"시간 정지 · 탄 사이로 이동":"탄의 진행 방향 확인";
                case Art.Collapse:return "12시부터 시계 방향으로 폭발";
                default:return "";
            }
        }
    }
    public void Practice(Art selected){
        if(!roaming||midnight||practice==selected)return;
        pattern=Art.None;practice=selected;age=0;rest=25;
        shots.RemoveAll(s=>s.owner==-1);
    }
    void StartArt(){
        if(stageAtStart!=Stage){stageAtStart=Stage;index=0;}
        Art[] seq=sequences[Stage-1];
        pattern=practice!=Art.None?practice:seq[index++%seq.Length];
        round++;age=0;hunt=-1;anchor=pos;origin=core;facing=(pos-core).Angle;
        if(pattern==Art.Hunt){
            for(int i=0;i<echoes.Count;i++){
                Echo e=echoes[i];
                if(!e.ended&&e.saved==0&&e.tape.frames.Count>frame+80&&(hunt<0||e.tape.frames.Count>echoes[hunt].tape.frames.Count))hunt=i;
            }
            if(hunt<0){pattern=Art.Past;if(practice==Art.Hunt)Say("남은 잔재 없음 · 과거의 처형으로 전환");}
        }
        beat=Stage==1?66:Stage==2?54:44;
        switch(pattern){
            case Art.Hand:beat=60+(round*37)%121;break;
            case Art.Rift:
                // Shift the entire five-line sequence away from the wall.
                anchor=new Point(FitLanes(pos.x,480,672),FitLanes(pos.y,320,432));
                break;
            case Art.Past:
                // At impact this sample will be exactly 180 simulation ticks old.
                beat=Math.Min(180,Math.Max(beat,180-frame));
                anchor=record.frames[frame+beat-180].Pos;break;
            case Art.Feint:beat=40;break;
            case Art.Hunt:beat=78;break;
            case Art.Reverse:beat=104;break;
            case Art.Stop:beat=117;break;
            case Art.Collapse:beat=70;break;
        }
        Play("phase");
    }
    void Pursue(float speed){
        Point delta=pos-core;
        float bias=delta.Length>225?0.22f:delta.Length<145?2.12f:1.3f;
        core=Bounds(core+Point.Dir(delta.Angle+(round%2==0?bias:-bias))*speed,116);
    }
    void StepClock(){
        if(pattern!=Art.None&&age>=EndAt){
            rest=Stage==1?66:Stage==2?48:34;
            age=0;pattern=Art.None;
        }
        if(pattern==Art.None){
            if(rest-->0){
                Pursue((pos-core).Length>280?3.9f:2.1f);
                return;
            }
            StartArt();
        }else age++;
        if(pattern==Art.Hand){
            // Hold the warning in place. Commit to its location during the final 14 ticks.
            float k=Math.Max(0,Math.Min(1,1+(age-beat)/14f));
            float travel=Math.Max(0,(anchor-origin).Length-66);
            core=Bounds(origin+Point.Dir(facing)*(travel*k*k),116);
        }else if(pattern==Art.Past||pattern==Art.Rift||pattern==Art.Hunt||pattern==Art.Collapse||pattern==Art.Stop||pattern==Art.Reverse){
            Pursue(Stage==3?2.4f:1.55f);
        }else if(pattern==Art.Sweep&&age<beat-20){
            Pursue(2.6f);facing=(pos-core).Angle;
        }else if(pattern==Art.Feint&&age<beat+26)Pursue(3.1f);
        if(pattern==Art.Hunt)anchor=echoes[hunt].tape.frames[Math.Min(frame,echoes[hunt].tape.frames.Count-1)].Pos;
        if(age==beat-12)Play("tick");
    }
    bool Inside(Point p,float height){
        float d=(p-core).Length;
        switch(pattern){
            case Art.Hand:return age==beat&&(p-anchor).Length<=HandRadius;
            case Art.Past:return age==beat&&(p-anchor).Length<=108;
            case Art.Feint:return (age==beat&&d<=155)||(age==beat+59&&d<=256);
            case Art.Sweep:
                int pass=(age-beat)/48;
                if(age<beat||pass>=Passes||(age-beat)%48>32||height>=25||d>SweepReach)return false;
                return Math.Cos((p-core).Angle-Blade(pass))>=Math.Cos(.075+9/Math.Max(d,45));
            case Art.Rift:
                for(int i=0;i<5;i++)if(age==Delay(i)&&Math.Abs((Vertical?p.x:p.y)-Lane(i))<=RiftWidth/2)return true;
                return false;
            case Art.Bell:return age>=beat&&height<25&&Math.Abs(d-WaveRadius)<=12;
            case Art.Collapse:return age==Delay(Sector(p));
        }
        return false;
    }
    void Strike(){
        if(pattern==Art.None){
            if(rest==28&&frame>100){
                for(int i=-1;i<=1;i++){
                    Point dir=Point.Dir((pos-core).Angle+i*.27);
                    shots.Add(new Shot{owner=-1,pos=core+dir*48,v=dir*(2.8f*rules.bossSpeed/100)});
                }
            }
            return;
        }
        if(age==beat)Play(pattern==Art.Bell?"bell":"land");
        if(pattern==Art.Reverse||pattern==Art.Stop){
            if(age==0||age==23||age==43)Ring(16,facing+age*.022,pattern==Art.Reverse?205:172);
            if(age==beat&&pattern==Art.Reverse)foreach(Shot s in shots)if(s.owner==-1)s.returning=true;
            return;
        }
        if(pattern==Art.Hunt){
            Echo e=echoes[hunt];
            if(age>=beat&&(age-beat)%30==0&&!e.ended&&e.saved==0){
                if(e.bound){Say("결속으로 잔재 보호");Play("restore");}
                else Interfere(e,false);
            }
            return;
        }
        if(stageAtStart==3&&age==beat-22)Ring(10,facing,125);
        if(Inside(pos,lift))Hurt(ArtNames[(int)pattern],rules.bossDamage);
        foreach(Echo e in echoes)if(!e.ended&&e.saved==0&&Inside(e.body.Pos,e.body.lift))Interfere(e,false);
    }
}
}
