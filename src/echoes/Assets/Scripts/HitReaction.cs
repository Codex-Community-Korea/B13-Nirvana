using System;

namespace EchoRoom {
// Stored with each sample so recorded recoil moves with the original shot,
// independent of the direction in which an echo is aiming in this loop.
[Serializable]
public struct Impact {
    public int grade,age,damage;
    // Stored on the hit, since the boss can switch actions before landing.
    // Older recordings and ordinary bullets retain their original response.
    public Art skill;
    public bool finisher;
    public float Force {
        get{
            if(finisher)return 1.8f;
            switch(skill){
                case Art.Ram:return 2.1f;
                case Art.Hand:return 1.82f;
                case Art.Bell:return 1.65f;
                case Art.Feint:return Fall?1.55f:1.34f;
                case Art.Sweep:return 1.86f;
                case Art.Collapse:return 1.5f;
                case Art.Past:case Art.Rift:return 1.43f;
                case Art.Stop:case Art.Reverse:return 1.16f;
                default:return 1;
            }
        }
    }
    public float Toss {
        get{
            if(damage==0||Force<=1||grade<2)return 0;
            float arc=skill==Art.Hand?24:skill==Art.Bell?19:skill==Art.Ram?15:Fall?12:finisher?10:5;
            return arc*Math.Min(1.15f,damage/32f);
        }
    }
    public bool Fall {get{return grade==3&&damage>=30;}}
    public bool Down {get{return Fall&&age<29;}}
    public float angle;
    public int SlideTicks {get{return 3+grade*4+(Toss>0?4:0);}}
    public int Duration {get{return Fall?36:7+grade*6;}}
    public bool Valid {get{return damage>=0&&damage<=10000&&grade>=0&&grade<=3&&age>=0&&age<Duration&&Math.Abs(angle)<=3.142f;}}
    public float Distance {get{return Math.Min(102,BaseDistance*Force);}}
    float BaseDistance {
        get{
            if(damage==0)return grade==3?43:grade==2?23:9;
            if(damage<15)return 3+damage*3f/7;
            if(damage<30)return 11+(damage-15)*1.2f;
            return Math.Min(65,39+(damage-30)*2);
        }
    }
}
public partial class Battle {
    public Impact impact;

    void Recoil(Point direction,int damage){
        if(!roaming)return;
        if(direction.Length<.001f)direction=pos-core;
        int grade=damage>=30?3:damage>=15?2:1;
        impact=new Impact{angle=direction.Angle,grade=grade,damage=rules.knockback>0?damage:0};
        if(impact.Fall){
            // A launch on the way up starts the descending part of the same arc.
            if(jumpFrame>0)jumpFrame=Math.Max(jumpFrame,JumpTime-jumpFrame);
            rollFrame=0;
        }
        velocity=new Point();
    }
    void Slide(){
        if(impact.grade==0)return;
        if(++impact.age>=impact.Duration){impact=new Impact();return;}
        int ticks=impact.SlideTicks;
        if(impact.age>ticks||rules.knockback==0)return;
        // Integrate a decelerating slide in small steps, resolving wall and cover
        // contact independently of the player's movement and walking velocity.
        float weight=(2*(ticks-impact.age)+1)/(float)(ticks*ticks);
        Point delta=Point.Dir(impact.angle)*(impact.Distance*weight*rules.knockback*.01f);
        int n=Math.Max(1,(int)Math.Ceiling(delta.Length/4));
        for(int i=0;i<n;i++)pos=Bounds(pos+delta*(1f/n),42);
    }
    bool SkillHurt(string name,int power,Point dir,Art skill,bool final=false){
        if(!Hurt(name,power,dir))return false;
        if(impact.damage>0){impact.skill=skill;impact.finisher=final;}
        return true;
    }
    void SkillHit(){
        Point away=pos-core;
        switch(pattern){
            case Art.Hand:case Art.Past:away=pos-anchor;break;
            case Art.Bell:away=pos-landing;break;
            case Art.Collapse:away=pos-Boss;break;
            case Art.Rift:
                for(int i=0;i<5;i++)if(age==Delay(i)){
                    float offset=(Vertical?pos.x:pos.y)-Lane(i);
                    float sign=offset<0?-1:1;
                    away=Vertical?new Point(sign,0):new Point(0,sign);
                }
                break;
            case Art.Sweep:
                float signOfSwing=((age-beat)/48)%2==0?1:-1;
                away=new Point(-away.y,away.x)*signOfSwing+away*.35f;
                break;
        }
        if(away.Length<.01f)away=pos-core;
        if(away.Length<.01f)away=Point.Dir(facing);
        SkillHurt(ArtNames[(int)pattern],rules.power.Skill(pattern,age>beat),away,pattern);
    }
}
}
