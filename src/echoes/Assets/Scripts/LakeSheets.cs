using UnityEngine;

namespace EchoRoom {
public partial class EchoGame {
    int focusItem,heldItem=-1;
    Vector2 sheetPointer;
    bool ShowingSheet {get{return !video&&(paused||help||mode==Mode.Report||mode==Mode.Result);}}
    int ItemCount {get{return help?1:paused?5:3;}}
    static readonly string[] pauseLabels={"계속하기","화면 · 소리","음소거","플레이 방법","타이틀로"};
    static readonly string[] resultLabels={"다시 하기","기록 재생","타이틀로"};
    void ResetSheet(){
        heldItem=-1;focusItem=0;
        sheetPointer=Input.mousePosition;
    }
    // y is measured from the top of a centred 810-unit layout, including on 4:3.
    Rect SheetRow(int i,float w){
        if(help)return new Rect(w*.5f-115,651,230,62);
        if(paused)return new Rect(w*.244f-175,233+61*i,350,60);
        if(mode==Mode.Report)return new Rect(w*.5f+(i-1)*345-156,231,312,390);
        return new Rect(w*.265f-170,524+60*i,340,58);
    }
    int SheetHit(Vector2 at,float w){
        for(int i=0;i<ItemCount;i++)if(SheetRow(i,w).Contains(at))return i;
        return -1;
    }
    void SheetInput(){
        if(!Application.isFocused||Screen.width<=0||Screen.height<=0){heldItem=-1;return;}
        float w=LakeWidth(Screen.width/(float)Screen.height),ratio=w/Screen.width;
        Vector2 mouse=Input.mousePosition;
        int hit=SheetHit(new Vector2(mouse.x*ratio,405+(Screen.height*.5f-mouse.y)*ratio),w);
        if(hit>=0&&mouse!=sheetPointer)focusItem=hit;
        sheetPointer=mouse;
        if(Input.GetMouseButtonDown(0)){
            heldItem=hit;
            if(hit>=0)focusItem=hit;
        }
        if(Input.GetMouseButtonUp(0)){
            bool commit=hit>=0&&hit==heldItem;
            heldItem=-1;
            if(commit){ChooseSheet(hit);return;}
        }
        int count=ItemCount;
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.UpArrow))focusItem=(focusItem+count-1)%count;
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.DownArrow))focusItem=(focusItem+1)%count;
        if(mode==Mode.Report){
            for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))||
                Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1+i))){ChooseSheet(i);return;}
        }
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space))ChooseSheet(focusItem);
    }
    void ChooseSheet(int item){
        if(!ShowingSheet||item<0||item>=ItemCount)return;
        heldItem=-1;
        if(help){help=false;focusItem=3;return;}
        if(paused){
            switch(item){
                case 0:paused=false;break;
                case 1:video=true;break;
                case 2:muted=!muted;break;
                case 3:help=true;focusItem=0;break;
                case 4:LeaveRun();break;
            }
        }else if(mode==Mode.Report)Choose(item);
        else if(item==0)StartGame(false);
        else if(item==1)SetMode(Mode.Replay);
        else LeaveRun();
    }
    void LeaveRun(){game=null;history.Clear();SetMode(Mode.Title);}
    void DrawSheet(float w,float h){
        float top=(h-810)*.5f;
        bool lake=mode==Mode.Report||mode==Mode.Result;
        if(lake){
            float fit=Mathf.Max(w/moonlake.width,h/moonlake.height);
            float bw=moonlake.width*fit,bh=moonlake.height*fit;
            LakeBatch(moonlake);
            LakeBox((w-bw)*.46f,(h-bh)*.29f,bw,bh,Color.white);
            GL.End();
        }
        Paper();
        float dark=video||help?.86f:paused?.52f:mode==Mode.Report?.67f:game.bossHP<=0?.19f:.43f;
        LakeBox(0,0,w,h,Ink(0x040b19,dark));
        if(paused||mode==Mode.Result){
            Shade(0,0,w*.72f,h,0x030b19,.97f,true);
            Shade(0,0,w*.57f,h,0x071731,.66f,true);
        }
        Shade(0,0,w,h*.35f,0x050d20,.57f);
        Shade(0,h,w,-h*.35f,0x040b17,.78f);
        float time=Time.unscaledTime;
        for(int i=0;i<64;i++){
            float u=Mathf.Repeat(.618034f*i,1),v=Mathf.Repeat(i*.43f+time*(.005f+i%4*.001f),1);
            float a=.18f+.15f*Mathf.Sin(time*.85f+i*1.7f);
            Spark(u*w+7*Mathf.Sin(i+time*.52f),(1-v)*h,2+i%4,a);
        }
        GL.End();
        if(video)return;
        if(help)GuidePage(w,top);
        else if(paused)PausePage(w,top);
        else if(mode==Mode.Report)ImprintPage(w,top);
        else ResultPage(w,top);
    }
    static void Ornament(float x,float y,float extent){
        Filigree(x,y,extent,19,.81f);
        Spark(x,y,10,.95f);
        for(int k=-1;k<=1;k+=2)Jewel(x+14*k,y,2,2,Ink(Gold));
    }
    void SheetLink(int i,string text,float w,float top){
        Vector2 p=SheetRow(i,w).center;p.y+=top;
        bool active=i==focusItem;
        if(active){
            float gap=text.Length*14+25;
            Paper();
            Filigree(p.x,p.y,73,gap+5,.75f);
            for(int k=-1;k<=1;k+=2)Jewel(p.x+k*gap,p.y,3.8f,5,Ink(Gold));
            GL.End();
        }
        LakeLetters(lakeKorean,text,p.x,p.y,active?26:23,3,active?Gold:Silver);
    }
    static string BattleTime(int ticks){
        return (ticks/3600).ToString("00")+":"+(ticks/60%60).ToString("00");
    }
    void Stat(float x,float y,string name,string value,int tint=Pearl){
        Words(name,x,y,16,Silver,0,false,1);
        Words(value,x,y+37,27,tint,0,true,1);
    }
    void PausePage(float w,float top){
        float x=w*.244f;
        Paper();Ornament(x,top+198,174);Ornament(x,top+565,155);GL.End();
        Words("LOOP    "+game.Loop.ToString("00")+"   /   07",x,top+75,17,Gold,0,true,2);
        LakeLetters(lakeKorean,"일시정지",x,top+138,47,7,Pearl);
        for(int i=0;i<5;i++)SheetLink(i,i==2&&muted?"소리 켜기":pauseLabels[i],w,top);
        Stat(x-145,top+612,"나",game.record.damage.ToString("N0"));
        Stat(x,top+612,"누적 피해",game.total.ToString("N0"),Gold);
        Stat(x+145,top+612,"잔재",(game.total-game.record.damage).ToString("N0"));
        Words("남은 시간   "+BattleTime(Mathf.Max(0,game.Limit-game.frame)+59),x,top+719,17,Silver);
    }
    static readonly string[] guideKeys={"W A S D","마우스","좌클릭  /  R","SPACE  /  SHIFT","E","P  /  V","Backspace","F1  /  F4","F2  /  F3"};
    static readonly string[] guideLines={"이동","시점 회전과 조준   ·   휠로 거리 조절","사격  /  리볼버 장전","점프  /  구르기","정화탄으로 잔재의 타락과 간섭 해제","화면, 소리, 자동 조준 설정","현재 루프 포기","루프 넘기기  /  무적 전환","기록 저장  /  불러오기"};
    void GuidePage(float w,float top){
        float mid=w*.5f;
        LakeLetters(lakeKorean,"플레이 방법",mid,top+95,36,5,Pearl);
        Paper();Ornament(mid,top+150,261);Ornament(mid,top+612,230);GL.End();
        for(int j=0;j<guideKeys.Length;j++){
            float y=top+204+j*45;
            Words(guideKeys[j],mid-60,y,17,Gold,1);
            Words(guideLines[j],mid-16,y,18,Pearl,-1);
        }
        SheetLink(0,"뒤로",w,top);
    }
    void ResultPage(float w,float top){
        float x=w*.265f;
        bool won=game.bossHP<=0;
        int rescued=0,lost=0;
        foreach(Echo e in game.echoes){if(e.saved>0)rescued++;if(e.failed)lost++;}
        int score=(8-game.Loop)*1000+rescued*200-lost*150+game.hp*100;
        string rank=game.Loop<=5&&lost==0?"S":game.Loop<=6?"A":"B";
        int tint=won?Gold:Ice;
        string headline=won?(hiddenWin?HiddenTitle:"시간을 넘어섰습니다"):"시간이 멈췄습니다";
        Words((won?(hiddenWin?"히든 엔딩":"승리"):"패배")+"     ·     LOOP   "+game.Loop.ToString("00")+" / 07",x,top+72,17,tint,0,false,1.3f);
        LakeLetters(lakeKorean,headline,x,top+132,41,4,Pearl);
        Paper();
        Ornament(x,top+188,225);
        float cy=top+275;
        Bezel(x,cy,55);Ring(x,cy,61,1,Ink(tint,.67f));
        for(int side=-1;side<=1;side+=2){
            Spark(x+side*61,cy,10,.98f);
            for(int j=0;j<3;j++)Jewel(x+side*(84+j*13),cy,3-j*.6f,3-j*.6f,Ink(tint,.8f-j*.14f));
        }
        if(!won){
            StrokeLine(x,cy,x-21,cy-17,2,Ink(Silver));StrokeLine(x,cy,x+16,cy-29,2,Ink(Silver));
            Jewel(x,cy,4,4,Ink(Gold));
            StrokeLine(x-16,cy+50,x+5,cy+25,2,Ink(Ice));StrokeLine(x+5,cy+25,x-4,cy+20,2,Ink(Ice));
            StrokeLine(x-4,cy+20,x+30,cy-11,2,Ink(Ice));
        }
        Ornament(x,top+496,200);
        GL.End();
        if(won)Words(rank,x,cy,57,Gold,0,true);
        Words(won?score.ToString("N0")+" 점":"남은 보스 체력   "+game.bossHP.ToString("N0"),x,top+362,20,tint);
        Stat(x-146,top+404,"보스 피해",game.total.ToString("N0"));
        Stat(x,top+404,"구원",rescued.ToString("00"));
        Stat(x+146,top+404,"구원 실패",lost.ToString("00"));
        for(int i=0;i<3;i++)SheetLink(i,resultLabels[i],w,top);
    }
}
}
