using UnityEngine;
namespace EchoRoom {
public partial class EchoGame {
    const string HiddenTitle="단 한 번의 새벽";
    const string AloneLine="“……너는 처음부터 혼자였군.”";
    static readonly string[] stageWords={
        "“네게 허락된 시간은 여기까지다.”",
        "“잊고 있던 네 얼굴이 떠오르는구나.”",
        "“내가 멈추면, 너의 내일도 끝난다.”"
    };
    static readonly string[] soloStory={
        "일곱 번의 기회가 있었다.\n내가 쓴 건 단 한 번이었다.",
        "뒤를 돌아보았다. 재 위에는 내 발자국만 남아 있었다.\n나는 처음으로, 남은 시간을 세지 않고 걸었다."
    };
    bool freshRun,hiddenWin;
    bool SoloClear {get{return freshRun&&training==Art.None&&game!=null&&game.Loop==1&&
        game.bossHP<=0&&game.record.reason=="win";}}
    int musicStage,spokenStage;
    float speechTime;
    void BeginEncounter(){
        hiddenWin=false;
        musicStage=spokenStage=1;
        speechTime=0;
    }
    void EnterStage(int stage){
        // Rewind can heal across a phase boundary. Do not repeat its entrance.
        if(stage<=musicStage)return;
        musicStage=stage;Score(stage);
    }
    void AdvanceDialogue(float dt){
        speechTime+=dt;
        if(spokenStage<musicStage&&speechTime>=2.5f){
            spokenStage++;
            speechTime=0;
        }
    }
    void StageSubtitle(){
        if(spokenStage<1||speechTime>3.75f)return;
        float a=Mathf.Clamp01(speechTime*6)*Mathf.Clamp01((3.75f-speechTime)*3);
        if(a<=0)return;
        float x=221,y=height-137,w=572;
        Fill(x,y,w,103,0x0f0a0c,.9f*a);
        Fill(x,y,w,1,0xc79055,a);
        Fill(x,y+102,w,1,0x846046,a);
        Fill(x+105,y+24,79,1,0x91683e,a);Fill(x+w-184,y+24,79,1,0x91683e,a);
        Color old=GUI.color;
        GUI.color=new Color(1,1,1,a);
        Center(x,y+7,w,"크로노 이터     ·     "+(spokenStage==1?"I":spokenStage==2?"II":"III"),17,Blue);
        Text(x,y+35,w,stageWords[spokenStage-1],26,Light,TextAnchor.MiddleCenter,54);
        GUI.color=old;
    }
    void SoloDial(float age,float fade){
        // Six unused chances go dark. The first remains lit until the cut.
        float y=height*.42f;
        for(int k=0;k<60;k++){
            float angle=k*Mathf.PI/30;
            float size=k%5==0?4:2;
            Fill(720+Mathf.Sin(angle)*133-size/2,y-Mathf.Cos(angle)*133-size/2,size,size,Blue,fade*.64f);
        }
        for(int i=0;i<7;i++){
            float a=i*2*Mathf.PI/7;
            float l=i==0?1:Mathf.Clamp01((4.5f-.51f*i-age)*2);
            float x=720+Mathf.Sin(a)*105,z=y-Mathf.Cos(a)*105;
            for(int r=17;r>1;r-=3)Fill(x-r,z-r,2*r,2*r,Yellow,l*fade*.055f);
            Fill(x-4,z-4,8,8,Light,l*fade);
        }
        Text(500,y-46,440,"Ⅰ",59,Blue,TextAnchor.MiddleCenter,88);
    }
}
}
