using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoRoom {
public static class EchoTools {
    const string Path="Assets/Scenes/EchoRoom.unity";

    [InitializeOnLoadMethod]
    static void Setup(){
        if(!Application.isBatchMode)EditorApplication.delayCall+=FirstOpen;
    }
    static void FirstOpen(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SessionState.GetBool("EchoRoom.FirstOpen",false))return;
        SessionState.SetBool("EchoRoom.FirstOpen",true);
        Scene scene=SceneManager.GetActiveScene();
        if(scene.isDirty||scene.path!=""||SceneManager.sceneCount!=1)return;
        EditorSceneManager.OpenScene(Path);
    }
    [MenuItem("Echo Room/Open Game Scene")]
    public static void Open(){
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Path);
    }
    [MenuItem("Echo Room/Validate Scene")]
    public static void Verify(){
        if(SceneManager.GetActiveScene().path!=Path)throw new InvalidOperationException("Open the Echo Room scene first.");
        EchoGame game=UnityEngine.Object.FindFirstObjectByType<EchoGame>();
        if(!game||!game.view)throw new InvalidOperationException("Missing EchoGame or camera");
        Shader shader=Resources.Load<Shader>("EchoSurface");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Shader import failed");
        var data=new ArenaMesh();
        try{
            var sim=new Battle(new Rules{invincible=true},Battle.Samples(60));
            for(int i=0;i<350;i++)sim.Tick(new Point(),Battle.Boss,true,false);
            data.Build(sim,true,sim.frame,null);
            if(data.mesh.vertexCount<1000)throw new InvalidOperationException("Empty 3D mesh");
            data.Build(sim,false,sim.frame,null);
            if(data.mesh.vertexCount<1000)throw new InvalidOperationException("Empty 2D mesh");
            var samples=Battle.Samples(60,true);
            foreach(Art art in Enum.GetValues(typeof(Art))){
                if(art==Art.None)continue;
                var boss=new Battle(new Rules{invincible=true},samples,true);
                int threshold=art==Art.HealthRewind?30:Battle.RequiredStage(art)==3?20:Battle.RequiredStage(art)==2?50:100;
                boss.Apply(boss.rules,boss.hp,boss.rules.bossHP*threshold/100);
                boss.Practice(art);
                if(Battle.IsRitual(art))boss.pos=new Point(770,620);
                bool shown=false;
                for(int i=0;i<420;i++){
                    boss.Tick(new Point(),boss.core,false,false,true,false,true);
                    if(boss.pattern!=art)continue;
                    if(boss.age==boss.beat-12)data.Build(boss,true,boss.frame,null,true);
                    if(boss.age!=boss.beat)continue;
                    data.Build(boss,true,boss.frame,null,true);
                    shown=data.mesh.vertexCount>1000&&(art==Art.HealthRewind?boss.rewindUsed:art==Art.Summon?boss.enemies.Count==1:(boss.core-Battle.Boss).Length>1);
                    break;
                }
                if(!shown)throw new InvalidOperationException("Missing boss action "+art);
            }
            VerifyEchoAim();
            VerifyImprints();
            Debug.Log("ECHO_ROOM_SCENE_OK");
        }finally{UnityEngine.Object.DestroyImmediate(data.mesh);}
    }
    static void VerifyImprints(){
        var tape=new Record{effect=7,reason="death"};
        for(int i=0;i<60;i++)tape.frames.Add(new Frame(new Point(610,468),0,false,false));
        var b=new Battle(new Rules{invincible=true,rescueMinTime=1,loopDuration=30},
            new System.Collections.Generic.List<Record>{tape},true);
        for(int i=0;i<60;i++)b.Tick(new Point(),Battle.Boss,false,false,true);
        if(b.Strength(7)!=1.5||b.echoes[0].saved!=60)throw new InvalidOperationException("Rescue bonus");
        var pairs=new HitPairs();
        if(pairs.Pair(0,true)||!pairs.Pair(30,false)||pairs.Pair(31,false)||pairs.Pair(62,true))
            throw new InvalidOperationException("Resonance window");
        while(b.frame<b.Limit-8*Battle.FPS)b.Tick(new Point(),Battle.Boss,false,false,true);
        if(b.midnight)throw new InvalidOperationException("Early midnight");
        b.Tick(new Point(),Battle.Boss,false,false,true);
        if(!b.midnight||b.BossMultiplier(false)!=2)throw new InvalidOperationException("Midnight bonus");
    }
    static void VerifyEchoAim(){
        // One manual shot with lead and one auto-aim shot after the boss moves.
        float offset=10*Mathf.Deg2Rad;
        var tape=new Record();
        for(int f=0;f<=Battle.ReactionTicks;f++){
            bool auto=f==Battle.ReactionTicks;
            tape.frames.Add(new Frame(Battle.Spawn,0,f==0||auto,false){
                targetKey=1,tracking=auto,aimError=auto?0:offset
            });
        }
        var battle=new Battle(new Rules(),new System.Collections.Generic.List<Record>{tape},true);
        for(int f=0;f<tape.frames.Count;f++){
            battle.core=new Point(390+7*f,340);
            battle.Tick(new Point(),Battle.Boss,false,false,true);
        }
        var echo=battle.echoes[0].playback;
        float start=(battle.record.frames[0].bossAt-Battle.Spawn).Angle;
        if(!echo[0].fire||!echo[Battle.ReactionTicks].fire||
           Mathf.Abs(echo[0].aim-start-offset)>.0001f||Mathf.Abs(echo[Battle.ReactionTicks].aim-start)>.0001f)
            throw new InvalidOperationException("Echo aim or reaction time mismatch");
    }
    [MenuItem("Echo Room/Build Windows x64")]
    public static void Windows(){
        System.IO.Directory.CreateDirectory("Build/Windows");
        var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/EchoRoom.unity"},"Build/Windows/EchoRoom.exe",BuildTarget.StandaloneWindows64,BuildOptions.CompressWithLz4HC);
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new InvalidOperationException("Windows build failed");
        Debug.Log("NIRVANA_WINDOWS_OK");
    }
    public static void BatchCheck(){
        EditorSceneManager.OpenScene(Path);
        Verify();
    }
}
}
