using UnityEngine;

namespace EchoRoom {
public partial class EchoGame {
    readonly Rect[] tagBounds=new Rect[6];
    void WorldTags(Battle b,float w,float h){
        int count=0;
        for(int i=0;i<b.echoes.Count;i++){
            Echo e=b.echoes[i];
            if(e.ended||e.saved>0)continue;
            Vector3 p=view.WorldToViewportPoint(ArenaMesh.World(e.body.Pos,55*Battle.PilgrimScale+e.body.lift));
            float x=p.x*w,y=(1-p.y)*h-18;
            if(p.z<=0||x<46||x>w-46||y<114||y>h-153||(x<276&&y<168+b.echoes.Count*36))continue;
            if(Mathf.Abs(x-w*.5f)<45&&Mathf.Abs(y-h*.5f)<50)continue;
            int remain=e.tape.frames.Count-b.frame;
            bool rescue=remain>0&&remain<=180&&e.tape.reason=="death"&&e.tape.frames.Count>=rules.rescueMinTime*60;
            string text=(i+1).ToString();
            if(e.fallen)text+="  타락";
            else if(e.pulse>0)text+="  정화";
            else if(rescue)text+="   "+(remain/60f).ToString("0.0");
            else if(e.taint>0)text+="   "+e.taint+"%";
            float r=text.Length==1?11:39;
            Rect area=new Rect(x-r,y-11,r*2,22);
            bool skip=false;
            for(int j=0;j<count;j++)if(tagBounds[j].Overlaps(area)){skip=true;break;}
            if(skip)continue;
            tagBounds[count++]=area;
            Paper();
            if(r==11)Jewel(x,y,12,13,Ink(Night,.8f));
            else LakeBox(area.x,area.y,area.width,area.height,Ink(Night,.76f));
            GL.End();
            Words(text,x,y,14,e.fallen||e.taint>=70?Rose:e.pulse>0?Sage:rescue?Gold:Ice);
        }
    }
    void Reticle(Battle b,float w,float h){
        float kick=KickCurve(reticleAge)*(mintKick?.7f:1);
        float x=w*.5f,y=h*.5f-kick*16;
        Paper();
        if(autoAim){
            if(b.CanCorrupt&&b.echoes.Count>0&&b.greenWait==0)
                Jewel(x,h*.5f-(mintKick?kick*16:0),3,3,Ink(Sage));
            Vector3 p=view.WorldToViewportPoint(ArenaMesh.World(b.core,63*Battle.WardenScale+b.pose.height));
            if(b.pose.vanished||p.z<=0){GL.End();return;}
            x=p.x*w;y=(1-p.y)*h-kick*16;
        }
        if(x>18&&x<w-18&&y>18&&y<h-18){
            Color tint=Ink(autoAim?Gold:Pearl);
            for(int axis=-1;axis<=1;axis+=2){
                float d=axis*(10+kick*3);
                LakeBox(x+d-4.5f,y-1.5f,9,3,Ink(Night,.66f));
                LakeBox(x-1.5f,y+d-4.5f,3,9,Ink(Night,.66f));
                LakeBox(x+d-4,y-.8f,8,1.6f,tint);
                LakeBox(x-.8f,y+d-4,1.6f,8,tint);
            }
            Jewel(x,y,2.3f,2.3f,tint);
        }
        GL.End();
    }
    void LowerThird(float x,float h,string title,string line){
        float y=h-96;
        Paper();
        Shade(x,y-23,333,96,Night,.87f,true);Shade(x,y-23,-333,96,Night,.87f,true);
        Filigree(x,y,119,91,.85f);
        GL.End();
        Words(title,x,y,17,Gold,0,false,1.7f);
        LakeLetters(lakeKorean,line,x,y+41,26,.45f,Pearl);
    }
    void RenderCombat(Camera cam){
        if(cam!=view||!lakeMat||game==null||Dying||mode==Mode.Title||mode==Mode.Story||
            cam.pixelWidth<=0||cam.pixelHeight<=0)return;
        float aspect=cam.pixelWidth/(float)cam.pixelHeight;
        float w=LakeWidth(aspect),h=w/aspect,mid=w*.5f;
        GL.PushMatrix();
        try{
            GL.LoadPixelMatrix(0,w,h,0);
            if(Cutting){CutPanel(w,h);return;}
            if(ShowingSheet||video){
                DrawSheet(w,h);
                return;
            }
            if(!InCombat){
                string tag=mode==Mode.Replay?"전체 기록   ×4":mode==Mode.Rewind?"시간 되감기":"시간이 멈췄습니다";
                LowerThird(mid,h,tag,mode==Mode.Finale?"일곱 번째의 밤":"Enter   건너뛰기");
                return;
            }
            var b=game;
            Paper();
            Shade(0,0,w,149,Night,.94f);
            Shade(0,h,w,-178,Night,.91f);
            Impact hit=b.impact;
            if(hit.grade>0){
                float f=Mathf.Pow(1f-hit.age/(float)hit.Duration,2)*(.19f+hit.grade*.10f);
                float axis=Mathf.Sin(hit.angle-Forward(yaw).Angle);
                Shade(0,0,98,h,0xba262e,f*(1+axis),true);
                Shade(w,0,-98,h,0xba262e,f*(1-axis),true);
                Shade(0,0,w,66,0xba262e,f*.75f);Shade(0,h,w,-66,0xba262e,f*.75f);
            }
            GL.End();
            Vitals(b);WardenBar(b,mid);Timepiece(b,w);EchoList(b);
            Compass(b,w-90,h-86);Abilities(b,h);
            if(b.roaming)Cylinder(b,w,h);
            if(mode==Mode.Play){
                WorldTags(b,w,h);Reticle(b,w,h);
                string notice=b.frame<b.noticeUntil?b.message:b.frame<b.resonanceUntil?"공명   +"+b.resonanceBonus:"";
                if(!string.IsNullOrEmpty(notice)){
                    float y=h-(speechTime<3.75f?145:61);
                    Paper();Shade(mid,y-16,301,32,Night,.91f,true);Shade(mid,y-16,-301,32,Night,.91f,true);GL.End();
                    Words(notice,mid,y,17,Gold);
                }
            }
            if(spokenStage>=1&&speechTime<3.75f)
                LowerThird(mid,h,"크로노 이터   ·   "+phases[spokenStage],stageWords[spokenStage-1]);
        }finally{GL.PopMatrix();}
    }
}
}
