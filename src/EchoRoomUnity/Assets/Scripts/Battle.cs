using System;
using System.Collections.Generic;


namespace EchoRoom {
[Serializable]
public class Rules {
    public int playerHP=3, bossHP=15000, damage=10, bossDamage=1, enemyDamage=1, echoDamage=10;
    public int rate=8, move=220, weak=5, bossSpeed=100, bondRadius=70;
    public float cooldown=2, interferenceDuration=2, markDuration=5;
    public int rescueMinTime=20, loopDuration=60;
    public bool invincible;
    public Rules Copy(){return (Rules)MemberwiseClone();}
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
    public float x,y,aim,lift,rollAngle;
    public bool tracking;
    public Point bossAt;
    public BossPose bossPose;
    public int rollFrame;
    public bool fire,dash;
    public Point Pos {get{return new Point(x,y);}}
    public Frame(Point p,float a,bool shot,bool quick){x=p.x;y=p.y;aim=a;fire=shot;dash=quick;tracking=false;bossAt=Battle.Boss;bossPose=new BossPose();lift=rollAngle=0;rollFrame=0;}
}
[Serializable]
public class Record {
    public List<Frame> frames=new List<Frame>();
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
    public Frame body;
    public int jam,shield,saved;
    public bool ended,failed,bound;
    public Echo(Record r){tape=r;body=new Frame(Battle.Spawn,0,false,false);}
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
    public Point pos;
    public int hp,wait,run;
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
    public float lift;
    public bool returning;
    public int owner; // -1 boss, -2 turret, 0..5 echo, 6 player
    public List<Enemy> pierced;
}
public partial class Battle {
    public const int FPS=60;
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
    public Point pos=Spawn,weak;
    public float aim;
    public const int JumpTime=40,RollTime=26,JumpCost=20,RollCost=32;
    public const float JumpPeak=52;
    public float stamina=100,lift,rollAngle;
    public int rollFrame,jumpFrame,regenWait,tired;
    public bool Dodging {get{return dash>0||(rollFrame>=3&&rollFrame<=15);}}
    public Frame Body {get{return new Frame(pos,aim,false,Dodging){lift=lift,rollFrame=rollFrame,rollAngle=rollAngle};}}
    public Record record=new Record();
    public List<Echo> echoes=new List<Echo>();
    public List<Mark> marks=new List<Mark>();
    public List<Enemy> enemies=new List<Enemy>();
    public List<Shot> shots=new List<Shot>();
    public int[] contribution=new int[7],buff=new int[10];
    public Action<string> sound;
    float dashAngle,next;
    public int Limit {get{return rules.loopDuration*FPS;}}
    public int Loop {get{return echoes.Count+1;}}
    public Battle(Rules config,List<Record> past,bool mobile=false){
        roaming=mobile;
        rules=config;bossHP=rules.bossHP;
        foreach(Record r in past)echoes.Add(new Echo(r));
        for(int i=Math.Max(0,past.Count-3);i<past.Count;i++)marks.Add(new Mark(past[i],Scale));
        Stats();hp=maxHP;weak=Boss+new Point(0,49);
    }
    void Play(string s){if(sound!=null)sound(s);}
    void Say(string s){message=s;noticeUntil=frame+105;}
    public void Stats(){
        Array.Clear(buff,0,buff.Length);
        foreach(Echo e in echoes)if(!e.ended&&e.jam==0&&e.tape.effect>=0)buff[e.tape.effect]++;
        maxHP=rules.playerHP+buff[3];hp=Math.Min(hp,maxHP);
        radius=(int)(rules.bondRadius*(1+.5*buff[5]));
        delay=Math.Max(9,(int)Math.Round(rules.cooldown*FPS*Math.Pow(.6,buff[4])));
    }
    public void Apply(Rules r,int player,int boss){
        rules=r;Stats();hp=Math.Min(maxHP,player);bossHP=Math.Min(boss,r.bossHP);
        cool=Math.Min(delay,cool);CheckPhase();
    }
    void CheckPhase(){
        if(bossHP*2>rules.bossHP){phase=false;return;}
        if(phase)return;
        phase=true;phaseAt=frame;int i=0;
        marks.Sort((a,b)=>a.t.CompareTo(b.t));
        foreach(Mark m in marks)if(!m.done&&m.t<frame+90)m.t=frame+180*(++i);
        Say(marks.Count>0?"…기억났다.":"…너는 처음부터 혼자였군.");Play("phase");
    }
    public static int[] Choices(int loop){
        var pool=new List<int>{0,1,2,3,4,5,6,7,8,9};uint seed=(uint)(765+493*loop);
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
            Record r=new Record{effect=new int[]{0,5,3,1}[i],reason=duration>=seconds?"timeout":"death"};
            for(int f=0;f<Math.Min(duration,seconds)*FPS;f++){
                double t=f/60.0,k=Math.Min(1,t/2),a=PI/2+k*((i-1.5)*.8+.39*Math.Sin(t*.92+i));
                Point p=Boss+Point.Dir(a)*(float)(240-k*(42+25*Math.Cos(t*1.3+i)));
                r.frames.Add(new Frame(p,(Boss-p).Angle+(float)(Math.Sin(t*2+i)*.12),f%15==0||f%15==8,false){tracking=mobile});
            }
            list.Add(r);
        }
        return list;
    }
    void Fire(Point p,float a,int owner,float lift=0){
        Shot s=new Shot{pos=p,v=Point.Dir(a)*10,owner=owner,lift=lift};
        if(owner==6){Play("shot");if(buff[2]>0)s.pierced=new List<Enemy>();}
        shots.Add(s);
    }
    void Player(Point move,Point target,bool trigger,bool quick,bool three,bool jump,bool tracking){
        if(inv>0)inv--;if(cool>0)cool--;if(dash>0)dash--;
        if(tired>0)tired--;
        if(jumpFrame>0&&++jumpFrame>=JumpTime){jumpFrame=0;Play("land");}
        if(rollFrame>0&&++rollFrame>RollTime)rollFrame=0;
        if(rollFrame==0&&jumpFrame==0&&dash==0){
            if(three&&(quick||jump)){
                int cost=quick?RollCost:JumpCost;
                if(stamina>=cost){
                    stamina-=cost;tired=0;
                    regenWait=(quick?RollTime:JumpTime)+(int)Math.Round(24*Math.Pow(.6,buff[4]));
                    if(quick){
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
            // Fast push-off, then a short vulnerable recovery.
            float speed=rollFrame<=2?3:rollFrame<=11?10:rollFrame<=19?5:1;
            pos+=Point.Dir(rollAngle)*speed;
        }else if(move.Length>0)pos+=Point.Dir(move.Angle)*(rules.move/60f);
        pos=Bounds(pos,42);
        if(!InFlight&&(pos-core).Length<60)pos=core+Point.Dir((pos-core).Angle)*60;
        aim=((tracking?core:target)-pos).Angle;
        Frame body=Body;body.bossAt=core;body.bossPose=pose;body.tracking=tracking;
        body.fire=trigger&&rollFrame==0&&frame>=next;
        record.frames.Add(body);
    }
    void Restore(Echo e){e.jam=0;e.shield=60;Play("restore");}
    public void Interfere(Echo e,bool brand){
        if(e.ended||e.saved>0||e.jam>0||e.shield>0||midnight||e.bound||e.body.dash)return;
        e.jam=(int)Math.Round((brand?rules.markDuration:rules.interferenceDuration)*60);Play("jam");
    }
    void Allies(){
        foreach(Echo e in echoes){
            if(e.ended||e.saved>0)continue;
            if(e.shield>0)e.shield--;
            if(e.jam>0&&--e.jam==0)Restore(e);
            e.body=e.tape.frames[frame];
        }
        Stats();
        foreach(Echo e in echoes){
            if(e.ended||e.saved>0)continue;
            e.bound=(e.body.Pos-pos).Length<=radius;
            foreach(Echo b in echoes)if(e!=b&&!b.ended&&b.jam==0&&b.tape.effect==6&&(e.body.Pos-b.body.Pos).Length<=rules.bondRadius)e.bound=true;
            if(e.bound&&e.jam>0)Restore(e);
        }
        Stats();
        if(!midnight&&frame>=Limit-(8+2*buff[7])*60){
            midnight=true;pattern=Art.None;pose=new BossPose();shots.RemoveAll(s=>s.owner<0);
            foreach(Echo e in echoes)if(!e.ended&&e.jam>0)Restore(e);
            Stats();Say("자정   ·   코어 노출   ×"+(2+buff[8]));Play("bell");
        }
        weak=midnight?core:core+Point.Dir(PI/2+frame*PI/360)*49;
        if(record.frames[frame].fire){
            Fire(pos,aim,6,lift);next=Math.Max(frame-.99f,next)+60f/(rules.rate*(1+.25f*buff[0]));
        }
        for(int i=0;i<echoes.Count;i++){
            Echo e=echoes[i];if(e.ended||e.jam>0)continue;
            if(e.saved>0){if((frame-e.saved)%15==0)Fire(e.body.Pos,(core-e.body.Pos).Angle,i);}
            else if(e.body.fire)Fire(e.body.Pos,roaming&&e.body.tracking?(core-e.body.Pos).Angle:e.body.aim,i,e.body.lift);
        }
    }
    void Resolve(){
        foreach(Echo e in echoes){
            if(e.saved>0||e.ended||frame+1<e.tape.frames.Count)continue;
            bool eligible=e.tape.reason=="death"&&e.tape.frames.Count>=rules.rescueMinTime*60;
            e.bound=false;
            if(eligible&&e.jam==0){e.saved=frame+1;e.body.lift=0;e.body.rollFrame=0;e.body.dash=false;Say("잔재 구원 성공");Play("bell");}
            else{e.ended=true;e.failed=eligible;if(eligible)Say("잔재 구원 실패");}
        }
        Stats();
    }
    bool FriendlyHit(Shot s){
        int baseDamage=s.owner==6?rules.damage:rules.echoDamage;
        foreach(Enemy e in enemies){
            if(e.hp<=0||(s.pos-e.pos).Length>=(e.Turret?20:16)||(s.pierced!=null&&s.pierced.Contains(e)))continue;
            e.hp-=baseDamage;if(s.pierced==null)return true;s.pierced.Add(e);
        }
        if(pose.vanished)return false;
        bool critical=(s.pos-weak).Length<(midnight?46:16);
        Point d=s.pos-core;
        if(!critical&&(d.Length>51||(midnight&&d.x*s.v.x+d.y*s.v.y<0)))return false;
        double scale=critical?rules.weak*(1+(s.owner==6?.4*buff[1]:0)):1;
        int damage=Math.Min(bossHP,(int)Math.Floor(baseDamage*scale*(midnight?2+buff[8]:1)+.5));
        bossHP-=damage;total+=damage;contribution[s.owner]+=damage;
        if(s.owner==6){record.damage+=damage;if(critical)Play("crit");}
        CheckPhase();return true;
    }
    void Hurt(string source,int damage){
        if(damage<=0||Dodging||inv>0||rules.invincible)return;
        cause=source;hp=Math.Max(0,hp-damage);inv=60;Play("hurt");
    }
    bool EnemyHit(Shot s){
        foreach(Echo e in echoes)if(!e.ended&&e.saved==0&&!e.body.dash&&(s.owner!=-1||e.body.lift<21)&&(s.pos-e.body.Pos).Length<15){
            Interfere(e,false);return true;
        }
        if(Dodging||(s.owner==-1&&lift>=21)||(s.pos-pos).Length>=15)return false;
        if(s.owner==-1)Hurt("보스 탄막",rules.bossDamage);else Hurt("포탑",rules.enemyDamage);
        return true;
    }
    void MoveShots(bool friendly){
        int write=0;
        for(int i=0;i<shots.Count;i++){
            Shot s=shots[i];
            if((s.owner>=0)==friendly&&!FrozenShot(s)){
                if(s.returning){
                    if((s.pos-core).Length<52)continue;
                    s.v=Point.Dir((core-s.pos).Angle)*s.v.Length;
                }
                s.pos+=s.v;s.lift=Math.Max(0,s.lift-4);
                if(Math.Abs(s.pos.x-480)>480*Scale-Wall||Math.Abs(s.pos.y-320)>320*Scale-Wall)continue;
                if(friendly?FriendlyHit(s):EnemyHit(s))continue;
            }
            shots[write++]=s;
        }
        shots.RemoveRange(write,shots.Count-write);
    }
    void Ring(int count,double angle,float speed){
        float step=speed*rules.bossSpeed/6000f*(phase?1.15f:1f);
        for(int i=0;i<count;i++){
            Point d=Point.Dir(angle+2*PI*i/count);
            shots.Add(new Shot{owner=-1,pos=core+d*48,v=d*step});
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
        foreach(Wave w in Waves)if(w.f==f)
            enemies.Add(new Enemy{id=w.id,pos=Map(w.pos),hp=w.id==""?40:120,wait=w.id==""?0:72});
        foreach(Enemy enemy in enemies){
            Point target=pos;
            foreach(Echo e in echoes)if(!e.ended&&e.saved==0&&(enemy.pos-e.body.Pos).Length<(enemy.pos-target).Length)target=e.body.Pos;
            Point delta=target-enemy.pos;
            if(enemy.run==0)enemy.aim=delta.Angle;
            if(enemy.Turret){
                if(--enemy.wait<=0){
                    enemy.wait=72;shots.Add(new Shot{owner=-2,pos=enemy.pos,v=Point.Dir(enemy.aim)*(260f/60)});
                }
            }else{
                float speed=1.5f;
                if(enemy.run>0){enemy.run--;speed=7;}
                else if(enemy.wait>0){speed=0;if(--enemy.wait==0)enemy.run=30;}
                else if(delta.Length<200){enemy.wait=30;speed=0;}
                enemy.pos=Bounds(enemy.pos+Point.Dir(enemy.aim)*speed,44);
                if(lift<25&&(enemy.pos-pos).Length<21)Hurt("돌진충",rules.enemyDamage);
                foreach(Echo e in echoes)if(e.body.lift<25&&(enemy.pos-e.body.Pos).Length<21)Interfere(e,false);
            }
        }
        MoveShots(false);
    }
    void Brands(){
        int seals=buff[9];
        foreach(Mark m in marks)if(m.blocked)seals--;
        foreach(Mark m in marks)if(!m.done&&m.t==frame){
            m.done=true;
            if(seals>0){seals--;m.blocked=true;Say("기억의 낙인 봉인");continue;}
            if(m.Index(pos)==m.cell)Hurt("기억의 낙인",rules.bossDamage);
            foreach(Echo e in echoes)if(m.Index(e.body.Pos)==m.cell)Interfere(e,true);
            Play("phase");
        }
    }
    // Simulation clock is independent of camera projection and display refresh rate.
    public string Tick(Point motion,Point target,bool fire,bool quick,bool three=false,bool jump=false,bool tracking=false){
        if(roaming&&!midnight)StepClock();
        // Preserve the view direction for a forward roll even with auto-aim active.
        Player(motion,target,fire,quick,three,jump,tracking);Allies();MoveShots(true);
        enemies.RemoveAll(e=>e.hp<=0);
        if(bossHP>0){if(!midnight)Attacks();if(phase&&(!roaming||!midnight))Brands();}
        Resolve();frame++;
        if((Limit-frame)%(Limit-frame>600?60:Limit-frame>240?30:15)==0)Play("tick");
        record.reason=bossHP<=0?"win":hp<=0?"death":frame>=Limit?"timeout":"";
        return record.reason;
    }
}
}

