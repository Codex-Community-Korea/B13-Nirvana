using UnityEngine;
namespace EchoRoom {
public partial class EchoGame {
    // Four etched faces share the same transparent 60-notch rim. Bake these
    // once so ticking the dial does not rebuild textures during play.
    Texture2D[] faces;
    static float Stroke(Vector2 q,float x,float y,float u,float v){
        Vector2 p=new Vector2(x,y),d=new Vector2(u-x,v-y);
        return (q-p-d*Mathf.Clamp01(Vector2.Dot(q-p,d)/d.sqrMagnitude)).magnitude;
    }
    static bool Etching(int id,Vector2 q){
        float x=Mathf.Abs(q.x),y=q.y;
        Vector2 half=new Vector2(x,y);
        if(id==0)return Stroke(half,0,25,9,10)<2||Stroke(half,9,10,9,-13)<2||
            Stroke(half,0,-18,10,-18)<2||Stroke(half,0,-4,16,1)<1.6f||
            Stroke(q,0,4,0,-11)<1.6f;
        if(id==1)return Stroke(half,0,22,16,5)<2.6f||Stroke(half,0,6,13,-7)<2.2f||
            Stroke(half,0,-6,0,-20)<1.6f||Stroke(half,9,-14,17,-19)<1.3f;
        if(id==2)return Mathf.Abs(q.magnitude-16)<2.2f&&(y<0||q.x<0||q.x>14)||
            Stroke(q,0,8,11,16)<2.4f||Stroke(q,11,16,0,24)<2.4f||
            Stroke(q,-6,-6,6,6)<2||Stroke(q,-8,-23,8,-23)<1.4f;
        return Mathf.Abs(q.magnitude-20)<1.4f||Stroke(q,0,-5,0,24)<2||
            Stroke(q,-5,-3,14,8)<2||q.magnitude<4||Stroke(half,12,-18,17,-24)<1.6f;
    }
    void MakeFaces(){
        faces=new Texture2D[4];
        for(int i=0;i<4;i++){
            Texture2D tex=faces[i]=new Texture2D(128,128,TextureFormat.RGBA32,true);
            tex.hideFlags=HideFlags.HideAndDontSave;
            Color32[] colors=new Color32[128*128];
            for(int j=0;j<colors.Length;j++){
                Vector2 q=new Vector2(j%128-63.5f,j/128-63.5f);
                float r=q.magnitude,angle=Mathf.Atan2(q.x,q.y);
                float arc=Mathf.Abs(Mathf.Repeat(angle*6/Mathf.PI+.5f,1)-.5f);
                bool crown=Mathf.Abs(q.x)+Mathf.Abs(q.y)<63&&Mathf.Max(Mathf.Abs(q.x),Mathf.Abs(q.y))>52;
                if(r>54&&!crown)continue;
                float value=.10f+Mathf.Clamp01((q.y+44)/88)*.085f;
                if(r>36)value=.24f;
                if(crown||r>51||Mathf.Abs(r-34)<1.1f)value=.74f;
                if(r>38&&r<50&&arc<.054f)value=.95f;
                if(r<31&&Etching(i,q))value=1;
                colors[j]=new Color(value,value,value,1);
            }
            tex.SetPixels32(colors);tex.Apply(true,true);
        }
    }
    void ReleaseFaces(){
        if(faces==null)return;
        foreach(var tex in faces)Release(tex);
        faces=null;
    }
}
}
