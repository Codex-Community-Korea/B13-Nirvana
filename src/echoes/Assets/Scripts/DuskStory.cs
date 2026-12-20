using UnityEngine;

namespace EchoRoom {
public partial class EchoGame {
    // The four pictures, captions and eight tracks are the team's assets
    // from B13-Nirvana prototype ad6d26f. Dawn and the epilogue are new.
    static readonly string[] scoreNames={
        "01-Dusk-of-Time-Intro","Phase-01-Chrono-Eater-128BPM","Phase-02-Awakening-132BPM",
        "Phase-03-Fractured-Time-136BPM","Phase-04-Hybrid-140BPM","Phase-05-Guitar-Awakening-144BPM",
        "Phase-06-Guitar-Rage-152BPM","Phase-07-Final-Hour-160BPM"
    };
    static readonly string[] storyLines={
        "어느 날, 세상의 시간이 사라졌다.\n태양은 지지 않았고, 새로운 내일도 찾아오지 않았다.",
        "숲의 끝에는 세상의 시간을 삼킨 파수꾼이 있었다.\n그를 쓰러뜨릴 수 있는 시간은 단 60초.",
        "“네게 일곱 번의 시간을 주겠다.”\n“지나간 네가 너와 함께 싸울 것이다.”",
        "“하지만 기억해라.”\n“네가 구하지 못한 과거는 모두 나의 것이 된다.”",
        "그의 손이 펴지자, 낯익은 그림자가 내 앞에 섰다.\n“이제 그만 가. 여기서부턴 내가 기억할게.”",
        "발자국 소리가 하나로 겹쳤다.\n그리고 아주 오랜만에, 어제와 다른 해가 떴다."
    };
    readonly Texture2D[] storyArt=new Texture2D[6];
    readonly AudioSource[] score=new AudioSource[2];
    int activeTrack=-1,deck;
    bool ending,audioPaused;
    const float LastChime=4.8f;
    void Score(int id,bool restart=false){
        if(!Application.isPlaying||id==activeTrack&&!restart)return;
        AudioClip clip=Resources.Load<AudioClip>("Score/"+scoreNames[id]);
        if(!clip)return;
        activeTrack=id;deck=1-deck;
        if(!score[deck])score[deck]=gameObject.AddComponent<AudioSource>();
        var src=score[deck];
        src.Stop();src.playOnAwake=false;src.spatialBlend=0;src.loop=true;
        src.volume=0;src.mute=muted;src.clip=clip;src.Play();audioPaused=false;
    }
    void MixScore(){
        if(activeTrack<0)Score(0);
        bool halt=Frozen||!Application.isFocused;
        MixFoley(halt);
        // The second and third tracks are slightly quieter than the first.
        float combatLevel=activeTrack==2||activeTrack==3?.44f:.41f;
        float level=mode==Mode.Play?combatLevel:mode==Mode.Story?.47f:.25f;
        if(Cutting)level*=game.cutStage==3?0:.22f;
        if(mode==Mode.Play&&game!=null&&game.finishProgress>0)
            level=combatLevel*(1-Mathf.SmoothStep(0,1,game.finishProgress*1.6f));
        for(int i=0;i<score.Length;i++){
            var src=score[i];if(!src)continue;
            src.mute=muted;
            if(halt!=audioPaused){if(halt)src.Pause();else src.UnPause();}
            src.volume=Mathf.MoveTowards(src.volume,i==deck?level*musicGain:0,Time.unscaledDeltaTime*.5f);
            if(i!=deck&&src.volume<=0&&src.clip){src.Stop();src.clip=null;}
        }
        audioPaused=halt;
    }
    void BeginStory(bool won){
        ending=won;
        if(won&&hiddenWin)storyArt[5]=Resources.Load<Texture2D>("Opening/Alone");
        else for(int i=won?3:0;i<(won?5:4);i++)
            if(!storyArt[i])storyArt[i]=Resources.Load<Texture2D>("Opening/"+(i==4?"Dawn":"Dusk"+(i+1)));
        SetMode(Mode.Story);
        Score(0,true);
    }
    void EndStory(){
        if(ending)SetMode(Mode.Replay);
        else Next();
    }
    int Cards {get{return ending?2:4;}}
    float CardSeconds {get{return ending?6:8;}}
    int Page {get{return Mathf.Min(Cards-1,(int)(clock/CardSeconds));}}
    void StoryTick(float dt,bool skip,bool next){
        if(skip){EndStory();return;}
        clock=next?(Page+1)*CardSeconds:clock+dt;
        if(clock>=Cards*CardSeconds)EndStory();
    }
    void StoryPanel(float left){
        int i=Page;
        float age=clock-i*CardSeconds;
        float w=1440+2*left;
        Rect screen=new Rect(-left,0,w,height);
        Fill(-left,0,w,height,0x090705);
        bool solo=ending&&hiddenWin;
        Texture2D art=solo?(i==0?null:storyArt[5]):storyArt[ending?i+3:i];
        float fade=Mathf.SmoothStep(0,1,age/.63f)*Mathf.SmoothStep(0,1,(CardSeconds-age)/.57f);
        GUI.color=new Color(1,1,1,fade);
        if(art)GUI.DrawTexture(screen,art,ScaleMode.ScaleToFit,false);
        GUI.color=Color.white;
        if(solo&&i==0)SoloDial(age,fade);
        for(int k=0;k<56;k++){
            float v=Mathf.Repeat(k*.618f+clock*(.028f+k%4*.007f),1);
            float x=Mathf.Repeat(k*.373f+clock*.008f+.02f*Mathf.Sin(k+clock),1);
            float r=1+k%3;
            Fill(1440*x,height*(.9f-v*.81f),r,r,0xffce80,.68f*fade*Mathf.Sin(v*Mathf.PI));
        }
        for(int k=0;k<30;k++)Fill(-left,height-245+k*8,w,9,0x090605,.72f*k/30f);
        string line=solo?soloStory[i]:storyLines[ending?4+i:i];
        if(!ending&&i==1&&rules.loopDuration!=60)line=line.Replace("60초",rules.loopDuration+"초");
        int shown=Mathf.Clamp(Mathf.FloorToInt((age-.23f)*23),0,line.Length);
        string caption=line.Substring(0,shown);
        Text(71,height-196,1300,caption,29,0x17110f,TextAnchor.UpperCenter,110);
        Text(70,height-198,1300,caption,29,0xffe5b9,TextAnchor.UpperCenter,110);
        for(int j=0;j<Cards;j++){
            float x=720+(j-Cards*.5f)*68;
            Fill(x,height-52,60,2,0x765843);
            Fill(x,height-52,60*(j<i?1:j==i?age/CardSeconds:0),2,0xffce80);
        }
        if(Button(34,26,110,muted?"음소거":"소리"))muted=!muted;
        if(Button(1080,height-74,145,"다음   Enter"))StoryTick(0,false,true);
        else if(Button(1239,height-74,172,"건너뛰기   Esc"))EndStory();
    }
    void FinalCamera(){
        float t=game.finishProgress;
        float ease=Mathf.SmoothStep(0,1,t/.19f);
        Vector3 focus=ArenaMesh.World(game.core,81);
        Vector3 axis=ArenaMesh.World(game.pos,0)-ArenaMesh.World(game.core,0);
        if(axis.sqrMagnitude<.001f)axis=-view.transform.forward;
        axis.y=0;axis.Normalize();
        axis=Quaternion.Euler(0,Mathf.Lerp(-12,18,t),0)*axis;
        float blast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.69f,t));
        Vector3 to=focus+axis*(5.9f+1.6f*blast)-Vector3.up*(1.29f-.69f*t);
        float rumble=Mathf.Exp(-Mathf.Abs(t-.51f)*23);
        to+=Vector3.up*(Mathf.Sin(t*283)*.092f*rumble);
        view.transform.position=Vector3.Lerp(view.transform.position,to,ease);
        view.transform.rotation=Quaternion.Slerp(view.transform.rotation,Quaternion.LookRotation(focus-to),ease);
    }
    void LastWords(float left){
        float t=game.finishProgress;
        Fill(-left,0,1440+2*left,height,0x090707,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.88f,1,t)));
        Fill(-left,0,1440+2*left,66,0x090707);
        Fill(-left,height-104,1440+2*left,104,0x090707);
        Center(0,height-97,1440,"크로노 이터",16,Blue);
        string words=hiddenWin?(t<.39f?"“여섯 번이나 남겨 두고……”":AloneLine):
            (t<.5f?"“잠깐… 저 소리는…”":"“내일이 오는 소리구나.”");
        Text(0,height-72,1440,words,29,Light,TextAnchor.MiddleCenter,50);
        Center(1188,16,248,"Esc   건너뛰기",15,Muted);
    }
}
}
