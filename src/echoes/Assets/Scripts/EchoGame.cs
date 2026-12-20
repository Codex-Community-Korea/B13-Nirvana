using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EchoRoom {
[ExecuteAlways, RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public partial class EchoGame : MonoBehaviour {
    public Camera view;
    public Rules rules=new Rules();
    enum Mode { Title, Intro, Play, Rewind, Report, Finale, Replay, Result, Story }
    Mode mode;
    ArenaMesh arena;
    Material surface;
    Battle game;
    readonly List<Record> history=new List<Record>();
    List<Record> replay;
    int[] choices;
    int longest;
    float clock,accumulator,slow,hitStop;
    bool paused,help,video,muted,quick,armed,jump,captured,cleanse;
    bool autoAim {get{return rules.autoAim;}}
    bool mobileRun;
    const float DefaultPitch=6f,DefaultDistance=2.35f;
    float yaw,pitch=DefaultPitch,zoom=DefaultDistance,sensitivity=1;
    bool leftShoulder,loadKey,tap;
    float Shoulder {
        get{
            float overhead=Mathf.SmoothStep(0,1,Mathf.InverseLerp(47,86,Mathf.Abs(pitch)));
            float pulledBack=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,8,zoom));
            return (leftShoulder?-1:1)*Mathf.Min(.36f,.154f*zoom)*(1-overhead)*(1-pulledBack);
        }
    }
    bool InCombat {get{return mode==Mode.Play||mode==Mode.Intro;}}
    bool Dying {get{return mode==Mode.Play&&game!=null&&game.finishProgress>0;}}
    bool ThirdPerson {get{return InCombat;}}
    bool PointerFree {get{return Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);}}
    static Point Forward(float degrees){return Point.Dir((degrees-90)*Mathf.Deg2Rad);}
    void Capture(bool value){
        if(value==captured&&(!value||Cursor.lockState==CursorLockMode.Locked))return;
        captured=value;
        Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!value;
    }
    void Look(){
        bool was=captured;
        Capture(ThirdPerson&&!Frozen&&!PointerFree&&Application.isFocused);
        if(!ThirdPerson||!captured||!was)return;
        RotateView(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"),Input.mouseScrollDelta.y);
    }
    void RotateView(float dx,float dy,float scroll){
        yaw=Mathf.Repeat(yaw+dx*2.2f*sensitivity,360f);
        pitch=Mathf.Clamp(pitch-dy*1.65f*sensitivity,-90f,90f);
        zoom=Mathf.Clamp(zoom*Mathf.Pow(.85f,scroll),1.85f,10.5f);
    }
    Point Relative(Point axes){
        if(!ThirdPerson)return axes;
        return Forward(yaw)*(-axes.y)+Forward(yaw+90)*axes.x;
    }
    float RenderBlend {get{return game!=null&&game.finishProgress>0?Mathf.Clamp01(game.finishProgress*3):mode==Mode.Play&&!game.Stasis&&hitStop<=0?Mathf.Clamp01(accumulator):1;}}
    void FollowCamera(){
        // Targeting never drives the camera, including during a time gate or leap.
        Frame visual=ArenaMesh.Latest(game,RenderBlend);
        Sunset(visual);
        Vector3 player=ArenaMesh.World(visual.Pos,0);
        Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        Vector3 right=Quaternion.Euler(0,yaw,0)*Vector3.right;
        float far=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,9,zoom));
        float steep=Mathf.SmoothStep(0,1,Mathf.InverseLerp(37,82,pitch));
        Vector3 focus=player+right*Shoulder+forward*(zoom*.23f*far*(1-steep));
        float shoulderHeight=1.62f*Battle.PilgrimScale;
        focus.y=Mathf.Lerp(shoulderHeight,1.04f*Battle.PilgrimScale,Mathf.Max(far,steep))+visual.lift*ArenaMesh.Unit*.48f;
        view.fieldOfView=60;
        view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        Vector3 eye=focus-view.transform.forward*zoom;
        float up=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-16,-62,pitch));
        eye.y=Mathf.Max(.48f,eye.y);
        eye=Vector3.Lerp(eye,player-forward*1.7f+Vector3.up*.55f,up);
        game.sightOffset=Shoulder/ArenaMesh.Unit;
        // A short rearward shove, then a smaller, damped return. Render-only:
        // neither cursor direction nor the yaw used by ViewTarget is modified.
        float t=reticleAge;
        float strength=t<.22f?(mintKick?.48f:1f)*Mathf.Exp(-16*t)*(1-Mathf.SmoothStep(0,1,t/.22f)):0;
        float kick=strength*Mathf.Cos(t*53);
        float shake=strength*Mathf.Sin(t*106);
        view.transform.position=eye+view.transform.rotation*new Vector3(.016f*shake,.026f*kick,-.105f*kick);
        view.transform.rotation*=Quaternion.Euler(-.85f*kick,.18f*shake,-.38f*shake);
        Impact hit=visual.impact;
        if(hit.Toss>0&&hit.age<hit.Duration){
            float jolt=Mathf.Sin(Mathf.PI*(hit.age+RenderBlend)/hit.Duration);
            Point away=Point.Dir(hit.angle);
            view.transform.position-=new Vector3(away.x,0,-away.y)*Mathf.Min(.68f,hit.Distance*.009f)*jolt;
            view.transform.position+=Vector3.up*.15f*jolt;
        }
        if(game.finishProgress>0)FinalCamera();
        surface.SetVector("_SightTarget",player+Vector3.up*(.86f*Battle.PilgrimScale+visual.lift*ArenaMesh.Unit));
    }
    readonly Vector4[] coverShade=new Vector4[Battle.Covers.Length];
    static Vector4 ShadeAt(Point p,float radius,float length){
        Vector3 at=ArenaMesh.World(p,0);
        return new Vector4(at.x,at.z,radius,length);
    }
    Vector4 ShotLight(){
        if(ThirdPerson&&game!=null)foreach(var s in game.reports){
            if(s.slot!=6||s.tick==0||game.frame-s.tick>=4)continue;
            Vector3 p=ArenaMesh.World(s.tip,s.height);
            return new Vector4(p.x,p.y,p.z,(1-(game.frame-s.tick+RenderBlend)/5f)*(s.green?-1:1));
        }
        return Vector4.zero;
    }
    void Sunset(Frame sample){
        for(int j=0;j<coverShade.Length;j++){
            Cover c=Battle.Covers[j];
            coverShade[j]=game!=null&&game.roaming?ShadeAt(c.center,c.tree?.64f:1.25f,c.tree?8.6f:3.2f):new Vector4(200,200,1,1);
        }
        surface.SetVectorArray("_CoverShade",coverShade);
        surface.SetFloat("_DuskTime",game==null||mode==Mode.Intro?clock:game.frame/60f+(game.echoes.Count>0?1.5f:0));
        float dissolve=game==null?0:game.finishProgress;
        float lightStage=InCombat&&game!=null?game.VisibleForm:1;
        if(Cutting){
            float k=game.cutStage==2?1.18f:2.59f;
            lightStage=game.cutStage-1+Mathf.SmoothStep(0,1,Mathf.InverseLerp(k-.2f,k+.61f,game.cutTime));
        }
        surface.SetFloat("_PhaseTint",lightStage-1);
        surface.SetVector("_HeroShadow",dissolve>0?new Vector4(200,200,1,1):ShadeAt(sample.Pos,.31f*Battle.PilgrimScale,2.5f*Battle.PilgrimScale+sample.lift*.02f));
        surface.SetVector("_RootShadow",sample.bossPose.vanished||dissolve>.55f?new Vector4(200,200,1,1):ShadeAt(sample.bossAt,1.04f*Battle.WardenScale,5.6f*Battle.WardenScale));
        Vector4 flash=Vector4.zero;
        if(ThirdPerson&&game!=null){
            foreach(var hit in game.impacts){
                float k=hit.force*Mathf.Clamp01(1-(game.frame-hit.at-1+RenderBlend)/5f);
                if(k<=flash.w)continue;
                Vector3 at=ArenaMesh.World(hit.Contact,hit.height);
                flash=new Vector4(at.x,at.y,at.z,k);
            }
        }
        flash.w*=Mathf.Clamp01(1-dissolve*12);
        surface.SetVector("_ShellHit",flash);
        surface.SetVector("_GunLight",ShotLight()*Mathf.Clamp01(1-dissolve*15));
    }
    string status="";
    float statusTime;
    AudioSource speaker;
    Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    Font typeface;
    const string Key="echoes.v1.";
    const string CombatKey="echoes.v3.rules",PreviousKey="echoes.v2.rules";
    static void UpgradeCylinder(Rules current){
        // Retain deliberate overrides of the old pistol settings.
        var defaults=new Rules();
        if(current.damage==10)current.damage=defaults.damage;
        if(current.echoDamage==10)current.echoDamage=defaults.echoDamage;
        if(current.rate==8)current.rate=defaults.rate;
        current.reloadSeconds=defaults.reloadSeconds;
    }
    static void ImportOldRules(string json,Rules current){
        // Carry over unrelated preferences. Old hit counts are not HP or percentages.
        JsonUtility.FromJsonOverwrite(json,current);
        current.playerHP=100;
        current.bossDamage=current.bossDamage==0?0:100;
        current.enemyDamage=current.enemyDamage==0?0:100;
        current.power=new HitPower();
    }
    bool Frozen {get{return paused||help||video;}}
    string FilePath {get{return Path.Combine(Application.persistentDataPath,"echoes.json");}}
    void OnEnable(){
        if(!view)return;
        arena=new ArenaMesh();
        ArenaMesh.WarmForms();
        surface=new Material(Resources.Load<Shader>("EchoSurface")){hideFlags=HideFlags.DontSave};
        surface.SetTexture("_Player",Resources.Load<Texture2D>("player"));
        surface.SetTexture("_Memories",Resources.Load<Texture2D>("echo-reference"));
        surface.SetTexture("_PlayerBack",Resources.Load<Texture2D>("player-back"));
        surface.SetTexture("_Warden",Resources.Load<Texture2D>("boss"));
        surface.SetTexture("_Forest",Resources.Load<Texture2D>("background"));
        GetComponent<MeshFilter>().sharedMesh=arena.mesh;
        GetComponent<MeshRenderer>().sharedMaterial=surface;
        if(Application.isPlaying){
            Application.targetFrameRate=120;
            bool updated=PlayerPrefs.HasKey(CombatKey);
            if(updated||PlayerPrefs.HasKey(PreviousKey)){
                string settings=PlayerPrefs.GetString(updated?CombatKey:PreviousKey);
                JsonUtility.FromJsonOverwrite(settings,rules);
                if(!settings.Contains("\"lastStand\"")){
                    rules.power.ram=32;rules.power.lastStand=28;rules.knockback=100;
                }
            }
            else if(PlayerPrefs.HasKey(Key+"rules"))ImportOldRules(PlayerPrefs.GetString(Key+"rules"),rules);
            if(!updated&&(PlayerPrefs.HasKey(PreviousKey)||PlayerPrefs.HasKey(Key+"rules")))UpgradeCylinder(rules);
            sensitivity=PlayerPrefs.GetFloat(Key+"sensitivity",1);
            leftShoulder=PlayerPrefs.GetInt(Key+"leftShoulder",0)!=0;
            zoom=Mathf.Clamp(PlayerPrefs.GetFloat(Key+"distance",DefaultDistance),1.85f,10.5f);
            typeface=Font.CreateDynamicFontFromOSFont(new string[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},21);
            rules.autoAim=PlayerPrefs.GetInt(Key+"aim",rules.autoAim?1:0)!=0;
            LoadFoley();
            OpenLake();
        }
        if(!Application.isPlaying||mode!=Mode.Title){PositionCamera();arena.Build(null,true,0,null);}
    }
    void Release(UnityEngine.Object obj){
        if(obj==null)return;
        if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
    }
    void OnDisable(){
        CloseLake();
        Capture(false);
        if(arena!=null)Release(arena.mesh);
        foreach(var src in score)if(src)Release(src);
        activeTrack=-1;
        Release(surface);Release(speaker);Release(typeface);ReleaseFaces();
        Release(preview);
        clips.Clear();
    }
    void PositionCamera(){
        view.rect=new Rect(0,0,1,1);
        const float a=60;
        view.orthographic=false;
        if(ThirdPerson&&game!=null){FollowCamera();return;}
        Sunset(game==null?new Frame(new Point(490,514),0,false,false):ArenaMesh.Latest(game,1));
        view.transform.rotation=Quaternion.Euler(a,0,0);
        view.transform.position=Vector3.up*.3f-view.transform.forward*50;
        float aspect=Mathf.Max(.1f,view.pixelWidth/(float)Mathf.Max(1,view.pixelHeight));
        float room=game!=null?game.Scale:1;
        float size=Mathf.Max(10.35f,15.5f/aspect)*room;
        view.orthographicSize=size;
        view.fieldOfView=Mathf.Atan(size/(49.5f-10*room*Mathf.Cos(a*Mathf.Deg2Rad)))*2*Mathf.Rad2Deg;
    }
    Point ViewTarget(){
        return game.pos+Forward(yaw)*5000;
    }
    void SetMode(Mode m){
        ResetSheet();
        mode=m;clock=accumulator=0;loadKey=tap=cleanse=jump=quick=armed=false;help=paused=video=false;
        if(!InCombat)Capture(false);
        if(m==Mode.Title){ShowLake();Score(0);}
        else if(lakeMat)view.cullingMask=m==Mode.Report||m==Mode.Result?0:worldLayers;
        if(m==Mode.Play&&game!=null)Score(1,true);
    }
    void StartGame(bool demo){
        history.Clear();seenCuts=0;
        freshRun=!demo&&training==Art.None;
        mobileRun=true;
        if(!demo&&mode==Mode.Title&&training==Art.None){BeginStory(false);return;}
        if(demo)history.AddRange(Battle.Samples(rules.loopDuration,mobileRun));
        Next();
    }
    void Next(){
        BeginEncounter();
        game=new Battle(rules,history,mobileRun);game.sound=Sound;game.Practice(training);
        game.aim=(game.core-game.pos).Angle;
        game.formation=0;reticleAge=1;
        yaw=0;lastArmSpeed=0;lastChime=0;lastBell=lastStrike=-10;
        SetMode(Mode.Intro);slow=hitStop=0;Sound("restore");
    }
    void End(string reason,bool skip){
        if(game.record.frames.Count==0)game.record.frames.Add(new Frame(game.pos,game.aim,false,false));
        game.record.reason=reason;
        Debug.Log("Loop "+game.Loop+" · "+game.total+" damage · "+reason);
        if(reason=="win"||game.Loop==7){
            replay=new List<Record>(history);replay.Add(game.record);
            longest=0;foreach(Record r in replay)longest=Math.Max(longest,r.frames.Count);
            if(reason=="win"){hiddenWin=SoloClear;BeginStory(true);Sound("bell");}
            else{SetMode(Mode.Finale);Sound("phase");}
        }else if(skip){history.Add(game.record);Next();}
        else{rewind.Clear();rewind.Add(game.record);SetMode(Mode.Rewind);Sound("dash");}
    }
    void Choose(int i){game.record.effect=choices[i];history.Add(game.record);Next();}
    void Notify(string text){status=text;statusTime=Time.unscaledTime+3;}
    void Save(){
        var records=new List<Record>(history);
        if(game!=null&&game.record.reason!="")records.Add(game.record);
        if(records.Count==0){Notify("완료한 루프가 없습니다.");return;}
        try{
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(FilePath,JsonUtility.ToJson(new Archive{roaming=mobileRun,records=records,duration=rules.loopDuration}));
            Notify("기록 저장 완료  ·  echoes.json");
        }catch(Exception ex){Notify(ex.Message);}
    }
    void Load(){
        try{
            Archive a=JsonUtility.FromJson<Archive>(File.ReadAllText(FilePath));
            if(a==null||a.version!=1||a.duration<30||a.duration>120||a.records==null||a.records.Count<1||a.records.Count>7)throw new InvalidDataException();
            foreach(Record r in a.records){
                if(r==null||r.effect< -1||r.effect>=Battle.ImprintCount||r.frames==null||r.frames.Count<1||r.frames.Count>a.duration*60)throw new InvalidDataException();
                foreach(Frame f in r.frames)if(!((a.roaming?f.x>=-182&&f.x<=1142&&f.y>=-102&&f.y<=742&&Math.Abs(f.bossAt.x-480)<=600&&Math.Abs(f.bossAt.y-320)<=360:f.x>=42&&f.x<=918&&f.y>=42&&f.y<=598)&&f.targetKey>=-1&&f.targetKey<=Battle.Waves.Length+1&&Math.Abs(f.aimError)<=3.142f&&Math.Abs(f.aim)<100&&f.lift>=0&&f.lift<=Battle.JumpPeak&&f.rollFrame>=0&&f.rollFrame<=Battle.RollTime&&Math.Abs(f.rollAngle)<100&&f.chambers>=0&&f.chambers<=24&&f.spent>=0&&f.spent<=24&&f.reload>=0&&f.reload<=1&&f.impact.Valid&&f.bossPose.Valid))throw new InvalidDataException();
            }
            if(a.records.Count==7||a.records[a.records.Count-1].reason=="win")a.records.RemoveAt(a.records.Count-1);
            seenCuts=0;freshRun=false;mobileRun=a.roaming;rules.loopDuration=a.duration;history.Clear();history.AddRange(a.records);Next();
        }catch(Exception){Notify("저장된 기록이 없거나 형식이 올바르지 않습니다.");}
    }
    void OnApplicationFocus(bool focus){
        if(!focus&&Application.isPlaying){Capture(false);cleanse=armed=quick=jump=false;if(InCombat){paused=true;ResetSheet();}}
    }
    void Update(){
        if(!view||arena==null)return;
        if(!Application.isPlaying){PositionCamera();arena.Build(null,true,0,null);return;}
        MixScore();
        if(mode==Mode.Title){LakeInput();return;}
        if(mode==Mode.Story){
            if(Application.isFocused)StoryTick(Time.unscaledDeltaTime,Input.GetKeyDown(KeyCode.Escape),
                Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space));
            return;
        }
        if(Cutting){
            if(Application.isFocused){
                paused=false;
                CutTick(Mathf.Min(.1f,Time.unscaledDeltaTime),Input.GetKeyDown(KeyCode.Escape));
            }
            if(Cutting)FrameCut();
            return;
        }
        if(Dying){
            reticleAge=1;
            Capture(false);
            if(Application.isFocused){
                paused=false;
                if(Input.GetKeyDown(KeyCode.Escape))game.finishProgress=1;
                Advance(Mathf.Min(.1f,Time.unscaledDeltaTime));
            }
            if(Dying){PositionCamera();arena.Build(game,true,game.frame,null,true,1);}
            return;
        }
        PositionCamera();
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(video)video=false;else if(help)help=false;
            else if(InCombat){paused=!paused;ResetSheet();}
            else if(mode==Mode.Replay)SetMode(Mode.Result);
        }
        if(!Frozen){
            if(Input.GetKeyDown(KeyCode.F2))Save();
            if(Input.GetKeyDown(KeyCode.F3))Load();
            if(Input.GetKeyDown(KeyCode.V)||(InCombat&&Input.GetKeyDown(KeyCode.P)))video=true;
        }
        Look();
        if(Frozen)loadKey=tap=cleanse=jump=quick=armed=false;
        if(ShowingSheet){
            if(!Input.GetKeyDown(KeyCode.Escape))SheetInput();
            if(mode==Mode.Title||ShowingSheet)return;
        }
        else if(!Frozen)Advance(Mathf.Min(.1f,Time.unscaledDeltaTime));
        if(mode==Mode.Story||ShowingSheet)return;
        if(Cutting){FrameCut();return;}
        PositionCamera();
        int f=game.frame;
        List<Record> paths=null;
        if(mode==Mode.Replay){paths=replay;f=(int)(clock*240);}
        if(mode==Mode.Rewind){paths=rewind;f=Mathf.Max(0,(int)((1-clock*.5f)*(game.record.frames.Count-1)));}
        arena.Build(game,true,f,paths,ThirdPerson,RenderBlend);
    }
    readonly List<Record> rewind=new List<Record>();
    float reticleAge=1;
    bool mintKick;
    public static float KickCurve(float seconds){
        if(seconds<0||seconds>=.24f)return 0;
        return seconds<.048f?Mathf.Sin(seconds*(Mathf.PI*.5f/.048f)):
            1-Mathf.SmoothStep(0,1,(seconds-.048f)/.192f);
    }
    float lastArmSpeed;
    int lastChime;
    void Advance(float dt){
        if(mode==Mode.Play&&game.finishProgress>0){
            float prev=game.finishProgress;
            game.finishProgress=Mathf.Min(1,prev+dt/LastChime);
            if(prev<.24f&&game.finishProgress>=.24f)Sound("bell");
            if(prev<.5f&&game.finishProgress>=.5f){Sound("land");Sound("crit");}
            if(prev<.75f&&game.finishProgress>=.75f)Sound("chime");
            if(game.finishProgress>=1)End("win",false);
            return;
        }
        if(InCombat){
            if(mode==Mode.Play&&game.Stage>musicStage){BeginCut(game.Stage);return;}
            AdvanceDialogue(dt);
        }
        reticleAge+=dt;
        clock+=dt;bool enter=Input.GetKeyDown(KeyCode.Return);
        if(mode==Mode.Play||mode==Mode.Intro){
            if(Input.GetKeyDown(KeyCode.F4))rules.invincible=!rules.invincible;
            bool skip=Input.GetKeyDown(KeyCode.F1);
            if(skip||Input.GetKeyDown(KeyCode.Backspace)){End("quit",skip);return;}
            if(!captured)tap=armed=false;
            if(Input.GetMouseButtonDown(0)&&captured)tap=armed=true;
            if(Input.GetMouseButtonUp(0))armed=false;
            if(mode==Mode.Intro){game.formation=Mathf.Clamp01(clock/1.5f);game.aim=((autoAim?game.core:ViewTarget())-game.pos).Angle;if(clock>=1.5f){game.formationHeading=game.aim;bool held=armed;SetMode(Mode.Play);armed=held;}return;}
            if(captured&&Input.GetKeyDown(KeyCode.E))cleanse=true;
            if(Input.GetKeyDown(KeyCode.R))loadKey=true;
            if(Input.GetKeyDown(KeyCode.Space))jump=true;
            if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))quick=true;
            if(hitStop>0){hitStop-=dt;return;}
            var move=new Point((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.S)?1:0)-(Input.GetKey(KeyCode.W)?1:0));
            accumulator+=dt*60*(slow>0?.25f:1);slow-=dt;
            while(accumulator>=1&&mode==Mode.Play){
                accumulator--;
                float before=game.pose.arms;int lastTick=game.frame;
                string result=game.Tick(Relative(move),ViewTarget(),tap||armed&&Input.GetMouseButton(0),quick,true,jump,autoAim,cleanse,loadKey);tap=loadKey=cleanse=quick=jump=false;

                if(game.pattern==Art.HealthRewind)slow=0;
                else if(game.phaseAt==game.frame-1)slow=.5f;
                if(game.frame>lastTick){
                    game.formation=game.frame<25?1+game.frame/25f:-1;
                    bool bullet=game.record.frames[lastTick].fire;
                    if(bullet||game.greenWait==Battle.GreenDelay){reticleAge=0;mintKick=!bullet;}
                }
                float speed=Mathf.Abs(game.pose.arms-before);
                if(lastArmSpeed>.012f&&speed<lastArmSpeed*.7f&&game.frame-lastChime>=120&&!game.Stasis){
                    Sound("pendulum");lastChime=game.frame;
                }
                lastArmSpeed=speed;
                if(result=="win"&&game.roaming){hiddenWin=SoloClear;game.finishProgress=.001f;Sound("crit");break;}
                if(result!="")End(result,false);
                else if(game.Stage>musicStage){BeginCut(game.Stage);break;}
                if(hitStop>0){accumulator=0;break;}
            }
        }else if(mode==Mode.Rewind&&(enter||clock>=2)){
            if(game.record.reason=="quit"){history.Add(game.record);Next();}
            else{choices=Battle.Choices(game.Loop);SetMode(Mode.Report);}
        }else if(mode==Mode.Finale&&clock>=1.5f)SetMode(Mode.Replay);
        else if(mode==Mode.Replay&&(enter||clock*240>=longest))SetMode(Mode.Result);
    }
}
}
