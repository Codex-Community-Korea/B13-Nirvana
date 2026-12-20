using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    void Transformation(Battle b){
        float t=b.cutTime;
        bool two=b.cutStage==2;
        anim=t*60;layer=0;slot=6;
        float aim=(b.pos-b.core).Angle;
        var axis=Point.Dir(aim);
        bool wide=t>=(two?3:3.5f);
        float k=two?1.18f:2.59f;
        figureLayer=10;
        NewWarden(b.core,b.VisibleForm,false);
        figureLayer=0;
        if(two&&t>=.79f&&t<1.18f){
            Place(b.core,0,aim);
            float crack=FadeStep(t,.79f,1.15f);
            for(int i=0;i<12*crack;i++){
                Vector3 p=V(-(i%3)*.93f,128-i*1.78f,23.6f);
                Rod(p,V(-((i+1)%3)*.93f,p.y-1.79f,p.z),.32f,.21f,0xff7921,4);
            }
        }
        if(wide||two&&t<.7f){
            // Stage a copy of the shooter in the camera foreground, never move the live target.
            var p=b.core+axis*(wide?170:192)+Point.Dir(aim+Mathf.PI*.5f)*(wide?50:34);
            Frame hero=new Frame(p,aim+Mathf.PI,false,false);
            hero.gait.heading=hero.aim;
            Pilgrim(p,hero.aim,White,false,false,hero);
        }
        Place(b.core,0,aim);
        if(two&&t<.7f){
            for(int i=0;i<75;i++){
                Vector3 q=V(97*Mathf.Cos(i*17),12+i*37%142,20+i*31%150);
                Rod(q,q+V(.5f,3.8f,0),.34f,.06f,0xffdfac,4);
            }
            if(b.shots.Count>0){
                Vector3 q=V(-4,82,102);
                Rod(q,q+V(0,0,10),2,2,Trim);
                Orb(q,2.2f,2.2f,0xffe9c1,8);
            }
        }
        if(!two&&t>=1&&t<2.6f){
            float u=FadeStep(t,1,2.53f);
            // Read only the death poses. Non-fatal loops leave dust, never a fake ally.
            int shown=0;
            foreach(Echo e in b.echoes){
                if(e.tape.reason!="death"||e.tape.frames.Count==0)continue;
                float a=shown++*2.4f+u*2.6f;
                Place(b.core,0,-Mathf.PI*.5f);
                Vector3 Trail(float v){
                    float r=(1-v)*121;
                    return V(r*Mathf.Cos(a+(v-u)*2.6f),34+v*61,-r*Mathf.Sin(a+(v-u)*2.6f));
                }
                for(int j=0;j<32;j++){
                    float q=j/32f;
                    float tail=Mathf.Max(0,u-.43f*q);
                    Vector3 m=Trail(tail),n=Trail(Mathf.Max(0,tail-.0135f));
                    if(tail<=0)break;
                    float light=(1-q)*(1-u);
                    Rod(m,n,.28f+1.2f*light,.08f+1.1f*light,light>.38f?0xffefaf:0xe19542,5);
                    Vector3 fleck=m+V(Mathf.Sin(11*j)*4,j%6,Mathf.Cos(7*j)*6);
                    Rod(fleck,fleck+V(2,2,0),.87f*(1-q),0,Trim,4);
                }
                Frame sample=e.tape.frames[e.tape.frames.Count-1];
                Point pos=b.core+Point.Dir(a)*(121-118*u);
                sample.lift=16+u*57;sample.gait.heading=a+Mathf.PI;
                slot=shown-1;echoAlpha=1-u;recovery=1;
                if(u<.93f){
                    int start=vertices.Count;
                    Pilgrim(pos,sample.gait.heading,Gold,true,false,sample);
                    Vector3 originSoul=World(pos,sample.lift+20);
                    var spin=Quaternion.AngleAxis(55+25*u,V(Mathf.Sin(a),0,Mathf.Cos(a)));
                    float size=1.2f*(1-FadeStep(u,.56f,.94f));
                    for(int j=start;j<vertices.Count;j++)
                        vertices[j]=originSoul+spin*(vertices[j]-originSoul)*size;
                }
            }
            slot=6;echoAlpha=1;Place(b.core,0,aim);
            for(int i=0;i<156;i++){
                float a=i*2.4f+u*2.9f;
                float r=(135+i%59)*(1-u);
                Vector3 p=Polar(r,20+u*62+i%32,a);
                Rod(p,p+Polar(5+u*8,1,a+1.7f),.78f,.02f,i%3==0?White:Trim,4);
            }
        }
        float x=t-k;
        if(x>=0&&x<1.35f){
            Vector3 origin=two?V(-3,119,20):V(0,106,35);
            for(int i=0;i<74;i++){
                float a=i*2.4f+x;
                Vector3 p=origin+V(Mathf.Sin(a),Mathf.Cos(a),.55f*Mathf.Sin(i*17))*(6+x*(20+i%61))-Vector3.up*24*x*x;
                Vector3 tip=V(Mathf.Cos(a*2),Mathf.Sin(a*2),.3f)*(1-x/1.35f);
                Rod(p-tip,p+tip*(3+i%6),1.9f*(1-x/1.35f),.02f,i%4==0?Brass:Bone,3);
            }
        }
        if(!wide)return;
        float wave=FadeStep(t,two?3:3.5f,two?4:5);
        for(int i=0;i<96;i++){
            float a=2.4f*i;
            float r=two?35+wave*210+i%32:76+i%83;
            Vector3 p=Polar(r,3+(two?Mathf.Sin(wave*3.14f)*(i%19):wave*(27+i%81)),a);
            float h=two?1.75f*(1-wave):.7f+i%4;
            Rod(p,p+V(h,h*1.8f,-h),h,.3f*h,two?0xf6c077:0x49363a,4);
        }
        if(two)Ring(b.core,43+wave*206,4,3*(1-wave)+.15f,Trim,90);
    }
}
}
