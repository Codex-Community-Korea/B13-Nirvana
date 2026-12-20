using UnityEngine;
using System;

namespace EchoRoom {
public partial class EchoGame {
    static readonly string[] Names={"속사","빈틈 사냥","관통탄","생명","잔상","넓은 결속","수호 잔재","공명","자정의 일격","봉인","확장 실린더"};
    const int Green=0x98e6c6;
    const int Blue=Gold,Purple=0xcdb994,Muted=0xb1c1d9,Panel=0x101c30,Dark=0x080e1e;
    const int Light=0xfff6ec,Hot=0xff6778,Yellow=0xffd775;
    GUIStyle label,action;
    float height,scale;
    Art training;
    static Color Ink(int rgb,float alpha=1){return new Color((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f,alpha);}
    void Fill(float x,float y,float w,float h,int col,float alpha=1){
        GUI.color=Ink(col,alpha);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,string s,int size=18,int col=Light,TextAnchor align=TextAnchor.MiddleLeft,float h=34){
        label.fontSize=size;label.alignment=align;label.normal.textColor=Ink(col);
        GUI.Label(new Rect(x,y,w,h),s,label);
    }
    void Center(float x,float y,float w,string s,int size=18,int col=Light){
        Text(x,y,w,s,size,col,TextAnchor.MiddleCenter);
    }
    bool Button(float x,float y,float w,string s,bool primary=false,float h=42){
        Rect r=new Rect(x,y,w,h);bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);
        Fill(x,y,w,h,primary?Blue:hover?0x354866:0x1b2a41);
        Fill(x,y+h-2,w,2,primary?0xb3986a:hover?Blue:0x46536a);
        Center(x,y+(h-34)/2,w,s,17,primary?Dark:Light);
        return GUI.Button(r,GUIContent.none,action);
    }
    void OnGUI(){
        if(Cutting)return;
        if(!Application.isPlaying||!view||mode==Mode.Title)return;
        if(InCombat&&!Dying&&!Frozen&&Time.unscaledTime>=statusTime)return;
        if(label==null){
            label=new GUIStyle(GUI.skin.label){font=typeface,fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,padding=new RectOffset()};
            action=new GUIStyle(GUIStyle.none);
        }
        Matrix4x4 old=GUI.matrix;
        scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
        if(scale<=0)return;
        height=Screen.height/scale;
        float left=(Screen.width/scale-1440)/2;
        GUI.matrix=Matrix4x4.TRS(new Vector3(left*scale,0,0),Quaternion.identity,Vector3.one*scale);
        if(mode==Mode.Story||Dying){
            if(Dying)LastWords(left);else StoryPanel(left);
            GUI.matrix=old;return;
        }
        if(video)VideoUI();
        if(Time.unscaledTime<statusTime){
            Fill(420,height-62,600,45,Panel);Center(420,height-56,600,status,17,Blue);
        }
        GUI.matrix=old;
    }
    float Window(string title,float h){
        float y=(height-h)/2;
        Fill(424,y,592,h,Panel,.966f);
        Fill(424,y,592,1,Gold);Fill(424,y+h-1,592,1,Gold);
        Center(424,y+30,592,title,26,Pearl);
        return y+96;
    }
    void VideoUI(){
        float y=Window("화면 · 소리",689);
        Text(460,y,520,"마우스 감도     "+sensitivity.ToString("0.00")+"×",18,Blue);
        sensitivity=GUI.HorizontalSlider(new Rect(460,y+45,520,24),sensitivity,.2f,2.5f);
        Text(460,y+70,520,"카메라 거리     "+zoom.ToString("0.00")+" m    ·    휠로 조절",17,Muted);
        zoom=GUI.HorizontalSlider(new Rect(460,y+114,520,24),zoom,1.85f,10.5f);
        if(Button(460,y+158,250,"왼쪽 어깨",leftShoulder))leftShoulder=true;
        if(Button(730,y+158,250,"오른쪽 어깨",!leftShoulder))leftShoulder=false;
        if(Button(460,y+217,520,"시점과 감도 초기화")){
            yaw=0;pitch=DefaultPitch;zoom=DefaultDistance;sensitivity=1;leftShoulder=false;
        }
        if(Button(460,y+273,520,rules.autoAim?"자동 조준   ·   켜짐":"자동 조준   ·   꺼짐")){
            rules.autoAim=!rules.autoAim;
            PlayerPrefs.SetInt(Key+"aim",rules.autoAim?1:0);PlayerPrefs.Save();
        }
        AudioControls(y+336);
        if(Button(460,y+518,520,"확인",true)){
            PlayerPrefs.SetFloat(Key+"musicGain",musicGain);
            PlayerPrefs.SetFloat(Key+"fxGain",fxGain);
            PlayerPrefs.SetInt(Key+"leftShoulder",leftShoulder?1:0);
            PlayerPrefs.SetFloat(Key+"distance",zoom);
            PlayerPrefs.SetFloat(Key+"sensitivity",sensitivity);
            PlayerPrefs.Save();video=false;
        }
    }
}
}
