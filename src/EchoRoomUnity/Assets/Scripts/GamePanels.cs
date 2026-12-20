using UnityEngine;
using System;
using System.Globalization;

namespace EchoRoom {
public partial class EchoGame {
    static readonly string[] Names={"속사","빈틈 사냥","관통탄","생명","잔상","넓은 결속","수호 잔재","공명","자정의 일격","봉인","확장 실린더"};
    static readonly string[] Descriptions={"리볼버 연사 속도 +25%  /  구원 시 +37.5%","반격 시 내 피해 +40%","일반 적을 관통합니다","최대 체력 +10","대시 대기 시간 −40%","결속 반경 +50%","주변 잔재를 보호합니다","0.5초 내 같은 적 합동 명중 +20%","마지막 총공격 피해 배율 +1","첫 낙인을 무효화합니다","장탄 수 +2발  /  구원 시 +3발"};
    const int Green=0x5aff9a;
    const int Blue=0xffcb8d,Purple=0xf8aa83,Muted=0xc4b7c2,Panel=0x201c2b,Dark=0x110f1d;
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
        Fill(x,y,w,h,primary?Blue:hover?0x71543c:0x403342);
        Fill(x,y+h-2,w,2,primary?0x895632:hover?Blue:0x725139);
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
        if(mode==Mode.Story||Dying){
            if(Dying)LastWords(left);else StoryPanel(left);
            GUI.matrix=old;return;
        }
        bool interactive=!Frozen&&mode!=Mode.Report&&mode!=Mode.Result;
        GUI.enabled=interactive;
        Fill(-left,0,1440+2*left,height*.1f,Dark);
        float top=height*.05f-21;
        if(mode==Mode.Title)TitleUI(left);
        else Hud(left);
        if(captured){
            Center(970,top+4,455,"R 장전   휠 거리   V 화면   P 설정   Backspace 포기",16,Muted);
        }else if(mode==Mode.Title||mode==Mode.Play||mode==Mode.Intro){
            if(Button(970,top,147,"카메라 설정"))video=true;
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
        Text(52,y+285,440,"확장 전장   ·   이동 보스   /   "+(training==Art.None?"자동 패턴":Battle.ArtNames[(int)training]),18,Muted);
        if(Button(52,y+352,373,"게임 시작      ENTER",true,60))StartGame(false);
        if(Button(52,y+428,373,"잔재 4명과 시작      DEMO",false,60))StartGame(true);
        Text(52,height-78,430,"WASD 이동    좌클릭 연사    SPACE 점프    SHIFT 구르기",15,Muted);
    }
    void CombatUI(float left){
        Impact hit=game.impact;
        if(hit.grade>0){
            float fade=Mathf.Pow(1f-hit.age/(float)hit.Duration,2);
            float axis=Mathf.Sin(hit.angle-Forward(yaw).Angle);
            float top=height*.1f;
            for(int i=0;i<18;i++){
                float alpha=(.14f+.09f*hit.grade)*fade*(1-i/18f);
                Fill(-left+i*4,top,4,height-top,0xe43626,alpha*(1+axis));
                Fill(1098-i*4,top,4,height-top,0xe43626,alpha*(1-axis));
                Fill(-left,top+i*2,1102+left,2,0xe43626,alpha*.5f);
                Fill(-left,height-2-i*2,1102+left,2,0xe43626,alpha*.5f);
            }
        }
        // Projection uses the active viewport, including letterboxing and the right panel.
        Vector2 middle=view.pixelRect.center;
        Vector3 screen=autoAim?view.WorldToScreenPoint(ArenaMesh.World(game.core,63*Battle.WardenScale+game.pose.height))
                              :new Vector3(middle.x,middle.y,1);
        float x=screen.x/scale-left,y=height-screen.y/scale;
        float kick=KickCurve(reticleAge)*(mintKick?.7f:1);
        y-=kick*16;
        int tint=autoAim?Yellow:Light;
        // E follows the camera even when normal rounds are locked to the boss.
        if(autoAim&&game.CanCorrupt&&game.echoes.Count>0&&game.greenWait==0){
            float cx=middle.x/scale-left,cy=height-middle.y/scale-(mintKick?kick*16:0);
            Fill(cx-3,cy-3,6,6,Dark);
            Fill(cx-2,cy-2,4,4,Green);
        }
        if(!(autoAim&&game.pose.vanished)&&screen.z>0&&x>-left+18&&x<1084&&y>height*.1f+20&&y<height-24){
            for(int i=-1;i<=1;i+=2){
                Fill(x+(10+kick*3)*i-4,y-1,8,2,tint);
                Fill(x-1,y+(10+kick*3)*i-4,2,8,tint);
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
        if(game.roaming)foreach(Cover c in Battle.Covers)Dot(c.center,c.tree?8:10,0x9b8370);
        if(!game.pose.vanished){
            Dot(game.core,game.roaming?12:17,game.Exposed||game.midnight?Yellow:Purple);
        }
        if(game.PortalVisible)Dot(game.portal,9,Yellow);
        if(game.pattern==Art.Past||game.pattern==Art.Hand||game.pattern==Art.Hunt)Dot(game.anchor,7,Hot);
        foreach(Enemy e in game.enemies)Dot(e.pos,6,Hot);
        foreach(Shot shot in game.shots)if(shot.owner<0)Dot(shot.pos,2,shot.owner==-2?Hot:0xffb869);
        foreach(Echo e in game.echoes)if(!e.ended)Dot(e.body.Pos,e.fallen?9:5,e.fallen?Hot:e.saved>0?Yellow:e.pulse>0?Green:0x8598ce);
        for(int i=1;i<=3;i++)Dot(game.pos+Forward(yaw)*(i*21),3,Light);
        Dot(game.pos,7,Blue);
        Fill(u,z-36,186,33,Dark,.86f);
        Center(u,z-37,186,autoAim?"자동 조준 켜짐":"자동 조준 꺼짐",15,autoAim?Yellow:Blue);
    }
    void Hud(float left){
        Battle b=game;float y=height*.05f-18;
        Text(24,y,175,"LOOP   "+b.Loop.ToString("00")+" / 07",19,Blue);
        Text(194,y-12,410,"크로노 이터      "+(b.midnight&&b.roaming?"자정 · 최후의 발악":b.midnight?"자정 · 총공격":b.Exposed?"반격 기회":b.roaming?"P"+b.Stage+"   "+Battle.ArtNames[(int)b.pattern]:b.phase?"기억의 각성":"초침"),17,Purple);
        Text(592,y-12,198,b.bossHP.ToString("N0")+" / "+rules.bossHP.ToString("N0"),16,Light,TextAnchor.MiddleRight);
        Fill(194,y+26,596,10,0x353456);Fill(194,y+26,596*b.bossHP/(float)rules.bossHP,10,b.Exposed||b.midnight?Yellow:b.phase?Hot:Purple);
        Center(800,y,152,((b.Limit-b.frame)/60f).ToString("0.0")+"s",27,Blue);
        Fill(0,height*.1f-4,1102*b.frame/(float)b.Limit,4,Blue);
        Fill(1102,height*.1f,338+left,height,Panel);
        float v=height*.1f+25;
        Text(1128,v,280,"현재의 나      "+(rules.invincible?"무적   ":"")+b.hp+" / "+b.maxHP,20,Blue);
        Fill(1128,v+46,282,11,0x373858);
        if(b.frame<b.hitUntil){
            Fill(1128,v+46,282f*Mathf.Min(b.maxHP,b.hp+b.lastHit)/b.maxHP,11,Hot);
            Text(1340,v,70,"−"+b.lastHit,19,Hot,TextAnchor.MiddleRight);
        }
        Fill(1128,v+46,282f*b.hp/b.maxHP,11,Blue);
        int color=b.tired>0?Hot:0x83efad;
        Text(1128,v+71,282,"스태미나   "+Mathf.FloorToInt(b.stamina)+" / 100",17,color);
        Text(1300,v+71,110,b.impact.Down?"넘어짐":b.tired>0?"부족":b.rollFrame>0?b.Dodging?"회피":"구르기":b.lift>0?"공중":"",16,color,TextAnchor.MiddleRight);
        Fill(1128,v+113,282,8,0x373858);Fill(1128,v+113,282*b.stamina/100,8,color);
        Text(1128,v+143,280,"과거의 잔재",20);
        if(b.bondLock>0)Text(1260,v+143,150,"결속 차단 "+(b.bondLock/60f).ToString("0.0"),16,Hot,TextAnchor.MiddleRight);
        if(b.roaming&&b.pattern==Art.Hunt)Text(1270,v+143,140,"표적   "+(b.hunt+1).ToString("00"),16,Hot,TextAnchor.MiddleRight);
        for(int i=0;i<6;i++){
            float z=v+188+49*i;Fill(1128,z,282,41,0x332b3a);
            Text(1138,z+3,38,(i+1).ToString("00"),16,ArenaMesh.Palette[i]);
            if(i>=b.echoes.Count){Text(1180,z+3,220,"기록 없음",16,0x978371);continue;}
            Echo e=b.echoes[i];
            bool target=(b.pattern==Art.Hunt&&i==b.hunt)||(b.Ritual&&b.pattern!=Art.Toll&&e==b.RitualTarget&&!b.interrupted);
            string name=e.fallen?"타락  ·  "+Mathf.Max(0,Battle.CleanseCost-e.purified):e.tape.effect<0?"각인 없음":Names[e.tape.effect];
            Text(1173,z+1,129,name,15,e.fallen?Hot:e.jam>0&&!e.ended?Muted:e.saved>0?Yellow:Light);
            string s=e.ended?(e.tape.effect<0?"종료":e.failed?"실패 · 유지":"각인 유지"):
                e.saved>0?(e.tape.effect<0?"구원 · 지원":e.tape.effect==2||e.tape.effect==9?"구원 · 강화":"구원 150%"):
                e.fallen?"복귀 "+((b.ReturnTicks-e.fallenAge)/60f).ToString("0.0")+"초":
                e.jam>0?"간섭 "+(e.jam/60f).ToString("0.0"):e.pulse>0?"정화 완료":
                e.taint>0?"오염 "+e.taint+"%":target?"표적":e.body.Loading?"장전 중":e.bound?"결속":"재생";
            Text(1294,z+1,104,s,15,e.fallen||target||e.taint>=70?Hot:e.pulse>0?Green:e.saved>0?Yellow:e.jam>0?Purple:Blue,TextAnchor.MiddleRight);
            if(!e.ended&&e.saved==0){
                Fill(1128,z+39,282*Mathf.Clamp01(1f-b.frame/(float)e.tape.frames.Count),2,Blue);
                if(e.taint>0)Fill(1128,z+34,282*(e.fallen?1-e.fallenAge/(float)b.ReturnTicks:e.taint*.01f),3,Hot);
            }
        }
        Text(1128,v+500,305,"누적 피해    "+b.total.ToString("N0"),21);
        if(b.frame<b.resonanceUntil)Text(1302,v+500,104,"공명 +"+b.resonanceBonus,16,Green,TextAnchor.MiddleRight);
        Text(1128,v+528,300,"나  "+b.record.damage+"      잔재  "+(b.total-b.record.damage),16,Blue);
        SkillRow(b,v+604);
        if(height>856)Center(1114,v+708,312,"ALT 커서   ·   ESC 정지   ·   R 장전",15,Muted);
        if(mode==Mode.Play){
            foreach(Echo e in b.echoes){
                if(e.ended||e.saved>0)continue;
                Vector3 q=view.WorldToScreenPoint(ArenaMesh.World(e.body.Pos,55*Battle.PilgrimScale+e.body.lift));
                if(q.z<=0||!view.pixelRect.Contains(q)||q.y>view.pixelRect.yMax-36*scale||q.x/scale-left>1050)continue;
                int remain=e.tape.frames.Count-b.frame;
                bool ready=e.saved==0&&remain<=180&&e.tape.reason=="death"&&e.tape.frames.Count>=rules.rescueMinTime*60;
                string tag=(b.echoes.IndexOf(e)+1).ToString("00");
                if(e.fallen)tag+="  타락 "+((b.ReturnTicks-e.fallenAge)/60f).ToString("0.0");
                else if(e.pulse>0)tag+="  정화";
                else if(ready)tag+=" · "+(remain/60f).ToString("0.0");
                else if(e.taint>0)tag+="  "+e.taint+"%";
                Center(q.x/scale-left-68,height-q.y/scale-35,136,tag,15,e.fallen||e.taint>=70?Hot:e.pulse>0?Green:ready||e.saved>0?Yellow:Blue);
            }
            if(ThirdPerson){
                CombatUI(left);
                if(b.roaming)AmmoDisplay(b);
            }
            if((b.Exposed&&!(b.pattern==Art.Bell&&b.WaveRadius<(b.pos-b.landing).Length+14))||b.midnight){
                int remaining=b.midnight?b.Limit-b.frame:b.OpeningLeft;
                string label=b.FinalVisible?"교차선 회피":b.midnight?"자정 · 총공격":"반격 기회";
                string mult="피해 ×"+b.BossMultiplier(true).ToString("0.#");
                if(!b.midnight&&b.buff[1]>0)mult="나 ×"+b.BossMultiplier(true).ToString("0.#")+"   잔재 ×"+b.BossMultiplier(false).ToString("0.#");
                string seconds=(Mathf.Ceil(remaining/6f)/10f).ToString("0.0")+"초";
                float fraction=b.midnight?remaining/(float)Battle.MidnightTicks:remaining/(float)b.OpeningTicks;
                CastBar(v,label+"    ·    "+seconds,mult+(b.FinalVisible?"     바닥 교차선 이탈":""),fraction,Yellow);
            }else if(b.roaming&&b.pattern!=Art.None){
                int remaining=b.beat-b.age,duration=b.beat;
                if(b.CastingRewind){duration=Battle.Windup;remaining=duration-b.age;}
                if(b.Stasis)duration=Battle.FreezeDuration;
                if(b.bondLock>0){duration=4*Battle.FPS;remaining=b.bondLock;}
                if(b.interrupted&&b.Ritual||b.pattern==Art.HealthRewind&&b.rewindBlocked)remaining=0;
                if(b.pattern==Art.Sweep&&remaining<0&&remaining>-(b.Passes-1)*48)remaining=(remaining%48+48)%48;
                if(b.pattern==Art.Feint&&remaining< -26)remaining+=59;
                if(b.pattern==Art.Rift||b.pattern==Art.Collapse){
                    int n=b.pattern==Art.Rift?5:12;
                    for(int i=1;i<n&&remaining<0;i++)remaining=b.Delay(i)-b.age;
                }
                bool safe=b.InCover;
                int signal=safe?Green:b.pattern==Art.Erase?Hot:b.Stasis?0x72f2ff:remaining<15?Yellow:Light;
                string timer=remaining>0?"    ·    "+(Mathf.Ceil(remaining/6f)/10f).ToString("0.0")+"초":"";
                string info=safe?"엄폐 중   ·   공격이 끝날 때까지 유지":b.Tip;
                if(!safe&&b.pattern==Art.Sweep)info="바위나 나무 뒤로 이동하거나 점프";
                if(!safe&&b.pattern==Art.Bell&&b.age>=b.beat)info="충격파를 향해 점프하거나 엄폐";
                string extra=b.Exposed?"    ·    반격 ×"+b.BossMultiplier(true).ToString("0.#"):"";
                CastBar(v,Battle.ArtNames[(int)b.pattern]+timer+extra,info,1-(float)remaining/Mathf.Max(1,duration),signal);
            }
            if(b.frame<b.noticeUntil)Center(260,v+55,580,b.message,18,Yellow);
        }
        if(mode==Mode.Intro&&b.echoes.Count>0){
            Fill(342,v-6,418,45,Dark,.86f);
            Center(343,v,416,"LOOP  "+b.Loop.ToString("00")+"    ·    잔재 "+b.echoes.Count+"명 합류",19,Blue);
        }else if(mode==Mode.Intro||mode==Mode.Finale){
            Fill(0,height/2-76,1102,152,Dark,.88f);
            Center(0,height/2-39,1102,mode==Mode.Intro?"LOOP    "+b.Loop.ToString("00")+" / 07":b.bossHP==0?"시간을 넘어섰습니다":"시간이 멈췄습니다",32,Blue);
            Center(0,height/2+18,1102,ThirdPerson&&mode==Mode.Intro?"좌클릭 사격    ·    R 장전    ·    ALT 커서    ·    ESC 정지":b.Loop==1?"큰 기술 뒤 금빛으로 변한 보스를 공격하세요.":"잔재에 다가가면 간섭을 해제합니다.",19);
        }
        if(mode==Mode.Replay||mode==Mode.Rewind)Center(0,v,1102,(mode==Mode.Replay?"전체 기록 ×4":"시간 되감기")+"     ENTER 건너뛰기",22,Blue);
    }
    float Window(string title,float h){
        float y=(height-h)/2;
        Fill(424,y,592,h,Panel);Fill(424,y,592,4,Purple);Text(460,y+30,520,title,26);
        return y+96;
    }
    void VideoUI(){
        float y=Window("카메라 설정",442);
        Text(460,y,520,"마우스 감도     "+sensitivity.ToString("0.00")+"×",18,Blue);
        sensitivity=GUI.HorizontalSlider(new Rect(460,y+45,520,24),sensitivity,.2f,2.5f);
        Text(460,y+70,520,"카메라 거리     "+zoom.ToString("0.00")+" m    ·    휠로 조절",17,Muted);
        zoom=GUI.HorizontalSlider(new Rect(460,y+114,520,24),zoom,1.85f,10.5f);
        if(Button(460,y+158,250,"왼쪽 어깨",leftShoulder))leftShoulder=true;
        if(Button(730,y+158,250,"오른쪽 어깨",!leftShoulder))leftShoulder=false;
        if(Button(460,y+217,520,"시점과 감도 초기화")){
            yaw=0;pitch=DefaultPitch;zoom=DefaultDistance;sensitivity=1;leftShoulder=false;
        }
        if(Button(460,y+276,520,"확인",true)){
            PlayerPrefs.SetInt(Key+"leftShoulder",leftShoulder?1:0);
            PlayerPrefs.SetFloat(Key+"distance",zoom);
            PlayerPrefs.SetFloat(Key+"sensitivity",sensitivity);
            PlayerPrefs.Save();video=false;
        }
    }
    void PauseUI(){
        if(help){
            float y=Window("플레이 방법",610);
            string[] hints={"WASD 이동   ·   좌클릭 연사   ·   R 장전   ·   Backspace 포기",
                "마우스 회전   /   휠 거리   /   ALT 커서   /   P → 전투에서 자동 조준",
                "SPACE 점프로 낮은 탄 회피   /   SHIFT 구르기","큰 기술 뒤 금빛 시계가 뜨면 보스 전신에 추가 피해","E 정화탄으로 타락과 간섭 해제   /   타락 잔재는 일반 사격도 가능","2페이즈부터 타락 주의   /   시간 말소는 엄폐 또는 구르기","사망 시점에 간섭을 막으면 잔재가 구원됩니다.","자정에는 피해 2배   /   바닥의 교차선을 피하세요","F1 루프 넘기기     F2 저장     F3 불러오기     F4 무적"};
            for(int i=0;i<hints.Length;i++)Text(460,y+i*44,532,hints[i],15,i%2==0?Blue:Light);
            if(Button(460,y+419,520,"닫기",true))help=false;
            return;
        }
        float v=Window("일시정지",355);
        if(Button(460,v,250,"카메라 설정"))video=true;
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
            if(Button(460,y+106+i*71,520,(i+1)+"     "+Names[j]+"     ·     "+(j==4?"스태미나 회복 대기 −40%":Descriptions[j]),false,56)){Choose(i);return;}
        }
        Text(460,y+329,530,"소멸 후에도 각인은 유지되며 구원하면 강화됩니다.",17,Muted);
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
        Text(460,y+64,520,won?rank+" 등급     "+score+"점":"큰 기술 직후의 반격 기회와 자정에 집중 공격하세요.",20,Yellow);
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
    int PowerField(string title,int value,int row,int col){
        float x=998+col*205,y=145+row*68;
        Text(x,y,138,title,15);
        int next=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x,y+40,187,20),value,0,100));
        string shown=value.ToString();
        string typed=GUI.TextField(new Rect(x+137,y,50,32),shown,3,number);
        int edited;
        if(typed!=shown&&int.TryParse(typed,out edited))next=edited;
        return Mathf.Clamp(next,0,100);
    }
    void DamagePanel(){
        HitPower hit=draft.power;
        hit.hand=PowerField("멈춰진 초침",hit.hand,0,0);
        hit.sweep=PowerField("시계 베기",hit.sweep,0,1);
        hit.past=PowerField("과거의 처형",hit.past,1,0);
        hit.rift=PowerField("시간 균열",hit.rift,1,1);
        hit.bell=PowerField("종말의 종",hit.bell,2,0);
        hit.collapse=PowerField("시계 붕괴",hit.collapse,2,1);
        hit.feint=PowerField("가짜 빈틈 1타",hit.feint,3,0);
        hit.counter=PowerField("가짜 빈틈 2타",hit.counter,3,1);
        hit.reverse=PowerField("시간 역행",hit.reverse,4,0);
        hit.stop=PowerField("시간 정지",hit.stop,4,1);
        hit.mark=PowerField("기억의 낙인",hit.mark,5,0);
        hit.bullet=PowerField("보스 일반 탄",hit.bullet,5,1);
        if(game!=null&&!game.roaming)hit.charger=PowerField("돌진충",hit.charger,6,0);
        else hit.ram=PowerField("추의 강타",hit.ram,6,0);
        hit.turret=PowerField("포탑",hit.turret,6,1);
        hit.lastStand=PowerField("최후의 발악",hit.lastStand,7,0);
        Text(1204,628,188,"보스 공격력  "+draft.bossDamage+"%",16,Blue);
        Text(998,686,400,"잔재 사냥은 잔재에게만 간섭을 일으킵니다.",15,Muted);
    }
    void SettingsUI(){
        Fill(960,0,480,height,Panel);
        Text(998,26,340,"데모 설정",25);
        if(Button(1342,21,49,"×")){draft=null;return;}
        string[] sections={"능력","전투","잔재","패턴","피해"};
        for(int i=0;i<sections.Length;i++)if(Button(998+80*i,86,73,sections[i],i==tab))tab=i;
        cursor=151;
        int bonus=game==null?0:game.HealthBonus;
        if(tab==0){
            int prev=draft.playerHP;
            draft.playerHP=Number("캐릭터 기본 체력",prev,1,500);
            if(prev!=draft.playerHP)playerNow=draft.playerHP+bonus;
            if(game!=null)playerNow=Number("캐릭터 현재 체력",playerNow,1,draft.playerHP+bonus);
            draft.damage=Number("리볼버 한 발 피해",draft.damage,1,500);
            prev=draft.bossHP;
            draft.bossHP=Number("보스 최대 체력",prev,1,100000);
            if(prev!=draft.bossHP)bossNow=draft.bossHP;
            if(game!=null)bossNow=Number("보스 현재 체력",bossNow,1,draft.bossHP);
            draft.bossDamage=Number("보스 공격력 (%)",draft.bossDamage,0,300);
            if(Button(998,cursor,393,draft.invincible?"무적 모드     ON":"무적 모드     OFF",draft.invincible))draft.invincible=!draft.invincible;
            Text(998,cursor+60,410,"기본 체력을 바꾸면 현재 체력도 회복됩니다.",16,Muted);
        }else if(tab==1){
            draft.move=Number("이동 속도",draft.move,80,600);
            draft.rate=Number("리볼버 초당 발사 수",draft.rate,1,24);
            draft.reloadSeconds=Slider("장전 시간 (초)",draft.reloadSeconds,.5f,3,.05f);
            draft.weak=Number("반격 피해 배율",draft.weak,1,10);
            draft.bossSpeed=Number("보스 탄속 (%)",draft.bossSpeed,20,250);
            draft.enemyDamage=Number("일반 적 공격력 (%)",draft.enemyDamage,0,300);
            if(Button(998,cursor,393,draft.autoAim?"보스 자동 조준     ON":"보스 자동 조준     OFF",draft.autoAim))
                draft.autoAim=!draft.autoAim;
            cursor+=52;
            draft.knockback=Number("피격 넉백 거리 (%)",draft.knockback,0,150);
            Text(998,cursor,400,"자동 조준 잔재는 0.25초 전의 위치를 조준합니다.",15,Muted);
        }else if(tab==2){
            draft.echoDamage=Number("잔재 공격력",draft.echoDamage,0,500);
            draft.bondRadius=Number("결속 반경",draft.bondRadius,20,250);
            draft.interferenceDuration=Slider("일반 간섭 (초)",draft.interferenceDuration,.5f,10,.5f);
            draft.markDuration=Slider("낙인 간섭 (초)",draft.markDuration,.5f,15,.5f);
            draft.returnSeconds=Number("타락 후 자동 복귀 (초)",draft.returnSeconds,1,30);
            draft.rescueMinTime=Number("구원 최소 생존 시간 (초)",draft.rescueMinTime,1,30);
            GUI.enabled=game==null;
            draft.loopDuration=Number("루프 길이 (초)",draft.loopDuration,30,120);
            GUI.enabled=true;
            Text(998,cursor,400,"루프 길이는 타이틀에서만 변경됩니다.",16,Muted);
        }else if(tab==4)DamagePanel();
        else{
            bool mobile=game==null||game.roaming;
            if(!mobile){
                Text(998,161,408,"이전 클래식 기록에서는 패턴 연습을 사용할 수 없습니다.",16,Yellow);
            }else{
                for(int i=0;i<Battle.ArtNames.Length;i++){
                    Art art=(Art)i;
                    string title=art==Art.None?"자동":Battle.ArtNames[i];
                    if(Button(998+200*(i%2),146+44*(i/2),193,title,selected==art,39))selected=art;
                }
                int threshold=selected==Art.HealthRewind?30:Battle.RequiredStage(selected)==3?20:Battle.RequiredStage(selected)==2?50:0;
                string hint=threshold==0?"선택한 패턴을 반복합니다. 자정에는 중단됩니다.":
                    selected==Art.HealthRewind?"체력 30% 이하 · 루프당 1회, 직접 피해 100으로 저지":
                    threshold==20?"3페이즈 · 나무와 바위 뒤 청록 구역에서 엄폐":
                    "2페이즈부터 · 재생 중인 잔재가 필요합니다.";
                Text(998,598,410,hint,15,Muted);
                if(game!=null&&threshold>0){
                    int required=Mathf.Max(1,draft.bossHP*threshold/100);
                    if(Button(998,644,393,"보스 체력 "+threshold+"%로 설정",bossNow==required))bossNow=required;
                }else Text(998,644,410,"전투 중에 보스 체력을 낮춰 연습할 수 있습니다.",15,Muted);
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
            PlayerPrefs.SetString(CombatKey,JsonUtility.ToJson(rules));PlayerPrefs.Save();
            Notify("설정을 적용했습니다.");
        }
    }
}
}

