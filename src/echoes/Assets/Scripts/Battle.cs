using System;
using System.Collections.Generic;


namespace EchoRoom {
[Serializable]
public class HitPower {
    public int hand=34,sweep=25,past=30,rift=28,bell=35;
    public int feint=26,counter=33,reverse=29,stop=27,collapse=35;
    public int mark=31,bullet=12,charger=16,turret=14,ram=32,lastStand=28;
    public HitPower Copy(){return (HitPower)MemberwiseClone();}
    public int Skill(Art art,bool followUp=false){
        switch(art){
            case Art.Ram:return ram;
            case Art.Hand:return hand;
            case Art.Sweep:return sweep;
            case Art.Past:return past;
            case Art.Rift:return rift;
            case Art.Bell:return bell;
            case Art.Feint:return followUp?counter:feint;
            case Art.Reverse:return reverse;
            case Art.Stop:return stop;
            case Art.Collapse:return collapse;
            case Art.Hunt:return 0; // Interference targets the echo only.
            default:return bullet;
        }
    }
}
[Serializable]
public class Rules {
    public int playerHP=100, bossHP=15000, damage=86, echoDamage=36;
    public int bossDamage=100,enemyDamage=100; // percentages of each move's power
    public HitPower power=new HitPower();
    public static int ScaleHit(int amount,int percent){
        if(amount<=0||percent<=0)return 0;
        return Math.Max(1,(amount*percent+50)/100);
    }
    // Keep the serialized multiplier key for saved rules and existing scenes.
    public float reloadSeconds=1.25f;
    public int rate=3, move=220, weak=5, bossSpeed=100, bondRadius=70;
    public float cooldown=2, interferenceDuration=2, markDuration=5;
    public int rescueMinTime=20, loopDuration=60, returnSeconds=10;
    public bool invincible,autoAim;
    public int knockback=100;
    public Rules Copy(){
        Rules copy=(Rules)MemberwiseClone();
        copy.power=power.Copy();
        return copy;
    }
}
[Serializable]
public struct Point {
    public float x,y;
    public Point(float x,float y){this.x=x; this.y=y;}
    public static Point Dir(double a){return new Point((float)Math.Cos(a),(float)Math.Sin(a));}
    public static Point operator +(Point a,Point b){return new Point(a.x+b.x,a.y+b.y);}
    public static Point operator -(Point a,Point b){return new Point(a.x-b.x,a.y-b.y);}
    public static Point operator *(Point a,float k){return new Point(a.x*k,a.y*k);}
    public float Angle {get{return (float)Math.Atan2(y,x);}}
    public float Length {get{return (float)Math.Sqrt(x*x+y*y);}}
    public Point Clamp(float s){return new Point(Math.Max(s,Math.Min(960-s,x)),Math.Max(s,Math.Min(640-s,y)));}
}
[Serializable]
public struct Frame {
    [NonSerialized] public Gait gait;
    public float x,y,aim,lift,rollAngle;
    public bool tracking;
    public int targetKey;
    public float aimError;
    public Point bossAt;
    public BossPose bossPose;
    public int appearance;
    public Impact impact;
    public int rollFrame;
    public bool fire,dash;
    public int chambers,spent;
    public float reload;
    public bool Loading {get{return reload>0;}}
    public Point Pos {get{return new Point(x,y);}}
    public Frame(Point p,float a,bool shot,bool quick){appearance=1;chambers=spent=0;reload=0;x=p.x;y=p.y;aim=a;fire=shot;dash=quick;tracking=false;targetKey=0;aimError=0;bossAt=Battle.Boss;bossPose=new BossPose();impact=new Impact();lift=rollAngle=0;rollFrame=0;gait=new Gait();}
}
// Derived from recorded samples so old saves and echoes use the same animation.
public struct Gait {
    public const float MaxRunYaw=45f;
    public Point travel,roots,cloth;
    public float cycle,rootCycle,heading,landing,kick,ready,elbow,shoulder,hold,strideYaw,bank;
    public static Gait Start(Frame sample){
        return new Gait{heading=sample.aim,kick=sample.fire?1:0,ready=sample.fire?.34f:0,hold=sample.fire?19:0};
    }
    public static Gait Next(Frame prev,Frame now){
        Gait g=prev.gait;
        Point step=now.Pos-prev.Pos,root=now.bossAt-prev.bossAt;
        bool rolling=now.rollFrame>0;
        if(rolling||now.impact.grade>0&&now.impact.age<=now.impact.SlideTicks||step.Length>14)step=new Point();
        g.travel+=(step-g.travel)*.38f;
        // Cloth continues moving after the feet brake or change direction.
        g.cloth+=(g.travel-g.cloth)*.12f;
        // Face into the run when moving freely. Fold the rear half-plane so
        // backpedalling never wraps the gait across the +/-180 degree seam.
        Point right=Point.Dir(now.aim+Math.PI*.5);
        float side=g.travel.x*right.x+g.travel.y*right.y;
        float forward=g.travel.x*right.y-g.travel.y*right.x;
        float lateral=Math.Max(-1,Math.Min(1,side/3.35f));
        float bearing=(float)(Math.Atan2(side,Math.Abs(forward))*180/Math.PI);
        float running=Math.Min(1,g.travel.Length/2.65f);
        // Turn halfway toward travel. Absorb the small convergence angle
        // from the shoulder camera so both keyboard diagonals look alike.
        float nearest=(float)Math.Round(bearing/45f)*45f;
        float correction=Math.Max(0,Math.Min(1,(6-Math.Abs(bearing-nearest))/3));
        bearing+=(nearest-bearing)*correction;
        float target=rolling||now.impact.Down?0:bearing*(MaxRunYaw/90f)*running;
        // A direction change takes several contact frames. Turn through the
        // forward pose, never flip the mesh or rotate the camera.
        float change=(target-g.strideYaw)*.24f;
        g.strideYaw+=Math.Max(-5f,Math.Min(5f,change));
        float push=((step.x-g.travel.x)*right.x+(step.y-g.travel.y)*right.y)/3.35f;
        float bank=rolling||now.impact.Down?0:Math.Max(-6,Math.Min(6,3.8f*lateral+4*push));
        g.bank+=(bank-g.bank)*.19f;
        if(now.lift==0&&!rolling)g.cycle+=Math.Min(step.Length,5.6f)/(84f*Battle.PilgrimScale);
        if(now.bossPose.vanished||prev.bossPose.vanished||root.Length>32)root=g.roots=new Point();
        g.roots+=(root-g.roots)*.34f;
        if(now.bossPose.height<18)g.rootCycle+=Math.Min(root.Length,7)/98;
        g.landing=prev.lift>0&&now.lift==0?1:Math.Max(0,g.landing-.1f);
        g.shoulder+=(g.elbow-g.shoulder)*.28f;
        g.elbow+=(g.kick-g.elbow)*.43f;
        g.kick=now.fire?Math.Min(1.32f,g.kick+.98f):g.kick*.77f;
        g.hold=rolling?0:now.fire?19:Math.Max(0,g.hold-1);
        float aimWeight=g.hold>0?1:0;
        g.ready+=(aimWeight-g.ready)*(rolling?.35f:aimWeight>0?.34f:.08f);
        float delta=now.aim-g.heading;
        float turn=(float)Math.Atan2(Math.Sin(delta),Math.Cos(delta));
        g.heading+=now.fire?turn:Math.Min(.34f,Math.Max(-.34f,turn*.4f));
        return g;
    }
}
[Serializable]
public class Record {
    public List<Frame> frames=new List<Frame>();
    public void PrepareGait(){
        for(int i=0;i<frames.Count;i++){
            Frame sample=frames[i];
            sample.gait=i==0?Gait.Start(sample):Gait.Next(frames[i-1],sample);
            frames[i]=sample;
        }
    }
    public int effect=-1,damage;
    public string reason="";
}
[Serializable]
public class Archive {
    public bool roaming;
    public int version=1,duration=60;
    public List<Record> records=new List<Record>();
}
public class Echo {
    public Record tape;
    public Frame body,lastAim;
    public readonly List<EchoShot> playback=new List<EchoShot>();
    public int jam,shield,saved;
    public bool ended,failed,bound,fallen;
    public int taint,fallenAge,nextAttack,grace,purified,pulse,cleansing;
    public const int CleanseTicks=48;
    public int fadedAt=-1;
    public const int FadeTicks=46;
    public Echo(Record r){tape=r;lastAim=r.frames[r.frames.Count-1];body=new Frame(Battle.Spawn,0,false,false);}
}
public class Mark {
    public int cell,t;
    public bool done,blocked;
    public float scale;
    public Point Center {get{return Battle.Boss+(new Point(60+cell%8*120,64+cell/8*128)-Battle.Boss)*scale;}}
    public int Index(Point pt){return Cell(Battle.Boss+(pt-Battle.Boss)*(1/scale));}
    public static int Cell(Point p){return (int)p.x/120+(int)p.y/128*8;}
    public Mark(Record r,float size=1){
        scale=size;
        int[] counts=new int[40],sums=new int[40];
        for(int i=0;i<r.frames.Count;i++){
            int c=Index(r.frames[i].Pos);counts[c]++;sums[c]+=i;
        }
        for(int i=1;i<40;i++)if(counts[i]>counts[cell])cell=i;
        t=(int)Math.Round((double)sums[cell]/counts[cell]);
    }
}
public class Enemy {
    public readonly HitPairs pairs=new HitPairs();
    public Point pos;
    public int hp,wait,run,key,firstSeen=-1;
    public readonly Point[] history=new Point[Battle.ReactionTicks+1];
    public float aim;
    public string id;
    public bool Turret {get{return id!="";}}
}
public struct Wave {
    public int f;
    public Point pos;
    public string id;
    public Wave(int s,int x,int y,string name=""){f=s*60;pos=new Point(x,y);id=name;}
}
public class Shot {
    public Point pos,v;
    public Point origin;
    public float lift,bore;
    public bool fresh,returning,support;
    public Art source;
    public int owner; // -1 boss, -2 turret, -3 hostile echo, 0..5 echo, 6 player
    public bool green;
    public Echo seeker;
    public List<Enemy> pierced;
}
public partial class Battle {
    public const int FPS=60;
    // World-space character dimensions; camera distance and boss scale are independent.
    public const float PilgrimScale=.75f;
    public float BodyRadius {get{return roaming?15*PilgrimScale:15;}}
    const double PI=Math.PI;
    public static readonly Point Boss=new Point(480,320),Spawn=new Point(480,560);
    public static readonly Wave[] Waves={
        new Wave(8,80,80,"A"),new Wave(15,46,320),new Wave(15,914,320),
        new Wave(22,880,560,"B"),new Wave(30,450,46),new Wave(30,510,46),new Wave(30,480,594),
        new Wave(35,880,80,"C"),new Wave(42,80,560,"D"),
        new Wave(45,480,46),new Wave(45,480,594),new Wave(45,46,320),new Wave(45,914,320)
    };
    public Rules rules;
    public int frame,hp,maxHP,bossHP,inv,dash,cool,delay,radius,total,phaseAt=-1,noticeUntil;
    public string message="",cause="";
    public bool midnight,phase;
    public int lastHit,hitUntil;
    public int HealthBonus {get{return (int)(Strength(3)*10);}}
    public Point pos=Spawn;
    public float aim,sightOffset;
    public const int JumpTime=40,RollTime=26,JumpCost=20,RollCost=32;
    public const float JumpPeak=52;
    public float stamina=100,lift,rollAngle;
    public int rollFrame,jumpFrame,regenWait,tired;
    public float formation=-1,formationHeading=-(float)PI*.5f;
    public bool Dodging {get{return dash>0||(rollFrame>=3&&rollFrame<=15);}}
    public Frame Body {get{return new Frame(pos,aim,false,Dodging){lift=lift,rollFrame=rollFrame,rollAngle=rollAngle};}}
    public Record record=new Record();
    public List<Echo> echoes=new List<Echo>();
    public List<Mark> marks=new List<Mark>();
    public List<Enemy> enemies=new List<Enemy>();
    public List<Shot> shots=new List<Shot>();
    public int[] contribution=new int[7],buff=new int[ImprintCount];
    public Action<string> sound;
    float dashAngle,next;
    public int Limit {get{return rules.loopDuration*FPS;}}
    public int Loop {get{return echoes.Count+1;}}
    public Battle(Rules config,List<Record> past,bool mobile=false){
        roaming=mobile;
        rules=config;bossHP=rules.bossHP;
        foreach(Record r in past){r.PrepareGait();echoes.Add(new Echo(r));}
        for(int i=Math.Max(0,past.Count-3);i<past.Count;i++)marks.Add(new Mark(past[i],Scale));
        Stats();hp=maxHP;
    }
    void Play(string s){if(sound!=null)sound(s);}
    void Say(string s){message=s;noticeUntil=frame+105;}
    public void Stats(){
        Imprints();
        maxHP=rules.playerHP+HealthBonus;hp=Math.Min(hp,maxHP);
        radius=(int)(rules.bondRadius*(1+.5*Strength(5)));
        delay=Math.Max(9,(int)Math.Round(rules.cooldown*FPS*RecoveryScale));
    }
    public void Apply(Rules r,int player,int boss){
        rules=r;Stats();hp=Math.Min(maxHP,player);bossHP=Math.Min(boss,r.bossHP);hitUntil=0;
        cool=Math.Min(delay,cool);CheckPhase();
        if(Stage<RequiredStage(pattern)){pattern=Art.None;age=0;rest=25;pose=new BossPose();}
        if(Stage==1){
            ResetCorruption();
        }
        foreach(Echo e in echoes)if(e.fallen&&e.fallenAge>=ReturnTicks)TurnBack(e);
        Stats();
    }
    void CheckPhase(){
        if(bossHP*2>rules.bossHP){phase=false;return;}
        if(phase)return;
        phase=true;phaseAt=frame;int i=0;
        marks.Sort((a,b)=>a.t.CompareTo(b.t));
        foreach(Mark m in marks)if(!m.done&&m.t<frame+90)m.t=frame+180*(++i);
        Play("phase");
    }
    public static int[] Choices(int loop){
        if(loop==1)return new[]{7,0,CylinderMark};
        var pool=new List<int>();
        for(int i=0;i<ImprintCount;i++)pool.Add(i);
        uint seed=(uint)(765+493*loop);
        int[] targets=new int[3];
        for(int i=0;i<3;i++){
            seed=unchecked(seed*1664525u+1013904223u);
            int pick=(int)(seed/4294967296.0*pool.Count);
            targets[i]=pool[pick];pool.RemoveAt(pick);
        }
        return targets;
    }
    public static List<Record> Samples(int seconds,bool mobile=false){
        var list=new List<Record>();
        for(int i=0;i<4;i++){
            int duration=new int[]{24,31,40,47}[i];
            Record r=new Record{effect=new int[]{0,7,3,1}[i],reason=duration>=seconds?"timeout":"death"};
            for(int f=0;f<Math.Min(duration,seconds)*FPS;f++){
                double t=f/60.0,k=Math.Min(1,t/2),a=PI/2+k*((i-1.5)*.8+.39*Math.Sin(t*.92+i));
                Point p=Boss+Point.Dir(a)*(float)(240-k*(42+25*Math.Cos(t*1.3+i)));
                int cycle=f%175;
                Frame sample=new Frame(p,(Boss-p).Angle+(float)(Math.Sin(t*2+i)*.12),mobile?cycle<=100&&cycle%20==0:f%15==0||f%15==8,false){tracking=mobile};
                if(mobile){
                    sample.chambers=6;sample.spent=Math.Min(6,cycle/20+1);
                    sample.reload=cycle<=100?0:(cycle-100)/75f;
                }
                r.frames.Add(sample);
            }
            list.Add(r);
        }
        return list;
    }
    public const float RoundSpeed=24f;
    void Fire(Point p,float a,int owner,float lift=0){
        Shot s=new Shot{pos=p,v=Point.Dir(a)*(roaming?RoundSpeed:10),owner=owner,lift=lift};
        if(owner!=6&&roaming)Play("echo");
        if(owner==6){Play("shot");if(buff[2]>0)s.pierced=new List<Enemy>();}
        if(roaming&&owner==6&&frame<record.frames.Count)Launch(s,6,record.frames[frame]);
        else if(roaming&&owner>=0&&owner<echoes.Count&&echoes[owner].saved==0)Launch(s,owner,echoes[owner].body);
        else {s.support=roaming&&owner!=6;shots.Add(s);}
    }
    Point velocity;
    // 143 units total. The roll still lasts 26 ticks with the same dodge window.
    static readonly int[] rollTravel={2,5,7,9,10,11,11,10,10,9,8,7,6,6,5,5,4,4,3,3,2,2,1,1,1,1};
    void Walk(Point move){
        float speed=rules.move/(float)FPS;
        Point desired=move.Length>0?Point.Dir(move.Angle)*speed:new Point();
        Point change=desired-velocity;
        float amount=speed*(jumpFrame>0?.15f:move.Length>0?.28f:.36f);
        velocity=change.Length<=amount?desired:velocity+change*(amount/change.Length);
        Point before=pos;
        pos=Bounds(pos+velocity,42);
        velocity=pos-before;
    }
    void Player(Point move,Point target,bool trigger,bool quick,bool three,bool jump,bool tracking,bool reload=false,bool special=false){
        if(impact.grade!=0&&impact.age==0)rollFrame=0;
        Slide();
        if(inv>0)inv--;if(cool>0)cool--;if(dash>0)dash--;
        if(tired>0)tired--;
        if(jumpFrame>0&&++jumpFrame>=JumpTime){jumpFrame=0;Play("land");}
        if(rollFrame>0&&++rollFrame>RollTime)rollFrame=0;
        if(impact.Down){move=new Point();quick=jump=trigger=false;}
        // Let the leading impulse be visible even against held movement.
        // A non-knockdown still allows immediate fire and an escape roll.
        else if(impact.Toss>0&&impact.age<impact.SlideTicks)move=new Point();
        if(rollFrame==0&&jumpFrame==0&&dash==0){
            if(three&&(quick||jump)){
                int cost=quick?RollCost:JumpCost;
                if(stamina>=cost){
                    stamina-=cost;tired=0;
                    regenWait=(quick?RollTime:JumpTime)+(int)Math.Round(24*RecoveryScale);
                    if(quick){
                        impact=new Impact();
                        rollFrame=1;
                        rollAngle=move.Length>0?move.Angle:(target-pos).Angle;
                        Play("roll");
                    }else{jumpFrame=1;Play("jump");}
                }else{tired=24;Play("empty");}
            }else if(!three&&quick&&cool==0){
                dash=9;cool=delay;dashAngle=move.Length>0?move.Angle:(target-pos).Angle;Play("dash");
            }
        }
        if(regenWait>0)regenWait--;
        else stamina=Math.Min(100,stamina+36f/FPS);
        float t=jumpFrame/(float)JumpTime;
        lift=4*JumpPeak*t*(1-t);
        if(dash>0)pos+=Point.Dir(dashAngle)*20;
        else if(rollFrame>0){
            velocity=new Point();
            pos+=Point.Dir(rollAngle)*rollTravel[rollFrame-1];
        }else if(three&&roaming)Walk(move);
        else if(move.Length>0)pos+=Point.Dir(move.Angle)*(rules.move/60f);
        pos=Bounds(pos,42);
        float separation=48+12*(roaming?PilgrimScale:1);
        if(!InFlight&&(pos-core).Length<separation)pos=core+Point.Dir((pos-core).Angle)*separation;
        if(roaming)pos=OutsideCover(pos,12);
        aim=tracking?(core-pos).Angle:SightHeading(target,roaming?GunSide:0);
        if(roaming&&!midnight)FinishPose();
        Frame body=Body;body.bossAt=core;body.bossPose=pose;body.tracking=tracking;
        if(roaming)Trigger(ref body,trigger,reload,special);
        else body.fire=trigger&&rollFrame==0&&frame>=next;
        if(roaming)CaptureAim(ref body);
        body.gait=frame==0?Gait.Start(body):Gait.Next(record.frames[frame-1],body);
        record.frames.Add(body);
    }
    void Restore(Echo e){e.jam=0;e.shield=60;Play("restore");}
    public void Interfere(Echo e,bool brand){
        if(!Active(e)||e.jam>0||e.shield>0||midnight||e.bound||e.body.dash)return;
        e.jam=(int)Math.Round((brand?rules.markDuration:rules.interferenceDuration)*60);Play("jam");
    }
    void Allies(bool green,float viewAngle){
        foreach(Echo e in echoes){
            if(e.ended||e.saved>0)continue;
            if(e.shield>0)e.shield--;
            if(e.jam>0&&--e.jam==0)Restore(e);
            if(frame<e.tape.frames.Count)e.body=e.tape.frames[frame];
            else{e.body.fire=e.body.dash=false;e.body.lift=e.body.rollFrame=0;e.body.gait=new Gait();}
        }
        Stats();
        foreach(Echo e in echoes){
            if(!Active(e)||bondLock>0){e.bound=false;continue;}
            e.bound=(e.body.Pos-pos).Length<=radius;
            foreach(Echo b in echoes)if(e!=b&&b.tape.effect==6&&Imprinted(b)&&(e.body.Pos-b.body.Pos).Length<=GuardianRange(b))e.bound=true;
            if(e.bound&&e.jam>0)Restore(e);
            if(e.bound&&e.taint>0&&frame%6==0)e.taint--;
        }
        Stats();
        if(!midnight&&frame>=MidnightAt){
            midnightStart=frame;midnightPeriod=150;
            midnight=true;pattern=Art.None;pose=new BossPose();ResetCorruption();shots.RemoveAll(s=>s.owner<0);
            foreach(Echo e in echoes)if(!e.ended&&e.jam>0)Restore(e);
            if(roaming)enemies.Clear();
            Stats();Say("자정   ·   전신 피해 ×"+BossMultiplier(true));Play("bell");
        }
        if(green&&roaming&&!midnight)ShootGreen(viewAngle);
        if(record.frames[frame].fire){
            Fire(pos,aim,6,lift);next=Math.Max(frame-.99f,next)+60f/FireRate;
        }
        for(int i=0;i<echoes.Count;i++){
            Echo e=echoes[i];if(e.ended)continue;
            if(e.fallen){
                HostileFire(e);
                e.playback.Add(new EchoShot{aim=(pos-e.body.Pos).Angle,fire=e.nextAttack-e.fallenAge==FPS/3});
                continue;
            }
            if(roaming){ReplayAim(e,i);continue;}
            if(e.jam>0)continue;
            if(e.saved>0){if((frame-e.saved)%15==0)Fire(e.body.Pos,(core-e.body.Pos).Angle,i);}
            else if(e.body.fire)Fire(e.body.Pos,e.body.aim,i,e.body.lift);
        }
    }
    void Resolve(){
        foreach(Echo e in echoes){
            if(e.saved>0||e.ended||frame+1<e.tape.frames.Count)continue;
            e.fadedAt=frame+1;
            bool corrupted=e.fallen;
            if(corrupted){
                e.fallen=false;
                shots.RemoveAll(s=>s.owner==-3&&s.seeker==e);
            }
            bool eligible=e.tape.reason=="death"&&e.tape.frames.Count>=rules.rescueMinTime*60;
            e.bound=false;
            if(eligible&&!corrupted&&e.jam==0){e.saved=frame+1;e.body.lift=0;e.body.rollFrame=0;e.body.dash=false;Say("잔재 구원 성공");Play("bell");}
            else{e.ended=true;e.failed=eligible;if(eligible)Say("잔재 구원 실패");}
        }
        Stats();
    }
    public double BossMultiplier(bool player){
        if(midnight)return 2+Strength(8);
        if(!Exposed)return 1;
        if(pattern==Art.HealthRewind)return 5;
        return rules.weak*(player?1+.4*Strength(1):1);
    }
    bool FriendlyHit(Shot s){
        if(s.owner==6){
            if(HitRitual(s))return true;
            foreach(Echo e in echoes)if(e.fallen&&(s.pos-e.body.Pos).Length<=20&&!Obstructed(s.pos,e.body.Pos)){
                e.purified+=rules.damage;
                if(e.purified>=CleanseCost)TurnBack(e);
                return true;
            }
        }
        // Legacy rapid-fire tapes and rescued sigils have no reload gaps.
        int baseDamage=s.owner==6?rules.damage:s.support?Rules.ScaleHit(rules.echoDamage,28):rules.echoDamage;
        foreach(Enemy e in enemies){
            if(e.hp<=0||(s.pos-e.pos).Length>=(e.Turret?20:16)||roaming&&Obstructed(s.pos,e.pos)||(s.pierced!=null&&s.pierced.Contains(e)))continue;
            bool linked;
            e.hp-=Damage(s,baseDamage,1,e.pairs,out linked);
            if(s.owner==6)Play(e.hp<=0?"crit":"armor");
            if(s.pierced==null)return true;s.pierced.Add(e);
        }
        if(bossHP<=0||pose.vanished||(s.pos-core).Length>51||roaming&&Obstructed(s.pos,core))return false;
        bool paired;
        int damage=Math.Min(bossHP,Damage(s,baseDamage,BossMultiplier(s.owner==6),bossPairs,out paired));
        if(damage>0)RecordBossHit(s,paired);
        bossHP-=damage;total+=damage;contribution[s.owner]+=damage;
        if(s.owner==6&&!interrupted&&age<=beat&&(pattern==Art.Pollute||pattern==Art.Invert)){
            castHP-=damage;if(castHP<=0)CancelRitual();
        }
        if(s.owner==6){record.damage+=damage;InterruptHeal(damage);}
        CheckPhase();return true;
    }
    bool Hurt(string source,int power,Point direction,bool minion=false){
        int damage=Rules.ScaleHit(power,minion?rules.enemyDamage:rules.bossDamage);
        if(damage<=0||Dodging||inv>0||grace>0||rules.invincible)return false;
        lastHit=Math.Min(hp,damage);hitUntil=frame+48;
        Recoil(direction,damage);
        cause=source;hp-=lastHit;inv=60;Play("hurt");return true;
    }
    bool EnemyHit(Shot s){
        // Replayed routes cannot react to stray bullets or minions.
        if(!roaming)foreach(Echo e in echoes)if(Active(e)&&!e.body.dash&&(s.owner!=-1||e.body.lift<21)&&(s.pos-e.body.Pos).Length<15){
            Interfere(e,false);return true;
        }
        if(Dodging||(s.owner!=-2&&lift>=21)||(s.pos-pos).Length>=BodyRadius||roaming&&Obstructed(s.pos,pos))return false;
        if(s.owner==-3){Hurt("타락한 잔재",7,s.v);return true;}
        if(s.owner==-1){
            Art skill=s.returning?Art.Reverse:s.source;
            SkillHurt(skill==Art.None?"보스 탄막":ArtNames[(int)skill],rules.power.Skill(skill),s.v,skill);
        }else Hurt("포탑",rules.power.turret,s.v,true);
        return true;
    }
    void MoveShots(bool friendly){
        int write=0;
        for(int i=0;i<shots.Count;i++){
            Shot s=shots[i];
            if(s.owner==-3&&!s.seeker.fallen)continue;
            if((s.owner>=0)==friendly&&!FrozenShot(s)){
                if(s.fresh&&AtBarrel(s,friendly))continue;
                if(s.returning){
                    if((s.pos-core).Length<52)continue;
                    s.v=Point.Dir((core-s.pos).Angle)*s.v.Length;
                }
                // Sweep the faster revolver round in short sections. Check
                // cover before each hit and stop as soon as the round is spent.
                int steps=roaming&&friendly&&!s.green?Math.Max(1,(int)Math.Ceiling(s.v.Length/6)):1;
                Point step=s.v*(1f/steps);
                bool spent=false;
                for(int n=0;n<steps;n++){
                    if(roaming&&Obstructed(s.pos,s.pos+step)){spent=true;break;}
                    s.pos+=step;
                    if(s.green&&GreenHit(s)){spent=true;break;}
                    if(Math.Abs(s.pos.x-480)>480*Scale-Wall||Math.Abs(s.pos.y-320)>320*Scale-Wall){spent=true;break;}
                    if(!s.green&&(friendly?FriendlyHit(s):EnemyHit(s))){spent=true;break;}
                }
                if(spent)continue;
                s.lift=Math.Max(0,s.lift-4);
            }
            shots[write++]=s;
        }
        shots.RemoveRange(write,shots.Count-write);
    }
    void Ring(int count,double angle,float speed,Art source=Art.None){
        if(roaming)Play("volley");
        float step=speed*rules.bossSpeed/6000f*(phase?1.15f:1f);
        for(int i=0;i<count;i++){
            Point d=Point.Dir(angle+2*PI*i/count);
            if(!roaming||!Obstructed(core,core+d*48))shots.Add(new Shot{owner=-1,pos=core+d*48,v=d*step,source=source});
        }
    }
    void Attacks(){
        int f=frame;
        double a=PI/2+frame*PI/360;
        if(roaming)Strike();
        else if(f>=2400){
            if((f-2400)%42==0)Ring(24,(f-2400)/42*PI/24,190);
            int n=(int)Math.Round((f-2400)/7.2);
            if(Math.Round(n*7.2)==f-2400)Ring(3,a+n*PI/20,185);
        }else if(f>=1200){
            if((f-1200)%6==0)Ring(2,a+(f-1200)/6*PI/20,170);
            if((f-1200)%180==0)Ring(12,a,150);
        }else if(f>=180&&f%60==0)Ring(16,(f-180)/60*PI/16,150);
        if(!roaming)for(int i=0;i<Waves.Length;i++){
            Wave w=Waves[i];
            if(w.f==f)enemies.Add(new Enemy{key=i+2,id=w.id,pos=Map(w.pos),hp=w.id==""?40:120,wait=w.id==""?0:72});
        }
        foreach(Enemy enemy in enemies){
            Point target=pos;
            if(!roaming)foreach(Echo e in echoes)if(Active(e)&&(enemy.pos-e.body.Pos).Length<(enemy.pos-target).Length)target=e.body.Pos;
            Point delta=target-enemy.pos;
            if(enemy.run==0)enemy.aim=delta.Angle;
            if(enemy.Turret){
                if(--enemy.wait<=0){
                    Play("turret");enemy.wait=72;shots.Add(new Shot{owner=-2,origin=enemy.pos,pos=enemy.pos,v=Point.Dir(enemy.aim)*(260f/60)});
                }
            }else{
                float speed=1.5f;
                if(enemy.run>0){enemy.run--;speed=7;}
                else if(enemy.wait>0){speed=0;if(--enemy.wait==0)enemy.run=30;}
                else if(delta.Length<200){enemy.wait=30;speed=0;}
                enemy.pos=Bounds(enemy.pos+Point.Dir(enemy.aim)*speed,44);
                if(lift<25&&(enemy.pos-pos).Length<21)Hurt("돌진충",rules.power.charger,Point.Dir(enemy.aim),true);
                if(!roaming)foreach(Echo e in echoes)if(e.body.lift<25&&(enemy.pos-e.body.Pos).Length<21)Interfere(e,false);
            }
        }
        MoveShots(false);
    }
    void Brands(){
        int seals=buff[9]+enhanced[9];
        foreach(Mark m in marks)if(m.blocked)seals--;
        foreach(Mark m in marks)if(!m.done&&m.t==frame){
            m.done=true;
            if(seals>0){seals--;m.blocked=true;Say("기억의 낙인 봉인");continue;}
            if(m.Index(pos)==m.cell)Hurt("기억의 낙인",rules.power.mark,pos-m.Center);
            foreach(Echo e in echoes)if(m.Index(e.body.Pos)==m.cell)Interfere(e,true);
            Play("phase");
        }
    }
    // Simulation clock is independent of camera projection and display refresh rate.
    public string Tick(Point motion,Point target,bool fire,bool quick,bool three=false,bool jump=false,bool tracking=false,bool cleanse=false,bool reload=false){
        if(InCut)return "";
        if(roaming&&!midnight)StepClock();
        // Age advances for the ritual alone. Freeze the loop clock and tape cursors
        // together, so no recorded movement, shot, dodge or timed event is skipped.
        if(Stasis)return "";
        hpHistory[frame%hpHistory.Length]=bossHP;
        UpdateEchoTimers();
        if(roaming)foreach(Enemy enemy in enemies){
            if(enemy.firstSeen<0)enemy.firstSeen=frame;
            enemy.history[frame%enemy.history.Length]=enemy.pos;
        }
        // Preserve the view direction for a forward roll even with auto-aim active.
        bool special=cleanse&&!impact.Down&&roaming&&!midnight&&greenWait==0;
        Player(motion,target,fire&&!special,quick,three,jump,tracking,reload,special);
        Allies(special,SightHeading(target,roaming?GunSide:0));MoveShots(true);
        enemies.RemoveAll(e=>e.hp<=0);
        if(bossHP>0){if(!midnight)Attacks();if(phase&&(!roaming||!midnight))Brands();}
        if(roaming&&midnight&&bossHP>0)LastStand();
        if(roaming)RecoilPose();
        if(roaming||impact.grade>0||midnight){
            Frame sample=record.frames[frame];
            sample.impact=impact;sample.bossPose=pose;
            if(bossHP>0)form=Math.Max(form,Stage);
            sample.appearance=form;
            if(impact.grade>0&&frame>0)sample.gait=Gait.Next(record.frames[frame-1],sample);
            record.frames[frame]=sample;
            // A boot plants every half gait cycle. No clicks when idle, sliding or airborne.
            if(roaming&&frame>0&&sample.lift==0&&sample.rollFrame==0&&sample.impact.grade==0){
                Frame prev=record.frames[frame-1];
                if(prev.lift==0&&prev.rollFrame==0&&(int)(sample.gait.cycle*2)>(int)(prev.gait.cycle*2))Play("step");
            }
        }
        Resolve();frame++;if(grace>0)grace--;
        if((Limit-frame)%(Limit-frame>600?60:Limit-frame>240?30:15)==0)Play("tick");
        record.reason=bossHP<=0?"win":hp<=0?"death":frame>=Limit?"timeout":"";
        return record.reason;
    }
}
}

