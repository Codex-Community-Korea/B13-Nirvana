using UnityEngine;

namespace EchoRoom {
public partial class EchoGame {
    // A separate full-screen pass keeps the battlefield and its HUD out of the title.
    Material lakeMat;
    Font lakeSerif,lakeKorean;
    Texture2D moonlake;
    int worldLayers,selection,dragging=-1,pressed=-1;
    bool audioPage;
    Vector2 previousPointer;
    float lakeTime;
    const float TrackHalf=179;
    const int Pearl=0xfff4dc,Silver=0xcad5e7,Gold=0xf3cf93;

    void OpenLake(){
        worldLayers=view.cullingMask;
        lakeMat=new Material(Resources.Load<Shader>("MoonType")){hideFlags=HideFlags.HideAndDontSave};
        moonlake=Resources.Load<Texture2D>("Moonlake");
        lakeSerif=Font.CreateDynamicFontFromOSFont(new[]{"Times New Roman","Baskerville","Georgia","DejaVu Serif"},160);
        lakeKorean=Font.CreateDynamicFontFromOSFont(new[]{"Batang","NanumMyeongjo","AppleMyungjo","Malgun Gothic","Noto Serif CJK KR","Apple SD Gothic Neo","Arial"},32);
        Camera.onPostRender+=RenderLake;
        Camera.onPostRender+=RenderCombat;
        if(mode==Mode.Title)ShowLake();
    }
    void CloseLake(){
        Camera.onPostRender-=RenderLake;
        Camera.onPostRender-=RenderCombat;
        if(lakeMat&&view)view.cullingMask=worldLayers;
        Release(lakeMat);Release(lakeSerif);Release(lakeKorean);
    }
    void ShowLake(){
        view.rect=new Rect(0,0,1,1);view.cullingMask=0;
        audioPage=false;selection=0;dragging=pressed=-1;lakeTime=0;
        previousPointer=Input.mousePosition;
        if(preview)preview.Stop();
        Capture(false);
    }
    static float LakeWidth(float aspect){return Mathf.Max(1440,810*aspect);}
    static float LakeCenter(float width){return width*.239f;}
    static float MenuY(int i){return 478+72*i;}
    static float TrackY(int i){return 360+105*i;}
    int LakeHit(Vector2 p){
        if(!audioPage){
            for(int i=0;i<2;i++)if(Mathf.Abs(p.x)<133&&Mathf.Abs(p.y-MenuY(i))<33)return i;
        }else{
            for(int i=0;i<2;i++)if(Mathf.Abs(p.x)<=TrackHalf+14&&Mathf.Abs(p.y-TrackY(i))<=27)return i;
            if(Mathf.Abs(p.x)<116&&Mathf.Abs(p.y-563)<34)return 2;
        }
        return -1;
    }
    void LakeVolume(int channel,float value){
        float level=Mathf.Round(Mathf.Clamp01(value)*100)/100f;
        if(channel==0)musicGain=level;else fxGain=level;
        if(level>0)muted=false;
    }
    void TryEffect(){
        if(muted||fxGain<=0||!preview||!clips.ContainsKey("shot0"))return;
        preview.Stop();preview.mute=false;preview.volume=EffectsLevel;
        preview.PlayOneShot(clips["shot0"],.86f);
    }
    void SaveLakeAudio(){
        PlayerPrefs.SetFloat(Key+"musicGain",musicGain);
        PlayerPrefs.SetFloat(Key+"fxGain",fxGain);
        PlayerPrefs.Save();
    }
    void LakeChoose(int i){
        pressed=dragging=-1;
        if(audioPage){
            if(i==2){
                SaveLakeAudio();preview.Stop();audioPage=false;selection=1;
            }else if(i==1)TryEffect();
        }else if(i==1){
            audioPage=true;selection=0;
        }else if(i==0){
            training=Art.None;
            StartGame(false);
        }
    }
    void LakeInput(){
        if(!Application.isFocused||Screen.height<=0||Screen.width<=0){pressed=dragging=-1;return;}
        lakeTime+=Time.unscaledDeltaTime;
        float width=LakeWidth(Screen.width/(float)Screen.height),ratio=width/Screen.width;
        Vector2 pointer=Input.mousePosition;
        Vector2 p=new Vector2(pointer.x*ratio-LakeCenter(width),405+(Screen.height*.5f-pointer.y)*ratio);
        int hit=LakeHit(p),count=audioPage?3:2;
        if(pointer!=previousPointer&&hit>=0&&dragging<0)selection=hit;
        previousPointer=pointer;
        if(Input.GetKeyDown(KeyCode.Escape)&&audioPage){LakeChoose(2);return;}
        if(Input.GetMouseButtonDown(0)&&hit>=0){
            selection=pressed=hit;
            if(audioPage&&hit<2)dragging=hit;
        }
        if(dragging>=0){
            LakeVolume(dragging,(p.x+TrackHalf)/(2*TrackHalf));
            if(!Input.GetMouseButton(0)){
                if(dragging==1)TryEffect();
                SaveLakeAudio();pressed=dragging=-1;
            }
            return;
        }
        if(Input.GetMouseButtonUp(0)){
            if(pressed>=0&&hit==pressed)LakeChoose(hit);
            pressed=-1;return;
        }
        if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W))selection=(selection+count-1)%count;
        if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))selection=(selection+1)%count;
        if(audioPage&&selection<2){
            int step=(Input.GetKeyDown(KeyCode.RightArrow)?1:0)-(Input.GetKeyDown(KeyCode.LeftArrow)?1:0);
            if(step!=0){
                LakeVolume(selection,(selection==0?musicGain:fxGain)+step*.05f);
                if(selection==1)TryEffect();
                SaveLakeAudio();
            }
        }
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space))LakeChoose(selection);
    }

    // All coordinates below, including hit testing, share the same virtual canvas.
    void LakeBatch(Texture tex,bool glyph=false){
        lakeMat.mainTexture=tex;
        lakeMat.SetFloat("_Letter",glyph?1:0);
        lakeMat.SetPass(0);
        GL.Begin(GL.QUADS);
    }
    static void LakePoint(float x,float y,Vector2 uv){
        GL.TexCoord2(uv.x,uv.y);GL.Vertex3(x,y,0);
    }
    static void LakeBox(float x,float y,float w,float h,Color color){
        GL.Color(color);
        LakePoint(x,y,Vector2.up);LakePoint(x+w,y,Vector2.one);
        LakePoint(x+w,y+h,Vector2.right);LakePoint(x,y+h,Vector2.zero);
    }
    static void Jewel(float x,float y,float w,float h,Color color){
        GL.Color(color);
        GL.Vertex3(x,y-h,0);GL.Vertex3(x+w,y,0);GL.Vertex3(x,y+h,0);GL.Vertex3(x-w,y,0);
    }
    static void Filigree(float x,float y,float length,float gap,float alpha){
        for(int side=-1;side<=1;side+=2){
            float start=x+side*gap;
            GL.Color(Ink(Gold,alpha));
            GL.Vertex3(start,y,0);GL.Vertex3(start,y+1,0);
            GL.Color(Ink(Gold,0));
            GL.Vertex3(start+side*length,y+1,0);GL.Vertex3(start+side*length,y,0);
        }
    }
    static void Spark(float x,float y,float r,float a){
        Jewel(x,y,r*.28f,r,Ink(Pearl,a));
        Jewel(x,y,r*.84f,r*.17f,Ink(Gold,a));
    }
    // Request all glyphs before drawing so atlas repacks cannot invalidate a batch.
    void LakeLetters(Font font,string text,float x,float y,int size,float spacing,int tint,int align=0){
        int px=size*2;
        font.RequestCharactersInTexture(text,px,FontStyle.Normal);
        float width=-spacing,low=999,high=-999;
        CharacterInfo c;
        foreach(char ch in text){
            if(!font.GetCharacterInfo(ch,out c,px,FontStyle.Normal))continue;
            width+=c.advance*.5f+spacing;
            low=Mathf.Min(low,c.minY*.5f);high=Mathf.Max(high,c.maxY*.5f);
        }
        float cursor=x-(align==0?width*.5f:align>0?width:0);
        float baseline=y+.5f*(low+high);
        LakeBatch(font.material.mainTexture,true);
        GL.Color(Ink(tint));
        foreach(char ch in text){
            if(!font.GetCharacterInfo(ch,out c,px,FontStyle.Normal))continue;
            float l=cursor+c.minX*.5f,r=cursor+c.maxX*.5f,t=baseline-c.maxY*.5f,b=baseline-c.minY*.5f;
            LakePoint(l,t,c.uvTopLeft);LakePoint(r,t,c.uvTopRight);
            LakePoint(r,b,c.uvBottomRight);LakePoint(l,b,c.uvBottomLeft);
            cursor+=c.advance*.5f+spacing;
        }
        GL.End();
    }
    void RenderLake(Camera cam){
        if(cam!=view||mode!=Mode.Title||!lakeMat||!moonlake||cam.pixelHeight<1||cam.pixelWidth<1)return;
        float aspect=cam.pixelWidth/(float)cam.pixelHeight;
        float w=LakeWidth(aspect),h=w/aspect,cx=LakeCenter(w);
        float top=405-h*.5f;
        float fit=Mathf.Max(w/moonlake.width,h/moonlake.height);
        float bw=moonlake.width*fit,bh=moonlake.height*fit;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,w,top+h,top);
        LakeBatch(moonlake);
        LakeBox((w-bw)*.46f,top+(h-bh)*.29f,bw,bh,Color.white);
        GL.End();
        LakeBatch(Texture2D.whiteTexture);
        // Isolated drifting specks leave the painted sky and clock completely still.
        for(int i=0;i<76;i++){
            float phase=i*2.39996f+lakeTime*(.28f+i%5*.06f);
            float dx=Mathf.Repeat(i*.618034f,1)*w+6*Mathf.Sin(phase);
            float dy=top+h*(1-Mathf.Repeat(i*.379f+lakeTime*(.006f+i%3*.001f),1));
            float light=(.18f+.16f*Mathf.Sin(phase*2))*Mathf.Clamp01((Mathf.Abs(dx-cx)-160)/125);
            Spark(dx,dy,1.4f+i%4,light);
        }
        if(audioPage){
            LakeBox(0,top,w,h,Ink(0x060f1c,.24f));
        }
        float rail=audioPage?256:382;
        Filigree(cx,rail,169,21,.88f);
        Spark(cx,rail,10,.86f+.14f*Mathf.Sin(lakeTime*1.4f));
        for(int side=-1;side<=1;side+=2)Jewel(cx+side*16,rail,2,2,Ink(Gold));
        for(int i=0;i<2;i++){
            if(audioPage){
                float y=TrackY(i),x=cx-TrackHalf,amount=i==0?musicGain:fxGain;
                LakeBox(x,y-1,TrackHalf*2,2,Ink(Silver,.34f));
                LakeBox(x,y-1,TrackHalf*2*amount,2,Ink(Gold,.93f));
                float tip=x+TrackHalf*2*amount;
                Jewel(tip,y,9,9,Ink(selection==i?Pearl:Gold));
                Jewel(tip,y,5.8f,5.8f,Ink(0x101d30));
                Jewel(tip,y,3,3,Ink(Gold));
            }
        }
        if(!audioPage||selection==2){
            float y=audioPage?563:MenuY(selection);
            float gap=audioPage?55:selection==0?72:53;
            Filigree(cx,y,75,gap+7,.68f);
            for(int side=-1;side<=1;side+=2)Jewel(cx+side*gap,y,3.6f,4.8f,Ink(Gold));
        }
        GL.End();
        if(!audioPage){
            LakeLetters(lakeSerif,"echoes",cx,286,157,11,Pearl);
            for(int i=0;i<2;i++)
                LakeLetters(lakeKorean,i==0?"플레이":"설정",cx,MenuY(i),28,5,selection==i?Gold:Silver);
        }else{
            LakeLetters(lakeKorean,"설정",cx,194,42,9,Pearl);
            for(int i=0;i<2;i++){
                int color=selection==i?Gold:Silver;
                float y=TrackY(i)-39;
                LakeLetters(lakeKorean,i==0?"배경음악":"효과음",cx-TrackHalf,y,23,3,color,-1);
                LakeLetters(lakeSerif,Mathf.RoundToInt(100*(i==0?musicGain:fxGain))+"%",cx+TrackHalf,y,26,1,color,1);
            }
            LakeLetters(lakeKorean,"뒤로",cx,563,25,5,selection==2?Gold:Silver);
        }
        GL.PopMatrix();
    }
}
}
