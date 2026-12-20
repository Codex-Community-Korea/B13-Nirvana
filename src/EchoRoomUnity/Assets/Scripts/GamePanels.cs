using UnityEngine;
using System;
using System.Globalization;

namespace EchoRoom {
public partial class EchoGame {
    static readonly string[] Names={"속사","약점 사냥","관통탄","생명","잔상","넓은 결속","수호 잔재","자정 앞당김","자정의 일격","봉인"};
    static readonly string[] Descriptions={"발사 속도 +25%","약점 피해 +40%","일반 적을 관통합니다","최대 체력 +1","대시 대기 시간 −40%","결속 반경 +50%","주변 잔재를 보호합니다","자정이 2초 빨라집니다","자정 피해 배율 +1","첫 낙인을 무효화합니다"};
    int Blue {get{return perspective?0xf4cc88:0x65f4ff;}}
    int Purple {get{return perspective?0xca955c:0xb899ff;}}
    int Muted {get{return perspective?0xc6b7aa:0xaeb8db;}}
    int Panel {get{return perspective?0x211b1d:0x121632;}}
    int Dark {get{return perspective?0x130f13:0x080b20;}}
    const int Light=0xfff6ec,Hot=0xff6778,Yellow=0xffd775;
    GUIStyle label,action,number;
    float height,scale;
    int tab;
    Art selected,training;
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
        Fill(x,y,w,h,primary?Blue:hover?(perspective?0x71543c:0x484b84):(perspective?0x3c302c:0x252949));
        Fill(x,y+h-2,w,2,primary?(perspective?0x895632:0x1599c5):hover?Blue:(perspective?0x725139:0x4b5180));
        Center(x,y+(h-34)/2,w,s,17,primary?Dark:Light);
        return GUI.Button(r,GUIContent.none,action);
    }
    void OnGUI(){
        if(!Application.isPlaying||!view)return;
        if(label==null){
            label=new GUIStyle(GUI.skin.label){font=typeface,fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,padding=new RectOffset()};
            action=new GUIStyle(GUIStyle.none);
            number=new GUIStyle(GUI.skin.textField){font=typeface,fontSize=17,alignment=TextAnchor.MiddleCenter};
        }
        Matrix4x4 old=GUI.matrix;
        scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
        if(scale<=0)return;
        height=Screen.height/scale;
        float left=(Screen.width/scale-1440)/2;
        GUI.matrix=Matrix4x4.TRS(new Vector3(left*scale,0,0),Quaternion.identity,Vector3.one*scale);
        bool interactive=!Frozen&&mode!=Mode.Report&&mode!=Mode.Result;
        GUI.enabled=interactive;
        Fill(-left,0,1440+2*left,height*.1f,Dark);
        float top=height*.05f-21;
        if(mode==Mode.Title)TitleUI(left);
        else Hud(left);
        if(captured){
            Center(970,top+4,455,"ALT  커서    ·    V  화면    ·    P  설정    ·    ESC  정지",16,Muted);
        }else if(mode==Mode.Title||mode==Mode.Play||mode==Mode.Intro){
            if(Button(970,top,147,"화면 설정  "+(perspective?"3D":"2D")))video=true;
            if(Button(1126,top,125,"데모 설정"))OpenSettings();
            if(Button(1260,top,78,muted?"음소거":"소리"))muted=!muted;
            if(Button(1347,top,78,mode==Mode.Title?"방법":"정지")){
                if(mode==Mode.Title)help=true;else paused=true;
            }
        }
        GUI.enabled=true;
        if(mode==Mode.Report)ReportUI();
        if(mode==Mode.Result)ResultUI();
        if(paused||help||video||draft!=null){
            Fill(-left,0,1440+2*left,height,0x040617,.66f);
            if(video)VideoUI();
            else if(draft!=null)SettingsUI();
            else PauseUI();
        }
        if(Time.unscaledTime<statusTime){
            Fill(420,height-62,600,45,Panel);Center(420,height-56,600,status,17,Blue);
        }
        GUI.matrix=old;
    }
    void TitleUI(float left){
        Fill(-left,height*.1f,495+left,height,Dark);
        Text(52,23,500,"N I R V A N A      /      B 1 3",18,Blue);
        if(!Application.isEditor&&Button(806,height*.05f-21,145,"게임 종료"))Application.Quit();
        float y=height*.5f-254;
        Text(52,y,420,"일 곱  번 째 의  나",26,Purple);
        Text(46,y+33,440,"ECHO",106,Light,TextAnchor.MiddleLeft,126);
        Text(46,y+136,440,"ROOM",106,Blue,TextAnchor.MiddleLeft,126);
        Text(52,y+285,440,perspective?"확장 전장   ·   이동 보스   /   "+(training==Art.None?"자동 패턴":Battle.ArtNames[(int)training]):"클래식 전장   ·   고정 보스",18,Muted);
        if(Button(52,y+352,373,"게임 시작      ENTER",true,60))StartGame(false);
        if(Button(52,y+428,373,"잔재 4명과 시작      DEMO",false,60))StartGame(true);
        Text(52,height-78,430,perspective?"WASD 이동    좌클릭 연사    SPACE 점프    SHIFT 구르기":"WASD  이동     마우스  연사     SPACE  대시",15,Muted);
    }
    void CombatUI(float left){
        // Projection uses the active viewport, including letterboxing and the right panel.
        Point dir=Forward(yaw);
        Point delta=game.core-game.pos;
        float along=Mathf.Clamp(dir.x*delta.x+dir.y*delta.y,95,370);
        Point target=locked?game.core:game.pos+dir*along;
        Vector3 screen=view.WorldToScreenPoint(ArenaMesh.World(target,locked?63:26));
        float x=screen.x/scale-left,y=height-screen.y/scale;
        int tint=locked?Yellow:Light;
        if(screen.z>0&&x>-left+18&&x<1084&&y>height*.1f+20&&y<height-24){
            for(int i=-1;i<=1;i+=2){
                Fill(x+10*i-4,y-1,8,2,tint);
                Fill(x-1,y+10*i-4,2,8,tint);
            }
            Fill(x-1.5f,y-1.5f,3,3,tint);
        }
        float u=22-left,z=height-157;
        Fill(u,z,186,126,Dark,.88f);
        Fill(u+3,z+3,180,120,0x23284a,.9f);
        void Dot(Point p,float size,int color){
            p=Battle.Boss+(p-Battle.Boss)*(1/game.Scale);
            Fill(u+3+p.x*.1875f-size/2,z+3+p.y*.1875f-size/2,size,size,color);
        }
        Dot(game.core,game.roaming?12:17,Purple);Dot(game.weak,5,Yellow);
        if(game.pattern==Art.Past||game.pattern==Art.Hand||game.pattern==Art.Hunt)Dot(game.anchor,7,Hot);
        foreach(Enemy e in game.enemies)Dot(e.pos,6,Hot);
        foreach(Shot shot in game.shots)if(shot.owner<0)Dot(shot.pos,2,shot.owner==-2?Hot:0xffb869);
        foreach(Echo e in game.echoes)if(!e.ended)Dot(e.body.Pos,4,0x8598ce);
        for(int i=1;i<=3;i++)Dot(game.pos+Forward(Heading)*(i*21),3,Light);
        Dot(game.pos,7,Blue);
        Fill(u,z-36,186,33,Dark,.86f);
        Center(u,z-37,186,locked?"Q   보스 고정 해제":"Q   보스 고정",15,locked?Yellow:Blue);
    }
    void Hud(float left){
        Battle b=game;float y=height*.05f-18;
        Text(24,y,175,"LOOP   "+b.Loop.ToString("00")+" / 07",19,Blue);
        Text(194,y-12,410,"크로노 이터      "+(b.midnight?"자정":b.roaming?"P"+b.Stage+"   "+Battle.ArtNames[(int)b.pattern]:b.phase?"기억의 각성":"초침"),17,Purple);
        Text(592,y-12,198,b.bossHP.ToString("N0")+" / "+rules.bossHP.ToString("N0"),16,Light,TextAnchor.MiddleRight);
        Fill(194,y+26,596,10,0x353456);Fill(194,y+26,596*b.bossHP/(float)rules.bossHP,10,b.phase?Hot:Purple);
        Center(800,y,152,((b.Limit-b.frame)/60f).ToString("0.0")+"s",27,Blue);
        Fill(0,height*.1f-4,1102*b.frame/(float)b.Limit,4,Blue);
        Fill(1102,height*.1f,338+left,height,Panel);
        float v=height*.1f+25;
        Text(1128,v,280,"현재의 나      "+(rules.invincible?"무적   ":"")+b.hp+" / "+b.maxHP,20,Blue);
        Fill(1128,v+46,282,11,0x373858);Fill(1128,v+46,282f*b.hp/b.maxHP,11,Blue);
        if(perspective){
            int color=b.tired>0?Hot:0x83efad;
            Text(1128,v+71,282,"스태미나   "+Mathf.FloorToInt(b.stamina)+" / 100",17,color);
            Text(1300,v+71,110,b.tired>0?"부족":b.rollFrame>0?b.Dodging?"회피":"구르기":b.lift>0?"공중":"",16,color,TextAnchor.MiddleRight);
            Fill(1128,v+113,282,8,0x373858);Fill(1128,v+113,282*b.stamina/100,8,color);
        }else{
            Text(1128,v+71,280,"대시     "+(b.cool>0?(b.cool/60f).ToString("0.0")+"초":"준비 완료"),17);
            Fill(1128,v+113,282*(1-Mathf.Clamp01((float)b.cool/b.delay)),5,Purple);
        }
        Text(1128,v+143,280,"과거의 잔재",20);
        if(b.roaming&&b.pattern==Art.Hunt)Text(1270,v+143,140,"표적   "+(b.hunt+1).ToString("00"),16,Hot,TextAnchor.MiddleRight);
        for(int i=0;i<6;i++){
            float z=v+188+49*i;Fill(1128,z,282,41,perspective?0x32292a:0x1c2142);
            Text(1138,z+3,38,(i+1).ToString("00"),16,ArenaMesh.Palette[i]);
            if(i>=b.echoes.Count){Text(1180,z+3,220,"기록 없음",16,perspective?0x978371:0x697092);continue;}
            Echo e=b.echoes[i];
            Text(1173,z+3,133,e.tape.effect<0?"각인 없음":Names[e.tape.effect],16,e.ended?Muted:Light);
            string s=b.pattern==Art.Hunt&&i==b.hunt&&!e.ended&&e.saved==0?(e.bound?"보호 중":"사냥 표적"):e.failed?"구원 실패":e.ended?"종료":e.saved>0?"구원":e.jam>0?"간섭 "+(e.jam/60f).ToString("0.0"):e.bound?"결속":"재생";
            Text(1304,z+3,94,s,16,b.pattern==Art.Hunt&&i==b.hunt&&!e.bound?Hot:e.saved>0?Yellow:e.jam>0?Purple:Blue,TextAnchor.MiddleRight);
            if(!e.ended&&e.saved==0)Fill(1128,z+39,282*Mathf.Clamp01(1f-b.frame/(float)e.tape.frames.Count),2,Blue);
        }
        Text(1128,v+500,305,"누적 피해    "+b.total.ToString("N0"),21);
        Text(1128,v+540,300,"나  "+b.record.damage+"      잔재  "+(b.total-b.record.damage),16,Blue);
        if(perspective){
            Text(1128,v+583,303,"SPACE 점프  20     SHIFT 구르기  32",15,Yellow);
            Text(1128,v+611,303,ThirdPerson?"마우스 시점   휠 거리   ALT 커서":"마우스 조준   ·   노란 약점 ×"+rules.weak,15,Muted);
        }else Text(1128,v+600,303,"노란 약점 ×"+rules.weak+"    ·    잔재 근처에서 결속",15,Yellow);
        Text(1128,v+640,303,"P 설정    V 화면    R 포기    ESC 정지",15,Muted);
        if(mode==Mode.Play){
            foreach(Echo e in b.echoes){
                if(e.ended)continue;
                Vector3 q=view.WorldToScreenPoint(ArenaMesh.World(e.body.Pos,perspective?55+e.body.lift:26));
                if(q.z<=0||!view.pixelRect.Contains(q)||q.y>view.pixelRect.yMax-36*scale||q.x/scale-left>1050)continue;
                int remain=e.tape.frames.Count-b.frame;
                bool ready=e.saved==0&&remain<=180&&e.tape.reason=="death"&&e.tape.frames.Count>=rules.rescueMinTime*60;
                Center(q.x/scale-left-55,height-q.y/scale-35,110,(b.echoes.IndexOf(e)+1).ToString("00")+(ready?" · "+(remain/60f).ToString("0.0"):""),15,ready||e.saved>0?Yellow:Blue);
            }
            if(ThirdPerson)CombatUI(left);
            if(b.roaming&&b.pattern!=Art.None&&!b.midnight){
                int remaining=b.beat-b.age;
                if(b.pattern==Art.Sweep&&remaining<0&&remaining>-(b.Passes-1)*48)remaining=(remaining%48+48)%48;
                if(b.pattern==Art.Feint&&remaining< -26)remaining+=59;
                if(b.pattern==Art.Rift||b.pattern==Art.Collapse){
                    int n=b.pattern==Art.Rift?5:12;
                    for(int i=1;i<n&&remaining<0;i++)remaining=b.Delay(i)-b.age;
                }
                Fill(316,v-10,470,44,Dark,.90f);
                Center(320,v-6,462,b.Tip+(remaining>0?"     "+(remaining/60f).ToString("0.0")+"초":""),17,remaining<15?Yellow:Light);
                Fill(316,v+31,470*(1-Mathf.Clamp01((float)remaining/b.beat)),3,remaining<15?Yellow:Hot);
            }
            if(b.frame<b.noticeUntil)Center(260,v+39,580,b.message,18,Yellow);
        }
        if(mode==Mode.Intro||mode==Mode.Finale){
            Fill(0,height/2-76,1102,152,Dark,.88f);
            Center(0,height/2-39,1102,mode==Mode.Intro?"LOOP    "+b.Loop.ToString("00")+" / 07":b.bossHP==0?"시간을 넘어섰습니다":"시간이 멈췄습니다",32,Blue);
            Center(0,height/2+18,1102,ThirdPerson&&mode==Mode.Intro?"마우스로 시점 조절    ·    왼쪽 버튼 연사    ·    Q 보스 고정":b.Loop==1?"노란 약점을 조준하고 마우스 왼쪽을 길게 누르세요.":"잔재에 다가가면 간섭을 해제합니다.",19);
        }
        if(mode==Mode.Replay||mode==Mode.Rewind)Center(0,v,1102,(mode==Mode.Replay?"전체 기록 ×4":"시간 되감기")+"     ENTER 건너뛰기",22,Blue);
    }
    float Window(string title,float h){
        float y=(height-h)/2;
        Fill(424,y,592,h,Panel);Fill(424,y,592,4,Purple);Text(460,y+30,520,title,26);
        return y+96;
    }
    void VideoUI(){
        float y=Window("화면 설정",454);
        if(Button(460,y,160,"2D  수직",!perspective))perspective=false;
        if(Button(640,y,160,"3D  추적",perspective&&follow)){perspective=true;follow=true;}
        if(Button(820,y,160,"3D  전체",perspective&&!follow)){perspective=true;follow=false;}
        if(perspective&&follow){
            Text(460,y+69,520,"마우스 감도     "+sensitivity.ToString("0.00")+"×",18,Blue);
            sensitivity=GUI.HorizontalSlider(new Rect(460,y+117,520,24),sensitivity,.2f,2.5f);
            Text(460,y+153,520,"마우스 회전    ·    휠 확대 / 축소    ·    Q 또는 휠 클릭 고정",16,Muted);
            if(Button(460,y+206,520,"시점과 감도 초기화")){yaw=game==null?0:ToBoss;orbit=0;pitch=30;zoom=8;sensitivity=1;}
        }else if(perspective){
            Text(460,y+69,515,"전체 카메라 각도     "+Mathf.RoundToInt(inclination)+"°",18,Muted);
            inclination=GUI.HorizontalSlider(new Rect(460,y+117,520,24),inclination,45,80);
            Text(460,y+153,515,"마우스 조준    ·    SPACE 점프    ·    SHIFT 구르기",17,Blue);
        }else Text(460,y+69,515,"위에서 내려다보는 고정 카메라    ·    SPACE 대시",18,Muted);
        if(Button(460,y+280,520,"확인",true)){
            PlayerPrefs.SetInt(Key+"follow",follow?1:0);PlayerPrefs.SetFloat(Key+"sensitivity",sensitivity);
            PlayerPrefs.SetInt(Key+"3D",perspective?1:0);PlayerPrefs.SetFloat(Key+"angle",inclination);PlayerPrefs.Save();video=false;
        }
    }
    void PauseUI(){
        if(help){
            float y=Window("플레이 방법",610);
            string[] hints={"WASD 이동   ·   마우스 왼쪽 버튼을 길게 눌러 연사",
                "3D 추적   마우스 시점   /   휠 거리   /   Q 또는 휠 클릭 보스 고정",
                "3D   SPACE 점프로 낮은 탄 회피   /   SHIFT 구르기   ·   2D   SPACE 대시","한 루프 안에 노란 약점을 노려 보스를 처치하세요.","사망하거나 시간이 끝나면 과거의 나와 함께 도전합니다.","잔재가 피격되면 사격과 각인이 잠시 멈춥니다.","사망 시점에 간섭을 막으면 잔재가 구원됩니다.","보스 체력이 절반이 되면 과거의 위치를 공격합니다.","F1 루프 넘기기     F2 저장     F3 불러오기     F4 무적"};
            for(int i=0;i<hints.Length;i++)Text(460,y+i*44,532,hints[i],15,i%2==0?Blue:Light);
            if(Button(460,y+419,520,"닫기",true))help=false;
            return;
        }
        float v=Window("일시정지",355);
        if(Button(460,v,250,"화면 설정"))video=true;
        if(Button(730,v,250,"데모 설정"))OpenSettings();
        if(Button(460,v+60,250,"플레이 방법"))help=true;
        if(Button(730,v+60,250,"타이틀")){game=null;history.Clear();SetMode(Mode.Title);}
        if(Button(460,v+168,520,"계속하기",true))paused=false;
    }
    void ReportUI(){
        Fill(0,0,1440,height,Dark,.75f);
        float y=Window("잔재 "+game.Loop.ToString("00")+"에 각인을 새기세요",492);
        Text(460,y,530,(game.frame/60f).ToString("0.0")+"초   ·   "+(game.record.reason=="timeout"?"시간 만료":game.cause)+"   ·   보스 피해 "+game.total,17,Blue);
        Text(460,y+40,530,"나 "+game.record.damage+"    /    잔재 "+(game.total-game.record.damage),17,Muted);
        for(int i=0;i<3;i++){
            int j=choices[i];
            if(Button(460,y+106+i*71,520,(i+1)+"     "+Names[j]+"     ·     "+(perspective&&j==4?"스태미나 회복 대기 −40%":Descriptions[j]),false,56)){Choose(i);return;}
        }
        Text(460,y+329,530,"잔재가 간섭을 받으면 각인 효과도 잠시 멈춥니다.",17,Muted);
    }
    void ResultUI(){
        Fill(0,0,1440,height,Dark,.75f);
        bool won=game.bossHP==0;
        float y=Window(won?"시간을 넘어섰습니다":"시간이 멈췄습니다",408);
        int rescued=0,lost=0;
        foreach(Echo e in game.echoes){if(e.saved>0)rescued++;if(e.failed)lost++;}
        int score=(8-game.Loop)*1000+rescued*200-lost*150+game.hp*100;
        string rank=game.Loop<=5&&lost==0?"S":game.Loop<=6?"A":"B";
        Text(460,y,520,"LOOP   "+game.Loop+" / 7       피해 "+game.total+"     구원 "+rescued+"     실패 "+lost,18,Blue);
        Text(460,y+64,520,won?rank+" 등급     "+score+"점":"노란 약점과 자정의 코어를 집중 공격하세요.",20,Yellow);
        if(Button(460,y+144,250,"기록 재생"))SetMode(Mode.Replay);
        if(Button(730,y+144,250,"타이틀")){game=null;history.Clear();SetMode(Mode.Title);}
        if(Button(460,y+217,520,"다시 하기",true))StartGame(false);
    }
    void OpenSettings(){
        draft=rules.Copy();tab=0;selected=training;
        if(game!=null){playerNow=game.hp;bossNow=game.bossHP;}
    }
    float cursor;
    float Slider(string name,float value,float low,float high,float step){
        Text(998,cursor,292,name,17);
        float next=GUI.HorizontalSlider(new Rect(998,cursor+42,393,22),value,low,high);
        string shown=value.ToString("0.##",CultureInfo.InvariantCulture);
        string edit=GUI.TextField(new Rect(1288,cursor,103,34),shown,6,number);
        float parsed;
        if(edit!=shown&&float.TryParse(edit,NumberStyles.Float,CultureInfo.InvariantCulture,out parsed)&&!float.IsNaN(parsed))next=parsed;
        cursor+=72;
        return Mathf.Clamp(Mathf.Round(next/step)*step,low,high);
    }
    int Number(string name,int value,int low,int high){return Mathf.RoundToInt(Slider(name,value,low,high,1));}
    void SettingsUI(){
        Fill(960,0,480,height,Panel);
        Text(998,26,340,"데모 설정",25);
        if(Button(1342,21,49,"×")){draft=null;return;}
        string[] sections={"능력","전투","잔재","패턴"};
        for(int i=0;i<4;i++)if(Button(998+100*i,86,93,sections[i],i==tab))tab=i;
        cursor=151;
        int bonus=game==null?0:game.buff[3];
        if(tab==0){
            int prev=draft.playerHP;
            draft.playerHP=Number("캐릭터 기본 체력",prev,1,100);
            if(prev!=draft.playerHP)playerNow=draft.playerHP+bonus;
            if(game!=null)playerNow=Number("캐릭터 현재 체력",playerNow,1,draft.playerHP+bonus);
            draft.damage=Number("캐릭터 공격력",draft.damage,1,500);
            prev=draft.bossHP;
            draft.bossHP=Number("보스 최대 체력",prev,1,100000);
            if(prev!=draft.bossHP)bossNow=draft.bossHP;
            if(game!=null)bossNow=Number("보스 현재 체력",bossNow,1,draft.bossHP);
            draft.bossDamage=Number("보스 공격력",draft.bossDamage,0,100);
            if(Button(998,cursor,393,draft.invincible?"무적 모드     ON":"무적 모드     OFF",draft.invincible))draft.invincible=!draft.invincible;
            Text(998,cursor+60,410,"기본 체력을 바꾸면 현재 체력도 회복됩니다.",16,Muted);
        }else if(tab==1){
            draft.move=Number("이동 속도",draft.move,80,600);
            draft.rate=Number("초당 발사 수",draft.rate,1,24);
            draft.cooldown=Slider("2D 대시 대기 시간 (초)",draft.cooldown,.5f,5,.1f);
            draft.weak=Number("약점 피해 배율",draft.weak,1,10);
            draft.bossSpeed=Number("보스 탄속 (%)",draft.bossSpeed,20,250);
            draft.enemyDamage=Number("일반 적 공격력",draft.enemyDamage,0,100);
        }else if(tab==2){
            draft.echoDamage=Number("잔재 공격력",draft.echoDamage,0,500);
            draft.bondRadius=Number("결속 반경",draft.bondRadius,20,250);
            draft.interferenceDuration=Slider("일반 간섭 (초)",draft.interferenceDuration,.5f,10,.5f);
            draft.markDuration=Slider("낙인 간섭 (초)",draft.markDuration,.5f,15,.5f);
            draft.rescueMinTime=Number("구원 최소 생존 시간 (초)",draft.rescueMinTime,1,30);
            GUI.enabled=game==null;
            draft.loopDuration=Number("루프 길이 (초)",draft.loopDuration,30,120);
            GUI.enabled=true;
            Text(998,cursor,400,"루프 길이는 타이틀에서만 변경됩니다.",16,Muted);
        }else{
            bool mobile=game==null?perspective:game.roaming;
            if(!mobile){
                Text(998,161,408,"3D 시점으로 게임을 시작해야 적용됩니다.",16,Yellow);
            }else{
                Text(998,151,405,"이동 보스   /   반복 연습할 공격 선택",17,Blue);
                if(Button(998,201,393,"자동    ·    보스 체력에 따라 전환",selected==Art.None))selected=Art.None;
                for(int i=1;i<Battle.ArtNames.Length;i++){
                    if(Button(998+200*((i-1)%2),259+57*((i-1)/2),193,Battle.ArtNames[i],(int)selected==i))selected=(Art)i;
                }
                Text(998,555,410,"잔재 사냥에는 생존 중인 잔재가 필요합니다.",15,Muted);
                Text(998,590,410,"자정에는 연습을 멈추고 코어가 노출됩니다.",15,Muted);
                Text(998,625,410,"연습 선택은 게임을 종료하면 초기화됩니다.",15,Muted);
            }
        }
        if(Button(998,height-82,165,"기본값 복원")){
            draft=new Rules();selected=Art.None;
            if(game!=null){draft.loopDuration=rules.loopDuration;playerNow=draft.playerHP+bonus;bossNow=draft.bossHP;}
        }
        if(Button(1175,height-82,216,"설정 적용",true)){
            rules=draft;draft=null;
            training=selected;
            if(game!=null){game.Apply(rules,playerNow,bossNow);game.Practice(training);}
            PlayerPrefs.SetString(Key+"rules",JsonUtility.ToJson(rules));PlayerPrefs.Save();
            Notify("설정을 적용했습니다.");
        }
    }
}
}

