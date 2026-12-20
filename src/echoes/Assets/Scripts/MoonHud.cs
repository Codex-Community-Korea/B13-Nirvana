using UnityEngine;
namespace EchoRoom {
public partial class EchoGame {
    const int Night=0x081321,Ice=0xb5ddf4,Rose=0xf09b93,Sage=0x91d8c8;
    static readonly string[] phases={"","I","II","III"};
    static readonly string[] skillKeys={"E","SPACE","SHIFT"};
    static readonly string[] skillNames={"정화탄","점프","구르기"};

    void Paper(){LakeBatch(Texture2D.whiteTexture);}
    static void StrokeLine(float x,float y,float a,float b,float thick,Color ink){
        float d=Mathf.Sqrt((a-x)*(a-x)+(b-y)*(b-y));
        if(d<.001f)return;
        float u=(b-y)*thick*.5f/d,v=(x-a)*thick*.5f/d;
        GL.Color(ink);
        GL.Vertex3(x-u,y-v,0);GL.Vertex3(x+u,y+v,0);
        GL.Vertex3(a+u,b+v,0);GL.Vertex3(a-u,b-v,0);
    }
    static void Shade(float x,float y,float w,float h,int color,float strength,bool horizontal=false){
        GL.Color(Ink(color,strength));GL.Vertex3(x,y,0);
        if(horizontal)GL.Color(Ink(color,0));
        GL.Vertex3(x+w,y,0);
        GL.Color(Ink(color,0));GL.Vertex3(x+w,y+h,0);
        if(horizontal)GL.Color(Ink(color,strength));
        GL.Vertex3(x,y+h,0);
    }
    static void Ring(float x,float y,float r,float thickness,Color ink,float part=1,float start=0){
        int n=Mathf.CeilToInt(80*Mathf.Clamp01(part));
        float a=start*Mathf.PI*2,delta=part*Mathf.PI*2/Mathf.Max(1,n);
        float inner=Mathf.Max(0,r-thickness);
        GL.Color(ink);
        float u=Mathf.Sin(a),v=-Mathf.Cos(a);
        for(int i=0;i<n;i++){
            GL.Vertex3(x+u*inner,y+v*inner,0);GL.Vertex3(x+u*r,y+v*r,0);
            a+=delta;u=Mathf.Sin(a);v=-Mathf.Cos(a);
            GL.Vertex3(x+u*r,y+v*r,0);GL.Vertex3(x+u*inner,y+v*inner,0);
        }
    }
    static void Bezel(float x,float y,float r){
        Ring(x,y,r,r,Ink(Night,.80f));
        Ring(x,y,r,1.25f,Ink(Gold,.88f));
        Ring(x,y,r-4,1,Ink(Gold,.38f));
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6,dx=Mathf.Sin(a),dy=-Mathf.Cos(a);
            Jewel(x+dx*(r-4),y+dy*(r-4),i%3==0?2.5f:1,i%3==0?2.5f:1,Ink(Gold,.86f));
        }
    }
    static void Gauge(float x,float y,float w,float size,float ratio,int color,float chip=0){
        LakeBox(x-2,y-2,w+4,size+4,Ink(Night,.91f));
        LakeBox(x,y,w,size,Ink(0x354054,.88f));
        if(chip>ratio)LakeBox(x,y,w*Mathf.Clamp01(chip),size,Ink(Pearl,.75f));
        float len=w*Mathf.Clamp01(ratio);
        LakeBox(x,y,len,size,Ink(color));
        Shade(x,y+size,len,size*-1,0x0b0b24,.51f);
        LakeBox(x,y,len,1,Ink(Pearl,.47f));
        LakeBox(x-2,y-2,w+4,1,Ink(Gold,.69f));
        LakeBox(x-2,y+size+1,w+4,1,Ink(Gold,.46f));
    }
    void Words(string s,float x,float y,int size,int color,int align=0,bool numberFont=false,float space=0){
        LakeLetters(numberFont?lakeSerif:typeface,s,x,y,size,space,color,align);
    }
    void Vitals(Battle b){
        Paper();
        Bezel(60,63,34);
        // Crescent and a single star, shared with the title's lunar clock.
        Ring(57,64,18,18,Ink(Gold));
        Ring(63,58,17,17,Ink(Night));
        Spark(69,55,7,.97f);
        Gauge(103,47,236,10,b.hp/(float)b.maxHP,b.hp*10<=b.maxHP*3?0xfe5858:0xdd7475,
              b.frame<b.hitUntil?(b.hp+b.lastHit)/(float)b.maxHP:0);
        Gauge(103,83,199,6,b.stamina/100,b.tired>0?Rose:Sage);
        Jewel(343,52,4,4,Ink(Gold));Jewel(306,86,4,4,Ink(Gold));
        GL.End();
        Words("체력",102,32,15,Pearl,-1);
        Words(b.hp+" / "+b.maxHP,339,31,19,Pearl,1,true);
        Words("스태미나",102,70,14,Silver,-1);
        Words(Mathf.FloorToInt(b.stamina).ToString(),302,70,16,Sage,1,true);
        if(b.frame<b.hitUntil)Words("−"+b.lastHit,355,52,18,Rose,-1,true);
        if(b.impact.Down)Words("넘어짐",105,109,15,Rose,-1);
        else if(b.tired>0)Words("스태미나 부족",105,109,15,Rose,-1);
        else if(rules.invincible)Words("무적",105,109,15,Gold,-1);
    }
    void WardenBar(Battle b,float mid){
        bool opening=b.Exposed||b.midnight;
        float x=mid-258;
        Paper();
        Gauge(x,61,516,8,b.bossHP/(float)rules.bossHP,opening?0xffcf75:0xd89d75);
        for(int side=-1;side<=1;side+=2){
            float edge=mid+side*265;
            Jewel(edge,65,8,6,Ink(Gold));Jewel(edge,65,5,3.5f,Ink(Night));
            Spark(edge+side*13,65,4,.9f);
        }
        Filigree(mid,36,56,88,.72f);
        GL.End();
        LakeLetters(lakeKorean,"크로노 이터",mid,35,24,2,Pearl);
        if(opening)Words(phases[b.VisibleForm]+(b.midnight?"   자정":"   반격 기회")+"  ×"+b.BossMultiplier(true),x,39,16,Gold,-1);
        else Words("PHASE   "+phases[b.VisibleForm],x,39,16,Gold,-1,true,1);
        Words(b.bossHP.ToString("N0")+" / "+rules.bossHP.ToString("N0"),x+516,39,17,Pearl,1,true);
    }
    void Timepiece(Battle b,float right){
        float x=right-65,y=61;
        int ticks=Mathf.Max(0,b.Limit-b.frame),sec=Mathf.CeilToInt(ticks/60f);
        int ink=b.midnight?Rose:b.Stasis?Ice:Pearl;
        Paper();
        Bezel(x,y,36);
        Ring(x,y,40,2,Ink(ink,.88f),ticks/(float)b.Limit);
        float a=b.frame*(Mathf.PI*2/3600);
        StrokeLine(x,y,x+22*Mathf.Sin(a),y-22*Mathf.Cos(a),1.8f,Ink(ink));
        StrokeLine(x,y,x-12,y-8,2,Ink(Gold));
        Jewel(x,y,3,3,Ink(Gold));
        GL.End();
        string timer=ticks<=600?(Mathf.Ceil(ticks/6f)*.1f).ToString("0.0")+"s":
            (sec/60).ToString("00")+":"+(sec%60).ToString("00");
        Words(timer,x-57,51,36,ink,1,true,1);
        Words("LOOP   "+b.Loop.ToString("00")+" / 07",x-57,85,15,Gold,1,true,1);
        if(b.Stasis)Words("시간 정지",x-56,111,15,Ice,1);
    }
    void EchoList(Battle b){
        if(b.echoes.Count==0)return;
        int active=0;
        foreach(Echo e in b.echoes)if(!e.ended)active++;
        Paper();
        Shade(0,121,320,38+b.echoes.Count*36,Night,.78f,true);
        LakeBox(33,152,199,1,Ink(Gold,.6f));
        GL.End();
        Words("잔재   "+active+" / "+b.echoes.Count,34,135,16,Gold,-1);
        if(b.bondLock>0)Words("결속 차단 "+(b.bondLock/60f).ToString("0.0"),232,135,14,Rose,1);
        for(int i=0;i<b.echoes.Count;i++){
            Echo e=b.echoes[i];
            float y=171+36*i;
            bool saved=e.saved>0;
            int tint=e.ended?0xa4a8b5:saved?Gold:e.fallen?0xff8084:e.jam>0?0xcea7f2:e.pulse>0||e.bound?Sage:e.taint>0?Rose:Ice;
            int left=Mathf.Max(0,b.ReturnTicks-e.fallenAge);
            string state=e.ended?(e.failed?"구원 실패":"소멸"):saved?"구원":
                e.fallen?"타락 "+(left/60f).ToString("0.0")+"초":
                e.jam>0?"간섭 "+(e.jam/60f).ToString("0.0")+"초":
                e.pulse>0?"정화":e.taint>0?"오염 "+e.taint+"%":e.bound?"결속":e.body.Loading?"장전":"재생";
            Paper();
            Jewel(44,y,14,14,Ink(tint,.74f));Jewel(44,y,12.5f,12.5f,Ink(Night));
            if(!e.ended&&!saved){
                float fraction=e.fallen?left/(float)b.ReturnTicks:1-b.frame/(float)Mathf.Max(1,e.tape.frames.Count);
                LakeBox(65,y+14,167,2,Ink(0x5b6070,.6f));
                LakeBox(65,y+14,167*Mathf.Clamp01(fraction),2,Ink(tint));
                if(e.fallen)LakeBox(65,y+10,167*Mathf.Clamp01(e.purified/(float)Battle.CleanseCost),2,Ink(Sage));
                else if(e.taint>0)LakeBox(65,y+10,167*Mathf.Clamp01(e.taint*.01f),2,Ink(Rose));
            }
            GL.End();
            Words((i+1).ToString(),44,y,15,tint,0,true);
            Words(e.tape.effect<0?"잔재":Names[e.tape.effect],65,y,16,e.ended?Silver:Pearl,-1);
            Words(state,232,y,16,tint,1);
        }
    }
    void Compass(Battle b,float x,float y){
        Paper();
        Bezel(x,y,64);
        Ring(x,y,31,1,Ink(Silver,.18f));
        LakeBox(x-55,y,110,1,Ink(Silver,.16f));LakeBox(x,y-55,1,110,Ink(Silver,.16f));
        const float fac=.098f;
        Vector2 Map(Point p){
            Point offset=(p-Battle.Boss)*(fac/b.Scale);
            return new Vector2(x+offset.x,y+offset.y);
        }
        void Dot(Point p,float r,int color){
            Vector2 q=Map(p);
            Jewel(q.x,q.y,r,r,Ink(color));
        }
        if(b.roaming)foreach(Cover c in Battle.Covers)Dot(c.center,3,0x8d8a84);
        foreach(Enemy e in b.enemies)Dot(e.pos,3,Rose);
        foreach(Shot s in b.shots)if(s.owner<0)Dot(s.pos,1.1f,0xe09573);
        foreach(Echo e in b.echoes)if(!e.ended)Dot(e.body.Pos,2.8f,e.fallen?Rose:e.saved>0?Gold:Ice);
        if(!b.pose.vanished){Dot(b.core,6,0xff816e);Dot(b.core,2,Pearl);}
        Vector2 p=Map(b.pos);
        Point dir=Forward(yaw);
        StrokeLine(p.x,p.y,p.x+dir.x*10,p.y+dir.y*10,2,Ink(Gold));
        Dot(b.pos,4.2f,Pearl);
        GL.End();
    }
    void Cylinder(Battle b,float right,float bottom){
        int count=b.Capacity,n=b.Ammo;
        float x=right-183,y=bottom-61;
        int tint=n<=1&&!b.Reloading?Rose:Gold;
        Paper();
        for(int i=0;i<count;i++){
            float dx=x-(count-i-.5f)*Mathf.Min(16,220f/count);
            float r=Mathf.Min(4.7f,77f/count);
            Color c=Ink(i<n?tint:0x626578);
            LakeBox(dx-r*.68f,y-9,r*1.36f,6,c);LakeBox(dx-r,y-5,r*2,12,c);
            LakeBox(dx-r,y+8,r*2,2,c);
            if(i<n)LakeBox(dx-r*.58f,y-4,1.4f,10,Ink(Pearl,.76f));
        }
        if(b.Reloading)Gauge(x-184,y+18,184,2,b.LoadProgress,Sage);
        GL.End();
        Words(n.ToString("00"),x-55,y-38,36,Pearl,1,true);
        Words("/  "+count.ToString("00"),x-2,y-36,21,Silver,1,true);
        string info=b.Reloading?(b.rollFrame>0?"장전 대기":"장전  "+b.LoadSeconds.ToString("0.0")+"초"):
            n<count?"R   장전":"리볼버";
        Words(info,x-1,y+34,15,Pearl,1);
        if(autoAim)Words("자동 조준",x-108,y-36,15,Ice,1);
    }
    void Abilities(Battle b,float bottom){
        bool freeze=b.Stasis||b.impact.Down,roll=b.rollFrame>0,jump=b.jumpFrame>0;
        if(faces==null)MakeFaces();
        for(int i=0;i<3;i++){
            float x=66+92*i,y=bottom-88;
            bool locked=freeze||roll||(i==0?b.midnight||!b.roaming:jump);
            int cost=i==1?Battle.JumpCost:Battle.RollCost;
            float amount=i==0?1-b.greenWait/(float)Battle.GreenDelay:b.stamina/cost;
            bool ready=!locked&&amount>=1;
            int tint=ready?(i==0?Sage:Gold):0x9daabc;
            Paper();
            Ring(x,y,26,26,Ink(Night,.86f));
            Ring(x,y,28,1.8f,Ink(tint),locked?0:Mathf.Clamp01(amount));
            GL.End();
            LakeBatch(faces[i]);
            LakeBox(x-29,y-29,58,58,Ink(tint));
            GL.End();
            string name=i==0&&b.midnight?"봉인":i==0&&b.greenWait>0?
                (Mathf.Ceil(b.greenWait/6f)*.1f).ToString("0.0")+"초":skillNames[i];
            Words(name,x,y+43,16,ready?Pearl:Silver);
            Words(skillKeys[i],x,y+66,14,tint,0,true,1);
        }
    }
}
}

