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
    Rules draft;
    int playerNow,bossNow;
    string status="";
    float statusTime;
    AudioSource speaker;
    Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    Font typeface;
    const string Key="EchoRoom.v1.";
    const string CombatKey="EchoRoom.v3.rules",PreviousKey="EchoRoom.v2.rules";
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
    bool Frozen {get{return paused||help||video||draft!=null;}}
    string FilePath {get{return Path.Combine(Application.persistentDataPath,"EchoRoom.json");}}
    void OnEnable(){
        if(!view)return;
        arena=new ArenaMesh();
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
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
        }
        PositionCamera();arena.Build(null,true,0,null);
    }
    void Release(UnityEngine.Object obj){
        if(obj==null)return;
        if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
    }
    void OnDisable(){
        Capture(false);
        if(arena!=null)Release(arena.mesh);
        foreach(var src in score)if(src)Release(src);
        activeTrack=-1;
        Release(surface);Release(speaker);Release(typeface);ReleaseFaces();
        foreach(var clip in clips.Values)Release(clip);
        clips.Clear();
    }
    void PositionCamera(){
        bool title=Application.isPlaying&&mode==Mode.Title;
        view.rect=Dying?new Rect(0,0,1,1):!Application.isPlaying?new Rect(0,0,1,1):title?new Rect(.345f,.02f,.655f,.89f):new Rect(0,.015f,.766f,.885f);
        const float a=60;
        view.orthographic=false;
        if(ThirdPerson&&game!=null){FollowCamera();return;}
        Sunset(game==null?new Frame(new Point(490,514),0,false,false):ArenaMesh.Latest(game,1));
        if(title){
            view.fieldOfView=40;
            view.transform.position=new Vector3(3.8f,2.25f,-10.7f);
            view.transform.LookAt(new Vector3(0,1.75f,0));
            return;
        }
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
    void Sound(string cue){
        if(cue=="hurt")hitStop=game.impact.grade==1?.028f:game.impact.grade==3?.07f:.05f;
        if(muted||!speaker)return;
        AudioClip clip;
        if(!clips.TryGetValue(cue,out clip)){
            float hz=cue=="green"?990:cue=="enemyShot"?136:cue=="chime"?784:cue=="skip"?290:cue=="roll"?184:cue=="jump"?330:cue=="land"?96:cue=="empty"?120:cue=="shot"?460:cue=="bell"?1046:cue=="hurt"?145:cue=="phase"?110:cue=="tick"?1500:cue=="crit"?880:cue=="jam"?230:640;
            float length=cue=="pendulum"?.93f:cue=="shot"?.24f:cue=="extract"?.27f:cue=="green"?.27f:cue=="chime"?.62f:cue=="bell"?.8f:cue=="phase"?.42f:cue=="tick"?.045f:.17f;
            int count=(int)(22050*length);float[] samples=new float[count];
            for(int i=0;i<count;i++){
                float u=i/(float)count,t=i/22050f;
                samples[i]=Mathf.Sin(2*Mathf.PI*hz*t*(cue=="bell"?1:cue=="dash"||cue=="restore"||cue=="jump"?1+u:1-.42f*u))*(1-u)*(1-u)*.18f;
            }
            if(cue=="shot"||cue=="pendulum"){
                for(int i=0;i<count;i++){
                    float t=i/22050f;
                    if(cue=="pendulum"){
                        float a=2*Mathf.PI*415*t;
                        samples[i]=.075f*Mathf.Exp(-4.7f*t)*(Mathf.Sin(a)+.62f*Mathf.Sin(2.67f*a)+.37f*Mathf.Sin(4.22f*a));
                    }else{
                        float a=2*Mathf.PI*t;
                        float click=Mathf.Max(0,t-.068f);
                        samples[i]=.47f*Mathf.Sin(a*(96+260*Mathf.Exp(-62*t)))*Mathf.Exp(-22*t)
                            +.22f*Mathf.Sin(a*(301+188*Mathf.Sin(a*440)))*Mathf.Exp(-62*t)
                            +.2f*Mathf.Sin(2180*a)*Mathf.Exp(-114*t)
                            +.14f*Mathf.Sin(12970*click)*Mathf.Exp(-72*click);
                    }
                }
            }
            if(cue=="swing"||cue=="insert"||cue=="lock"||cue=="extract"){
                int strikes=cue=="extract"?6:2;
                float baseHz=cue=="lock"?405:cue=="insert"?866:cue=="swing"?628:1877;
                for(int i=0;i<count;i++){
                    float total=0;
                    for(int j=0;j<strikes;j++){
                        float t=i/22050f-j*(cue=="extract"?.026f:.039f);
                        if(t<0)continue;
                        float a=2*Mathf.PI*t*baseHz*(1+.105f*j);
                        total+=Mathf.Exp(-t*47)*(Mathf.Sin(a)+.4f*Mathf.Sin(2.69f*a)+.3f*Mathf.Sin(4.43f*a));
                    }
                    samples[i]=total*(strikes==6?.073f:.14f);
                }
            }
            if(cue=="armor"||cue=="resonate"||cue=="crit"){
                float tone=cue=="resonate"?698f:cue=="crit"?523f:217f;
                for(int i=0;i<count;i++){
                    float t=i/22050f,a=2*Mathf.PI*t*tone;
                    float body=Mathf.Sin(a*(1+.38f*Mathf.Exp(-t*70)))*Mathf.Exp(-36*t);
                    float ring=(Mathf.Sin(2.71f*a)+.45f*Mathf.Sin(4.34f*a))*Mathf.Exp(-48*t);
                    samples[i]=.13f*body+.055f*ring;
                }
            }
            if(cue=="chime"){
                for(int i=0;i<count;i++){
                    float t=i/22050f;
                    float a=2*Mathf.PI*hz*t;
                    samples[i]=.16f*Mathf.Exp(-6*t)*(Mathf.Sin(a)+.48f*Mathf.Sin(a*2.73f)+.2f*Mathf.Sin(a*4.12f));
                }
            }
            clip=AudioClip.Create(cue,count,1,22050,false);clip.SetData(samples,0);clips.Add(cue,clip);
        }
        speaker.PlayOneShot(clip,cue=="shot"?.48f:cue=="tick"?.28f:.72f);
    }
    void SetMode(Mode m){
        mode=m;clock=accumulator=0;loadKey=tap=cleanse=jump=quick=armed=false;help=paused=video=false;draft=null;
        if(!InCombat)Capture(false);
        if(m==Mode.Title)Score(0);
        if(m==Mode.Play&&game!=null)Score(Mathf.Clamp(game.Loop,1,7),true);
    }
    void StartGame(bool demo){
        history.Clear();
        mobileRun=true;
        if(!demo&&mode==Mode.Title&&training==Art.None){BeginStory(false);return;}
        if(demo)history.AddRange(Battle.Samples(rules.loopDuration,mobileRun));
        Next();
    }
    void Next(){
        game=new Battle(rules,history,mobileRun);game.sound=Sound;game.Practice(training);
        game.aim=(game.core-game.pos).Angle;
        game.formation=0;reticleAge=1;
        yaw=0;lastArmSpeed=0;lastChime=-60;
        SetMode(Mode.Intro);slow=hitStop=0;Sound("restore");
    }
    void End(string reason,bool skip){
        if(game.record.frames.Count==0)game.record.frames.Add(new Frame(game.pos,game.aim,false,false));
        game.record.reason=reason;
        Debug.Log("Loop "+game.Loop+" · "+game.total+" damage · "+reason);
        if(reason=="win"||game.Loop==7){
            replay=new List<Record>(history);replay.Add(game.record);
            longest=0;foreach(Record r in replay)longest=Math.Max(longest,r.frames.Count);
            if(reason=="win"){BeginStory(true);Sound("bell");}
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
            Notify("기록 저장 완료  ·  EchoRoom.json");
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
            mobileRun=a.roaming;rules.loopDuration=a.duration;history.Clear();history.AddRange(a.records);Next();
        }catch(Exception){Notify("저장된 기록이 없거나 형식이 올바르지 않습니다.");}
    }
    void OnApplicationFocus(bool focus){
        if(!focus&&Application.isPlaying){Capture(false);cleanse=armed=quick=jump=false;if(InCombat)paused=true;}
    }
    void Update(){
        if(!view||arena==null)return;
        if(!Application.isPlaying){PositionCamera();arena.Build(null,true,0,null);return;}
        MixScore();
        if(mode==Mode.Story){
            if(Application.isFocused)StoryTick(Time.unscaledDeltaTime,Input.GetKeyDown(KeyCode.Escape),
                Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space));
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
            if(video)video=false;else if(draft!=null)draft=null;else if(help)help=false;
            else if(mode==Mode.Play||mode==Mode.Intro)paused=!paused;
            else if(mode==Mode.Replay)SetMode(Mode.Result);
        }
        if(!Frozen){
            if(Input.GetKeyDown(KeyCode.F2))Save();
            if(Input.GetKeyDown(KeyCode.F3))Load();
            if(Input.GetKeyDown(KeyCode.V))video=true;
            if((mode==Mode.Play||mode==Mode.Intro||mode==Mode.Title)&&Input.GetKeyDown(KeyCode.P))OpenSettings();
        }
        Look();
        if(Frozen){loadKey=tap=cleanse=jump=quick=armed=false;}
        else Advance(Mathf.Min(.1f,Time.unscaledDeltaTime));
        if(mode==Mode.Story)return;
        PositionCamera();
        int f=mode==Mode.Title?(int)(clock*60):game.frame;
        List<Record> paths=null;
        if(mode==Mode.Replay){paths=replay;f=(int)(clock*240);}
        if(mode==Mode.Rewind){paths=rewind;f=Mathf.Max(0,(int)((1-clock*.5f)*(game.record.frames.Count-1)));}
        arena.Build(mode==Mode.Title?null:game,true,f,paths,ThirdPerson,RenderBlend);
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
    int lastChime=-60;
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
        reticleAge+=dt;
        clock+=dt;bool enter=Input.GetKeyDown(KeyCode.Return);
        if(mode==Mode.Title){if(enter)StartGame(false);return;}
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
                if(lastArmSpeed>.012f&&speed<lastArmSpeed*.7f&&game.frame-lastChime>36&&!game.Stasis){
                    Sound("pendulum");lastChime=game.frame;
                }
                lastArmSpeed=speed;
                if(result=="win"&&game.roaming){game.finishProgress=.001f;Sound("crit");break;}
                if(result!="")End(result,false);
                if(hitStop>0){accumulator=0;break;}
            }
        }else if(mode==Mode.Rewind&&(enter||clock>=2)){
            if(game.record.reason=="quit"){history.Add(game.record);Next();}
            else{choices=Battle.Choices(game.Loop);SetMode(Mode.Report);}
        }else if(mode==Mode.Report){
            for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))){Choose(i);break;}
        }else if(mode==Mode.Finale&&clock>=1.5f)SetMode(Mode.Replay);
        else if(mode==Mode.Replay&&(enter||clock*240>=longest))SetMode(Mode.Result);
        else if(mode==Mode.Result&&enter)StartGame(false);
    }
}
}
