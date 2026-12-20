using UnityEngine;
namespace EchoRoom {
public partial class EchoGame {
    // Descriptions use the contribution of a single imprint, before stacking.
    static readonly string[] markText={
        "리볼버 연사 속도","반격 기회에 주는 피해","일반 적을 뚫고 나가는 탄환",
        "최대 체력","스태미나 회복 대기 시간","잔재와 결속할 수 있는 거리",
        "이 잔재가 주변 잔재를 보호","잔재와 0.5초 안에 같은 적 명중","자정에 주는 피해 배율",
        "기억의 낙인 무효화","리볼버 장탄 수"
    };
    static readonly string[] markPower={
        "+25%","+40%","관통","+10","−40%","+50%","자동 결속","피해 +20%","+1","1회","+2발"
    };
    static readonly string[] markSaved={
        "+37.5%","+60%","관통 후 피해 +50%","+15","−60%","+75%","보호 범위 +50%","피해 +30%","+1.5","2회","+3발"
    };
    void MarkGlyph(int id,float x,float y,int hue){
        Color pen=Ink(hue),faint=Ink(hue,.57f);
        void Line(float a,float b,float c,float d){StrokeLine(x+a,y+b,x+c,y+d,2.2f,pen);}
        void Rhombus(float radius){
            Line(0,-radius,radius,0);Line(radius,0,0,radius);
            Line(0,radius,-radius,0);Line(-radius,0,0,-radius);
        }
        Ring(x,y,57,56,Ink(Night,.63f));Ring(x,y,57,1.2f,pen);
        Ring(x,y,52,1,faint);
        for(int i=0;i<24;i++){
            float a=i*Mathf.PI/12,u=Mathf.Sin(a),v=Mathf.Cos(a);
            StrokeLine(x+u*48,y+v*48,x+u*52,y+v*52,i%3==0?2:1,i%3==0?pen:faint);
        }
        for(int k=-1;k<=1;k+=2){
            Jewel(x+k*57,y,6,4,pen);Jewel(x,y+k*57,4,6,pen);
        }
        switch(id){
        case 0:
            for(int i=-1;i<=1;i++){
                float h=i*14;
                Line(-21,h+7,0,h-8);Line(0,h-8,21,h+7);
            }
            Line(0,-31,0,30);break;
        case 1:
            Rhombus(22);Line(-26,26,26,-26);Line(13,-24,26,-26);Line(24,-13,26,-26);
            Spark(x,y,10,1);break;
        case 2:
            Ring(x,y,20,2,faint);Line(-32,0,31,0);Line(17,-9,31,0);Line(17,9,31,0);
            Line(-24,-7,-8,-7);Line(-24,7,-8,7);break;
        case 3:
            for(int k=-1;k<=1;k+=2){
                Line(0,23,24*k,-3);Line(24*k,-3,18*k,-18);Line(18*k,-18,8*k,-18);Line(8*k,-18,0,-10);
            }
            Spark(x,y-2,11,1);break;
        case 4:
            Line(-19,-24,19,-24);Line(-19,24,19,24);
            Line(-16,-23,16,23);Line(16,-23,-16,23);
            Jewel(x,y+15,8,6,pen);break;
        case 5:
            Ring(x,y,13,2,pen);Ring(x,y,24,1.6f,faint);Spark(x,y,7,1);
            Line(-31,0,-19,0);Line(31,0,19,0);Line(0,-31,0,-19);Line(0,31,0,19);break;
        case 6:
            for(int k=-1;k<=1;k+=2){
                Line(0,-26,21*k,-17);Line(21*k,-17,17*k,10);Line(17*k,10,0,27);
            }
            Spark(x,y-3,14,1);break;
        case 7:
            Ring(x-11,y,19,2.1f,pen);Ring(x+11,y,19,2.1f,pen);
            Ring(x,y,28,1,faint,.27f,-.135f);Ring(x,y,28,1,faint,.27f,.365f);
            Spark(x,y,11,.96f);break;
        case 8:
            Ring(x,y,26,2,pen);Line(0,0,0,-31);Line(0,0,15,17);
            Spark(x,y,9,1);break;
        case 9:
            Rhombus(28);Rhombus(19);Line(-19,-19,19,19);Line(19,-19,-19,19);Jewel(x,y,6,6,pen);break;
        case 10:
            Ring(x,y,30,1.5f,pen);
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3;
                Ring(x+19*Mathf.Sin(a),y+19*Mathf.Cos(a),6.5f,2,pen);
            }
            Jewel(x,y,5,5,pen);break;
        }
    }
    void ImprintPage(float w,float top){
        float mid=w*.5f;
        string reason=game.record.reason=="timeout"?"시간 만료":string.IsNullOrEmpty(game.cause)?"전사":game.cause;
        Words("LOOP   "+game.Loop.ToString("00")+"    /    07",mid,top+54,17,Gold,0,true,2);
        LakeLetters(lakeKorean,"잔재에 새길 각인",mid,top+110,42,4,Pearl);
        Paper();Ornament(mid,top+159,200);GL.End();
        Words(BattleTime(game.frame)+"    ·    "+reason+"    ·    보스 피해  "+game.total.ToString("N0")+
              "     (나  "+game.record.damage.ToString("N0")+"   /   잔재  "+(game.total-game.record.damage).ToString("N0")+")",mid,top+192,17,Silver);
        for(int i=0;i<3;i++){
            int id=choices[i];
            Rect r=SheetRow(i,w);
            bool current=focusItem==i;
            float x=r.center.x,y=top+r.y-(current?5:0),edge=r.width*.5f;
            int tone=current?Gold:Ice;
            Paper();
            LakeBox(r.x-3,y-3,r.width+6,r.height+6,Ink(Night,.57f));
            LakeBox(r.x,y,r.width,r.height,Ink(current?0x132842:0x0a162a,.96f));
            Shade(r.x,y,r.width,210,current?0x58718b:0x30476a,current?.41f:.25f);
            Shade(r.x,y+r.height,r.width,-130,Night,.64f);
            for(int j=-1;j<=1;j+=2){
                float sx=x+j*edge,sy=j<0?y:y+r.height;
                float thick=current?1.65f:1.12f;
                LakeBox(sx,y,-j*thick,r.height,Ink(tone,current?.94f:.49f));
                LakeBox(r.x,sy,r.width,-j*thick,Ink(tone,current?.94f:.49f));
                for(int k=-1;k<=1;k+=2){
                    float corner=x+k*(edge-8);
                    StrokeLine(corner-k*21,sy-j*8,corner,sy-j*8,1.2f,Ink(tone));
                    StrokeLine(corner,sy-j*29,corner,sy-j*8,1.2f,Ink(tone));
                    Jewel(corner,sy-j*8,2.5f,2.5f,Ink(tone));
                }
            }
            MarkGlyph(id,x,y+104,tone);
            Filigree(x,y+207,100,9,.6f);Spark(x,y+207,5,.8f);
            if(current)Spark(x,y+r.height,11,1);
            GL.End();
            Words((i+1).ToString("00"),x,y+23,16,tone,0,true,1);
            LakeLetters(lakeKorean,Names[id],x,y+182,26,2.5f,Pearl);
            Words(markText[id],x,y+242,17,Silver);
            Words(markPower[id],x,y+286,26,tone);
            Words("구원 시   "+markSaved[id],x,y+348,16,Gold);
        }
        Words("잔재가 사라져도 각인은 남습니다.",mid,top+671,18,Pearl);
        Words("1   ·   2   ·   3     또는     클릭으로 선택",mid,top+726,16,Gold);
    }
}
}
