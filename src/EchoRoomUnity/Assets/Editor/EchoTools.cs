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
                boss.Practice(art);
                bool shown=false;
                for(int i=0;i<420;i++){
                    boss.Tick(new Point(),boss.core,false,false,true,false,true);
                    if(boss.pattern!=art)continue;
                    if(boss.age==boss.beat-12)data.Build(boss,true,boss.frame,null,true);
                    if(boss.age!=boss.beat)continue;
                    data.Build(boss,true,boss.frame,null,true);
                    shown=data.mesh.vertexCount>1000&&(boss.core-Battle.Boss).Length>1;
                    break;
                }
                if(!shown)throw new InvalidOperationException("Missing boss action "+art);
            }
            Debug.Log("ECHO_ROOM_SCENE_OK");
        }finally{UnityEngine.Object.DestroyImmediate(data.mesh);}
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
