using UnityEngine;
namespace EchoRoom {
public partial class EchoGame {
    // Balance the mix downstream of the user's saved sliders.
    const float EffectsTrim=.78f;
    float EffectsLevel {get{return fxGain*EffectsTrim;}}
    float lastBell=-10,lastStrike=-10;
    float musicGain=1,fxGain=.85f;
    int shotsPlayed,stepsPlayed;
    float lastEcho=-1,lastVolley=-1;
    bool fxPaused;
    AudioSource preview;
    void LoadFoley(){
        musicGain=Mathf.Clamp01(PlayerPrefs.GetFloat(Key+"musicGain",1));
        fxGain=Mathf.Clamp01(PlayerPrefs.GetFloat(Key+"fxGain",.85f));
        foreach(var clip in Resources.LoadAll<AudioClip>("Foley")){
            clips[clip.name]=clip;
            if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
        }
        speaker=gameObject.AddComponent<AudioSource>();
        preview=gameObject.AddComponent<AudioSource>();
        foreach(var src in new[]{speaker,preview}){
            src.playOnAwake=false;src.spatialBlend=0;src.priority=45;
            src.volume=EffectsLevel;src.mute=muted;
        }
        fxPaused=false;
    }
    void MixFoley(bool halt){
        if(!speaker)return;
        speaker.mute=preview.mute=muted;
        speaker.volume=preview.volume=EffectsLevel;
        if(halt!=fxPaused){
            if(halt)speaker.Pause();else speaker.UnPause();
            fxPaused=halt;
        }
    }
    void Sound(string cue){
        if(cue=="hurt")hitStop=game.impact.grade==1?.028f:game.impact.grade==3?.07f:.05f;
        if(!speaker||muted||fxGain<=0)return;
        // Short cues share a refractory period. A major strike can still
        // interrupt them, but simultaneous rescues never stack their tails.
        float now=Time.unscaledTime;
        if(cue=="bell"||cue=="toll"){
            if(now-lastStrike<1.2f)return;
            lastStrike=lastBell=now;
        }else if(cue=="chime"||cue=="pendulum"||cue=="phase"){
            if(now-lastBell<1.45f||now-lastStrike<2.2f)return;
            lastBell=now;
        }
        float gain=.43f;
        switch(cue){
            case "shot":cue="shot"+(shotsPlayed++%3);gain=.86f;break;
            case "step":cue="step"+(stepsPlayed++%5);gain=.34f;break;
            case "hurt":if(game.impact.grade==3)cue="heavy";gain=.83f;break;
            case "echo":
                if(Time.unscaledTime-lastEcho<.085f)return;
                lastEcho=Time.unscaledTime;gain=.21f;break;
            case "volley":
                if(Time.unscaledTime-lastVolley<.08f)return;
                lastVolley=Time.unscaledTime;gain=.36f;break;
            case "armor":gain=.35f;break;
            case "crit":case "resonate":gain=.40f;break;
            case "tick":gain=.07f;break;
            case "pendulum":gain=.065f;break;
            case "phase":gain=.17f;break;
            case "chime":gain=.12f;break;
            case "bell":gain=.32f;break;
            case "toll":gain=.235f;break;
            case "restore":gain=.29f;break;
            case "veil":case "grind":gain=.27f;break;
            case "pressure":gain=.36f;break;
            case "slam":case "tower":case "ram":case "green":case "midnight":gain=.58f;break;
        }
        AudioClip clip;
        if(clips.TryGetValue(cue,out clip))speaker.PlayOneShot(clip,gain);
        else Debug.LogWarning("Missing Foley/"+cue);
    }
    float VolumeLine(float y,string title,float amount){
        Text(460,y,126,title,17,Light);
        float value=GUI.HorizontalSlider(new Rect(584,y+10,308,23),amount,0,1);
        Text(897,y,83,Mathf.RoundToInt(value*100)+"%",17,Blue,TextAnchor.MiddleRight);
        return value;
    }
    void AudioControls(float y){
        Fill(460,y,520,1,0x775238);
        musicGain=VolumeLine(y+14,"배경음악",musicGain);
        fxGain=VolumeLine(y+61,"효과음",fxGain);
        if(Button(460,y+114,250,muted?"전체 소리 켜기":"전체 음소거"))muted=!muted;
        if(Button(730,y+114,250,"리볼버 소리 듣기")){
            if(muted||fxGain<=0)Notify("음소거를 해제하고 효과음 크기를 올려 주세요.");
            else if(preview&&clips.ContainsKey("shot0")){
                preview.mute=false;preview.volume=EffectsLevel;preview.Stop();
                preview.PlayOneShot(clips["shot0"],.86f);
            }
        }
    }
}
}
