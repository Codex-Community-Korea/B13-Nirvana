using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EchoRoom {
[ExecuteAlways, RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public partial class EchoGame : MonoBehaviour {
    public Camera view;
    public Rules rules=new Rules();
    enum Mode { Title, Intro, Play, Rewind, Report, Finale, Replay, Result }
    Mode mode;
    ArenaMesh arena;
    Material surface;
    Battle game;
    readonly List<Record> history=new List<Record>();
    List<Record> replay;
    int[] choices;
    int longest;
    float clock,accumulator,slow,hitStop;
    bool paused,help,video,muted,quick,armed,jump,locked,captured;
    bool mobileRun;
    float yaw,orbit,pitch=30,zoom=8,sensitivity=1;
    bool InCombat {get{return mode==Mode.Play||mode==Mode.Intro;}}
    bool ThirdPerson {get{return InCombat;}}
    bool PointerFree {get{return Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);}}
    float ToBoss {get{return (game.core-game.pos).Angle*Mathf.Rad2Deg+90;}}
    float FocusDirection {
        get{
            if(!game.PortalVisible)return ToBoss;
            float source=(game.origin-game.pos).Angle*Mathf.Rad2Deg;
            float exit=(game.portal-game.pos).Angle*Mathf.Rad2Deg;
            return Mathf.LerpAngle(source,exit,game.BlinkBlend)+90;
        }
    }
    float Heading {get{return locked?FocusDirection+orbit:yaw;}}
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
        if(!ThirdPerson){locked=false;return;}
        if(!captured)return;
        if(Input.GetKeyDown(KeyCode.Q)||Input.GetMouseButtonDown(2)){
            yaw=Heading;locked=!locked;orbit=0;
        }
        if(!was)return;
        float dx=Input.GetAxisRaw("Mouse X")*2.2f*sensitivity;
        if(locked)orbit=Mathf.Clamp(orbit+dx,-35,35);
        else yaw=Mathf.Repeat(yaw+dx,360);
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.65f*sensitivity,16,65);
        zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.7f,5.5f,13);
    }
    Point Relative(Point axes){
        if(!ThirdPerson)return axes;
        float direction=locked?FocusDirection:yaw;
        return Forward(direction)*(-axes.y)+Forward(direction+90)*axes.x;
    }
    void FollowCamera(){
        Vector3 player=ArenaMesh.World(game.pos,0);
        Vector3 boss=ArenaMesh.World(game.CameraTarget,0);
        Quaternion turn=Quaternion.Euler(0,Heading,0);
        Vector3 forward=turn*Vector3.forward;
        float range=(boss-player).magnitude;
        float distance=zoom+.8f;
        Vector3 focus;
        if(locked){
            focus=Vector3.Lerp(player,boss,.4f);
            // Reserve the lower edge for the player's feet at steep angles and close zoom.
            float radians=pitch*Mathf.Deg2Rad;
            distance=Mathf.Max(zoom+1,4+.4f*range*(Mathf.Cos(radians)+Mathf.Sin(radians)/.36f));
        }else{
            focus=player+forward*(zoom*Mathf.Lerp(.34f,.26f,Mathf.InverseLerp(30,60,pitch)));
        }
        // Raise the angle when the central clock stands between the player and camera.
        float behind=Vector3.Dot(player-boss,forward);
        float side=Mathf.Abs(Vector3.Dot(player-boss,turn*Vector3.right));
        float obstruction=Mathf.Clamp01(behind)*Mathf.Clamp01(2.9f-side)*Mathf.Clamp01(5-range);
        float angle=Mathf.Lerp(pitch,Mathf.Max(pitch,63),obstruction);
        focus.y=(locked?1.38f:1.08f)+game.lift*ArenaMesh.Unit*.23f;
        float rise=game.pose.height*ArenaMesh.Unit;
        if(locked){
            distance+=rise*.74f;
            focus.y+=rise*.28f;
        }
        view.fieldOfView=60;
        view.transform.rotation=Quaternion.Euler(angle,Heading,0);
        view.transform.position=focus-view.transform.forward*distance;
    }
    Rules draft;
    int playerNow,bossNow;
    string status="";
    float statusTime;
    AudioSource speaker;
    Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    Font typeface;
    const string Key="EchoRoom.v1.";
    bool Frozen {get{return paused||help||video||draft!=null;}}
    string FilePath {get{return Path.Combine(Application.persistentDataPath,"EchoRoom.json");}}
    void OnEnable(){
        if(!view)return;
        arena=new ArenaMesh();
        surface=new Material(Resources.Load<Shader>("EchoSurface")){hideFlags=HideFlags.DontSave};
        surface.SetTexture("_Player",Resources.Load<Texture2D>("player"));
        surface.SetTexture("_PlayerBack",Resources.Load<Texture2D>("player-back"));
        surface.SetTexture("_Warden",Resources.Load<Texture2D>("boss"));
        surface.SetTexture("_Forest",Resources.Load<Texture2D>("background"));
        GetComponent<MeshFilter>().sharedMesh=arena.mesh;
        GetComponent<MeshRenderer>().sharedMaterial=surface;
        if(Application.isPlaying){
            Application.targetFrameRate=120;
            if(PlayerPrefs.HasKey(Key+"rules"))JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key+"rules"),rules);
            sensitivity=PlayerPrefs.GetFloat(Key+"sensitivity",1);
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
        Release(surface);Release(speaker);Release(typeface);
        foreach(var clip in clips.Values)Release(clip);
        clips.Clear();
    }
    void PositionCamera(){
        bool title=Application.isPlaying&&mode==Mode.Title;
        view.rect=!Application.isPlaying?new Rect(0,0,1,1):title?new Rect(.345f,.02f,.655f,.89f):new Rect(0,.015f,.766f,.885f);
        const float a=60;
        view.orthographic=false;
        if(ThirdPerson&&game!=null){FollowCamera();return;}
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
    Point Aim(){
        return locked?game.core:game.pos+Forward(yaw)*5000;
    }
    void Sound(string cue){
        if(cue=="hurt")hitStop=.056f;
        if(muted||!speaker)return;
        AudioClip clip;
        if(!clips.TryGetValue(cue,out clip)){
            float hz=cue=="chime"?784:cue=="skip"?290:cue=="roll"?184:cue=="jump"?330:cue=="land"?96:cue=="empty"?120:cue=="shot"?460:cue=="bell"?1046:cue=="hurt"?145:cue=="phase"?110:cue=="tick"?1500:cue=="crit"?880:cue=="jam"?230:640;
            float length=cue=="chime"?.62f:cue=="bell"?.8f:cue=="phase"?.42f:cue=="shot"||cue=="tick"?.045f:.17f;
            int count=(int)(22050*length);float[] samples=new float[count];
            for(int i=0;i<count;i++){
                float u=i/(float)count,t=i/22050f;
                samples[i]=Mathf.Sin(2*Mathf.PI*hz*t*(cue=="bell"?1:cue=="dash"||cue=="restore"||cue=="jump"?1+u:1-.42f*u))*(1-u)*(1-u)*.18f;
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
        speaker.PlayOneShot(clip,cue=="shot"||cue=="tick"?.28f:.72f);
    }
    void SetMode(Mode m){
        mode=m;clock=accumulator=0;jump=quick=armed=false;help=paused=video=false;draft=null;
        if(!InCombat)Capture(false);
    }
    void StartGame(bool demo){
        history.Clear();
        mobileRun=true;
        if(demo)history.AddRange(Battle.Samples(rules.loopDuration,mobileRun));
        Next();
    }
    void Next(){
        game=new Battle(rules,history,mobileRun);game.sound=Sound;game.Practice(training);
        game.aim=(game.core-game.pos).Angle;
        yaw=orbit=0;locked=false;
        SetMode(Mode.Intro);slow=hitStop=0;Sound("restore");
    }
    void End(string reason,bool skip){
        if(game.record.frames.Count==0)game.record.frames.Add(new Frame(game.pos,game.aim,false,false));
        game.record.reason=reason;
        Debug.Log("Loop "+game.Loop+" · "+game.total+" damage · "+reason);
        if(reason=="win"||game.Loop==7){
            replay=new List<Record>(history);replay.Add(game.record);
            longest=0;foreach(Record r in replay)longest=Math.Max(longest,r.frames.Count);
            SetMode(Mode.Finale);Sound(reason=="win"?"bell":"phase");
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
                if(r==null||r.effect< -1||r.effect>9||r.frames==null||r.frames.Count<1||r.frames.Count>a.duration*60)throw new InvalidDataException();
                foreach(Frame f in r.frames)if(!((a.roaming?f.x>=-182&&f.x<=1142&&f.y>=-102&&f.y<=742&&Math.Abs(f.bossAt.x-480)<=600&&Math.Abs(f.bossAt.y-320)<=360:f.x>=42&&f.x<=918&&f.y>=42&&f.y<=598)&&Math.Abs(f.aim)<100&&f.lift>=0&&f.lift<=Battle.JumpPeak&&f.rollFrame>=0&&f.rollFrame<=Battle.RollTime&&Math.Abs(f.rollAngle)<100&&f.bossPose.Valid))throw new InvalidDataException();
            }
            if(a.records.Count==7||a.records[a.records.Count-1].reason=="win")a.records.RemoveAt(a.records.Count-1);
            mobileRun=a.roaming;rules.loopDuration=a.duration;history.Clear();history.AddRange(a.records);Next();
        }catch(Exception){Notify("저장된 기록이 없거나 형식이 올바르지 않습니다.");}
    }
    void OnApplicationFocus(bool focus){
        if(!focus&&Application.isPlaying){Capture(false);armed=quick=jump=false;if(InCombat)paused=true;}
    }
    void Update(){
        if(!view||arena==null)return;
        if(!Application.isPlaying){PositionCamera();arena.Build(null,true,0,null);return;}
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
        if(Frozen){jump=quick=armed=false;}
        else Advance(Mathf.Min(.1f,Time.unscaledDeltaTime));
        PositionCamera();
        int f=mode==Mode.Title?(int)(clock*60):game.frame;
        List<Record> paths=null;
        if(mode==Mode.Replay){paths=replay;f=(int)(clock*240);}
        if(mode==Mode.Rewind){paths=rewind;f=Mathf.Max(0,(int)((1-clock*.5f)*(game.record.frames.Count-1)));}
        arena.Build(mode==Mode.Title?null:game,true,f,paths,ThirdPerson);
    }
    readonly List<Record> rewind=new List<Record>();
    void Advance(float dt){
        clock+=dt;bool enter=Input.GetKeyDown(KeyCode.Return);
        if(mode==Mode.Title){if(enter)StartGame(false);return;}
        if(mode==Mode.Play||mode==Mode.Intro){
            if(Input.GetKeyDown(KeyCode.F4))rules.invincible=!rules.invincible;
            bool skip=Input.GetKeyDown(KeyCode.F1);
            if(skip||Input.GetKeyDown(KeyCode.R)){End("quit",skip);return;}
            if(!captured)armed=false;
            if(Input.GetMouseButtonDown(0)&&captured)armed=true;
            if(Input.GetMouseButtonUp(0))armed=false;
            if(mode==Mode.Intro){game.aim=(Aim()-game.pos).Angle;if(clock>=1.5f){bool held=armed;SetMode(Mode.Play);armed=held;}return;}
            if(Input.GetKeyDown(KeyCode.Space))jump=true;
            if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))quick=true;
            if(hitStop>0){hitStop-=dt;return;}
            var move=new Point((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.S)?1:0)-(Input.GetKey(KeyCode.W)?1:0));
            accumulator+=dt*60*(slow>0?.25f:1);slow-=dt;
            while(accumulator>=1&&mode==Mode.Play){
                accumulator--;
                string result=game.Tick(Relative(move),Aim(),armed&&Input.GetMouseButton(0),quick,true,jump,locked);quick=jump=false;
                if(game.phaseAt==game.frame-1)slow=.5f;
                if(result!="")End(result,false);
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
