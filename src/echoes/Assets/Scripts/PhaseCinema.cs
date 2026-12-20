using UnityEngine;

namespace EchoRoom {
public partial class Battle {
    // The highest appearance is retained across healing; move selection still uses actual HP.
    public int form=1, cutStage, grace;
    public float cutTime;
    public bool InCut {get{return cutStage!=0;}}
    public int VisibleForm {
        get {
            if(!InCut)return System.Math.Max(form,Stage);
            return cutTime<(cutStage==2?1.18f:2.59f)?cutStage-1:cutStage;
        }
    }
}
public partial class EchoGame {
    bool Cutting {get{return mode==Mode.Play&&game!=null&&game.InCut;}}
    int seenCuts;
    float cutStart;
    float CutDuration {get{return game.cutStage==2?4:5;}}
    void BeginCut(int stage){
        musicStage=spokenStage=stage;
        game.cutStage=stage;game.form=stage;
        cutStart=(seenCuts&(1<<stage))==0?0:CutDuration-1;
        seenCuts|=1<<stage;
        game.cutTime=cutStart;
        speechTime=4;
        hitStop=slow=accumulator=0;
        tap=armed=jump=cleanse=quick=loadKey=false;
        reticleAge=1;
        Sound(cutStart>0?"toll":stage==2?"freeze":"grind");
    }
    void CutTick(float dt,bool skip){
        int stage=game.cutStage;
        float old=game.cutTime, t=skip?CutDuration:Mathf.Min(CutDuration,old+dt);
        game.cutTime=t;
        if(!skip){
            bool Cross(float at){return old<at&&t>=at;}
            if(stage==2){
                if(Cross(1.16f))Sound("rupture");
                if(Cross(1.75f))Sound("rewind");
                if(Cross(3))Sound("toll");
            }else{
                if(Cross(.42f))Sound("tick");
                if(Cross(1))Sound("drain");
                if(Cross(2.56f))Sound("rupture");
                if(Cross(3.5f))Sound("bell");
            }
        }
        if(t<CutDuration)return;
        game.cutStage=0;game.cutTime=0;
        game.grace=Battle.FPS;
        if(skip)Sound("skip");
        Score(stage);accumulator=0;
        PositionCamera();
        arena.Build(game,true,game.frame,null,true,1);
    }
    void FrameCut(){
        // Place the lens in boss space. Looking along -Z mirrors the camera's right axis.
        float t=game.cutTime;
        bool two=game.cutStage==2;
        view.rect=new Rect(0,0,1,1);
        Sunset(ArenaMesh.Latest(game,1));
        surface.SetFloat("_DuskTime",game.frame/60f+t);
        surface.SetVector("_GunLight",Vector4.zero);surface.SetVector("_ShellHit",Vector4.zero);
        surface.SetVector("_HeroShadow",new Vector4(200,200,1,1));
        for(int i=0;i<coverShade.Length;i++)coverShade[i]=new Vector4(200,200,1,1);
        surface.SetVectorArray("_CoverShade",coverShade);
        Vector3 center=ArenaMesh.World(game.core,0);
        Quaternion turn=Quaternion.Euler(0,90+(game.pos-game.core).Angle*Mathf.Rad2Deg,0);
        Vector3 eye,at;float lens,roll=0;
        if(two&&t<.7f){
            eye=new Vector3(-.85f,1.49f,9.35f-t*1.7f);at=new Vector3(0,2.7f,0);lens=37;
        }else if(two&&t<1.7f){
            eye=new Vector3(-.38f+t*.17f,3.89f,2.35f-.31f*(t-.7f));at=new Vector3(0,3.82f,.51f);lens=39;roll=8;
        }else if(two&&t<3){
            eye=new Vector3(1.55f-(t-1.7f)*1.8f,1.55f,3.15f);at=new Vector3(.4f,3.67f,0);lens=57;roll=-14;
        }else if(!two&&t<1){
            eye=new Vector3(-2.9f+t,1.89f,3.23f);at=new Vector3(-.15f,2.86f-t*.62f,.9f);lens=42;
        }else if(!two&&t<2.5f){
            eye=new Vector3(0,13.3f-(t-1)*2,2.6f);at=new Vector3(0,2.25f,.35f);lens=51;roll=(t-1)*-19;
        }else if(!two&&t<3.5f){
            eye=new Vector3(-.48f+(t-2.5f)*.7f,2.94f+(t-2.5f)*.7f,3.12f);at=new Vector3(0,3.12f,.95f);lens=45;
        }else{
            float u=Mathf.Clamp01((t-(two?3:3.5f))/(two?1:1.5f));
            float a=Mathf.SmoothStep(0,1,u);
            eye=new Vector3(1.3f-a*2,1.12f+.27f*a,7.4f+2.5f*a);
            at=new Vector3(0,2.65f,0);lens=49-6*a;
            eye.y+=.075f*Mathf.Sin(69*t)*Mathf.Exp(-10*u);
        }
        view.fieldOfView=Mathf.Max(lens,Mathf.Min(75,lens*1.12f/Mathf.Max(.4f,view.aspect)));
        view.transform.SetPositionAndRotation(center+turn*eye,turn*Quaternion.LookRotation(at-eye)*Quaternion.Euler(0,0,roll));
        arena.Build(game,true,game.frame,null,false,1);
    }
    // The same post-render pass and typography as the full-screen lake HUD.
    void CutPanel(float w,float h){
        int stage=game.cutStage;
        float t=game.cutTime,mid=w*.5f,bar=Mathf.Max(60,h*.085f);
        float flash=Mathf.Exp(-Mathf.Abs(t-(stage==2?1.18f:2.59f))*14);
        Paper();
        if(flash>.001f)LakeBox(0,0,w,h,Ink(0xffdeb8,.63f*flash));
        LakeBox(0,0,w,bar,Ink(Night,.98f));
        LakeBox(0,h-bar,w,bar,Ink(Night,.98f));
        Filigree(mid,bar/2,142,130,.92f);
        Filigree(mid,h-bar,370,4,.72f);
        Jewel(mid,h-bar,4,4,Ink(Gold));
        GL.End();
        LakeLetters(lakeKorean,stage==2?"Ⅱ   ·   뒤틀린 시간":"Ⅲ   ·   시간의 포식자",mid,bar/2,23,1.2f,Gold);
        Words("ESC   건너뛰기",w-104,bar/2,15,Silver);
        if(t>.45f&&cutStart==0)LakeLetters(lakeKorean,stageWords[stage-1],mid,h-bar*.48f,26,.45f,Pearl);
    }
}
}
