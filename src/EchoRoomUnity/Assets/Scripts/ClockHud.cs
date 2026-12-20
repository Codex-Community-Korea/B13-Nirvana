using UnityEngine;
namespace EchoRoom {
public partial class EchoGame {
    // Four etched faces share the same transparent 60-notch rim. Bake these
    // once so ticking the dial does not rebuild textures during play.
    Texture2D[] faces;
    static float Stroke(Vector2 q,float x,float y,float u,float v){
        Vector2 p=new Vector2(x,y),d=new Vector2(u-x,v-y);
        return (q-p-d*Mathf.Clamp01(Vector2.Dot(q-p,d)/d.sqrMagnitude)).magnitude;
    }
    static bool Etching(int id,Vector2 q){
        float x=Mathf.Abs(q.x),y=q.y;
        Vector2 half=new Vector2(x,y);
        if(id==0)return Stroke(half,0,25,9,10)<2||Stroke(half,9,10,9,-13)<2||
            Stroke(half,0,-18,10,-18)<2||Stroke(half,0,-4,16,1)<1.6f||
            Stroke(q,0,4,0,-11)<1.6f;
        if(id==1)return Stroke(half,0,22,16,5)<2.6f||Stroke(half,0,6,13,-7)<2.2f||
            Stroke(half,0,-6,0,-20)<1.6f||Stroke(half,9,-14,17,-19)<1.3f;
        if(id==2)return Mathf.Abs(q.magnitude-16)<2.2f&&(y<0||q.x<0||q.x>14)||
            Stroke(q,0,8,11,16)<2.4f||Stroke(q,11,16,0,24)<2.4f||
            Stroke(q,-6,-6,6,6)<2||Stroke(q,-8,-23,8,-23)<1.4f;
        return Mathf.Abs(q.magnitude-20)<1.4f||Stroke(q,0,-5,0,24)<2||
            Stroke(q,-5,-3,14,8)<2||q.magnitude<4||Stroke(half,12,-18,17,-24)<1.6f;
    }
    void MakeFaces(){
        faces=new Texture2D[4];
        for(int i=0;i<4;i++){
            Texture2D tex=faces[i]=new Texture2D(128,128,TextureFormat.RGBA32,true);
            tex.hideFlags=HideFlags.HideAndDontSave;
            Color32[] colors=new Color32[128*128];
            for(int j=0;j<colors.Length;j++){
                Vector2 q=new Vector2(j%128-63.5f,j/128-63.5f);
                float r=q.magnitude,angle=Mathf.Atan2(q.x,q.y);
                float arc=Mathf.Abs(Mathf.Repeat(angle*6/Mathf.PI+.5f,1)-.5f);
                bool crown=Mathf.Abs(q.x)+Mathf.Abs(q.y)<63&&Mathf.Max(Mathf.Abs(q.x),Mathf.Abs(q.y))>52;
                if(r>54&&!crown)continue;
                float value=.10f+Mathf.Clamp01((q.y+44)/88)*.085f;
                if(r>36)value=.24f;
                if(crown||r>51||Mathf.Abs(r-34)<1.1f)value=.74f;
                if(r>38&&r<50&&arc<.054f)value=.95f;
                if(r<31&&Etching(i,q))value=1;
                colors[j]=new Color(value,value,value,1);
            }
            tex.SetPixels32(colors);tex.Apply(true,true);
        }
    }
    void ReleaseFaces(){
        if(faces==null)return;
        foreach(var tex in faces)Release(tex);
        faces=null;
    }
    void Crest(float x,float y,int id,int color,float progress){
        if(Event.current.type!=EventType.Repaint)return;
        if(faces==null)MakeFaces();
        GUI.color=Ink(color);
        GUI.DrawTexture(new Rect(x-32,y-32,64,64),faces[id]);
        GUI.color=Color.white;
        float angle=Mathf.Clamp01(progress)*Mathf.PI*2;
        for(int i=0;i<36&&i*Mathf.PI/18<angle;i++){
            float a=i*Mathf.PI/18;
            Fill(x+Mathf.Sin(a)*22-1,y-Mathf.Cos(a)*22-1,2,2,color);
        }
        Fill(x+Mathf.Sin(angle)*26-2,y-Mathf.Cos(angle)*26-2,4,4,Light);
    }
    void Skill(float x,float y,int id,string key,string name,string state,int ink,float amount){
        Crest(x,y,id,ink,amount);
        Fill(x-32,y+25,64,20,0x382832);Fill(x-32,y+44,64,1,ink);
        Center(x-40,y+17,80,key,14,Light);
        Center(x-46,y+41,92,name,16,Light);
        Center(x-46,y+62,92,state,15,ink);
    }
    void AmmoDisplay(Battle b){
        int count=b.Capacity,rounds=b.Ammo;
        float x=804,y=height-122;
        int gold=0xffcf88,ink=b.Reloading?Yellow:rounds<=1?Hot:gold;
        Fill(x,y,272,89,0x150f1c,.90f);
        Fill(x,y,272,1,0x916e54);
        Fill(x+12,y+85,248,2,0x5e4341);
        Text(x+15,y+6,90,rounds.ToString("00"),30,ink);
        Text(x+61,y+9,72,"/  "+count.ToString("00"),18,Muted);
        string state=b.impact.Down?"기상 중":b.Stasis?"시간 정지":b.Reloading?b.rollFrame>0?"장전 대기":"장전  "+b.LoadSeconds.ToString("0.00")+"초":
            rounds==count?"리볼버":"R   장전";
        Text(x+110,y+8,146,state,17,ink,TextAnchor.MiddleRight);
        float spacing=244f/count;
        for(int i=0;i<count;i++){
            float u=x+14+(i+.5f)*spacing;
            int tint=i<rounds?ink:0x695362;
            float half=Mathf.Min(6.5f,spacing*.32f);
            Fill(u-half*.5f,y+47,half,3,tint);
            Fill(u-half*.8f,y+50,half*1.6f,4,tint);
            Fill(u-half,y+55,2*half,14,tint);
            Fill(u-half,y+71,2*half,3,tint);
            if(i<rounds)Fill(u-half*.52f,y+55,1.6f,13,Light);
        }
        if(b.Reloading)Fill(x+12,y+84,248*b.LoadProgress,3,Yellow);
    }
    void SkillRow(Battle b,float y){
        bool freeze=b.Stasis||b.impact.Down,roll=b.rollFrame>0,jump=b.jumpFrame>0;
        Fill(1124,y-38,288,1,0x785343);
        Fill(1124,y-38,44,1,Blue);Fill(1368,y-38,44,1,Blue);
        bool locked=b.midnight||freeze||roll||!b.roaming;
        string state=b.midnight?"자정 봉인":freeze?(b.impact.Down?"기상 중":"정지"):roll?"회피 중":!b.roaming?"잠김":
            b.greenWait>0?(Mathf.Ceil(b.greenWait/6f)*.1f).ToString("0.0")+"초":"준비";
        Skill(1170,y,0,"E","정화탄",state,locked?Muted:b.greenWait>0?Blue:Green,locked?0:1-b.greenWait/(float)Battle.GreenDelay);
        for(int i=1;i<=2;i++){
            int cost=i==1?Battle.JumpCost:Battle.RollCost;
            bool enough=b.stamina>=cost;
            float fill=freeze?0:jump?b.jumpFrame/(float)Battle.JumpTime:roll?b.rollFrame/(float)Battle.RollTime:b.stamina/cost;
            string hint=freeze?(b.impact.Down?"기상 중":"정지"):jump?"공중":roll?"구르기 중":enough?"소모 "+cost:"부족 "+Mathf.CeilToInt(cost-b.stamina);
            Skill(1170+i*98,y,i,i==1?"SPACE":"SHIFT",i==1?"점프":"구르기",hint,freeze||jump||roll?Muted:enough?Blue:Hot,fill);
        }
    }
    void CastBar(float y,string title,string detail,float meter,int tint){
        float frac=Mathf.Clamp01(meter);
        Fill(286,y-10,530,62,0x180f1c,.93f);
        Fill(292,y-10,518,1,0x956e52);
        Fill(344,y+48,462,2,0x5e4341);
        Fill(344,y+48,462*frac,2,tint);
        for(int j=0;j<=12;j++)Fill(344+38.5f*j,y+45,1,6,j<=12*frac?tint:0x845c4c);
        Crest(316,y+20,3,tint,frac);
        Text(354,y-11,446,title,16,Blue);
        Text(354,y+12,453,detail,17,tint);
    }
}
}
