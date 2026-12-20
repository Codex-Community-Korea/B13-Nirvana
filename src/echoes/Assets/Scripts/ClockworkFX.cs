using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    // UV.z reserves the integer part for a motif and the fraction for its charge.
    // All boundary samples use the same plane and obstacle radii as combat.
    const int DialField=11,Fracture=12,CrossField=13,RamField=14,WaveField=15,
        MemoryField=16,SectorField=17,HourField=18,BrandField=19,GateField=20,EclipseField=21;
    static float Motif(int mode,float charge){return mode+.4f*Mathf.Clamp01(charge);}
    void Etch(Point a,Point b,Point c,Point d,float y,Vector3 u,Vector3 v,Vector3 w,Vector3 z){
        model=Matrix4x4.identity;
        Quad(World(a,y),World(b,y),World(c,y),World(d,y),White,1,u,v,w,z);
    }
    static float ReachFloor(Point p,Point ray,float radius,bool cover){
        float r=cover?Battle.ClearReach(p,ray,radius):radius;
        if(Mathf.Abs(ray.x)>.0001f)r=Mathf.Min(r,((ray.x>0?1152:-192)-p.x)/ray.x);
        if(Mathf.Abs(ray.y)>.0001f)r=Mathf.Min(r,((ray.y>0?752:-112)-p.y)/ray.y);
        return Mathf.Max(0,r);
    }
    void FaceClock(Point p,float radius,float charge,int mode=DialField,bool cover=true,
        float start=0,float span=Tau,float h=2.16f){
        int n=Mathf.Clamp(Mathf.CeilToInt(span*radius/(cover?4:10)),48,360);
        float k=Motif(mode,charge);
        Vector3 UV(Point offset){return V(offset.x/radius,offset.y/radius,k);}
        Point d=Point.Dir(start);
        Point last=d*ReachFloor(p,d,radius,cover);
        for(int i=1;i<=n;i++){
            d=Point.Dir(start+span*i/n);
            Point next=d*ReachFloor(p,d,radius,cover);
            if(next.Length+last.Length>1)
                Etch(p,p+last,p+next,p,h,V(0,0,k),UV(last),UV(next),V(0,0,k));
            last=next;
        }
    }
    // Floating faceted splinters. Each has a hot ridge and a darker back face.
    void Flake(Point center,float height,float width,float size,float angle,int hue){
        if(width<.04f||size<.08f)return;
        Place(center,height,angle);
        Vector3 a=V(0,-size*.35f,0),b=V(width*.22f,size*.65f,width*.32f);
        Vector3 l=V(-width,0,0),r=V(width,0,0),front=V(0,0,width),back=V(0,0,-width);
        Quad(l,a,front,b,hue,.84f);Quad(front,a,r,b,0xfff0c3);
        Quad(r,a,back,b,hue,.6f);Quad(back,a,l,b,hue);
    }
    void Crown(Point p,float radius,float charge,int left,bool cover,int hue){
        for(int i=0;i<24;i++){
            float a=Tau*i/24;
            Point ray=Point.Dir(a);
            float r=ReachFloor(p,ray,radius,cover);
            if(r<radius-1)continue;
            float u=.5f+.5f*Mathf.Sin(anim*.092f+i*1.87f);
            float burst=left>0?0:Mathf.Clamp01(-left/13f);
            float h=4+charge*(3+5*u)+burst*(16+5*(i%5));
            float length=(1-burst)*(i%2==0?9:4)*(1+charge*.66f+burst*1.4f);
            Flake(p+ray*(r-3-8*burst),h,1.25f+1.1f*charge,length,a+anim*.04f,i%6==0?White:hue);
        }
    }
    void Seal(Point center,float r,int left,int duration,int field,bool cover=true){
        if(left< -12)return;
        float t=Mathf.Clamp01(1-left/(float)Mathf.Max(1,duration));
        FaceClock(center,r,t,field,cover);
        Crown(center,r,t,left,cover,field==MemoryField?0xc992ff:0xff9a48);
        if(left<=0)return;
        float angle=Tau*t-Mathf.PI*.5f;
        if(field==MemoryField)angle=-Tau*t-Mathf.PI*.5f;
        Needle(center,angle,ReachFloor(center,Point.Dir(angle),r*.82f,cover),5,2.8f,Gold);
    }
    void Needle(Point origin,float a,float r,float h,float width,int hue){
        if(r<6)return;
        Point d=Point.Dir(a),n=new Point(-d.y,d.x);
        Point basePt=origin+d*(r*.15f),end=origin+d*r;
        Vector3 left=World(basePt+n*width,h),right=World(basePt-n*width,h);
        Vector3 edge=World(end,h),hub=World(origin,h),ridge=World(basePt,h+width*.75f);
        model=Matrix4x4.identity;
        Quad(hub,left,edge,ridge,hue);Quad(hub,ridge,edge,right,0xfff7cf);
        Point crest=origin+d*(r*.78f);
        for(int j=-1;j<=1;j+=2){
            Vector3 prong=World(crest+n*(j*width*1.48f)-d*(width*.5f),h);
            Quad(World(crest-d*(width*2),h),prong,edge,World(crest,h),hue,.88f);
        }
    }
    void BladeArt(Battle b){
        Point c=b.core;
        int pass=Mathf.Clamp((b.age-b.beat+15)/48,0,b.Passes-1);
        int age=b.age-b.beat-pass*48;
        bool active=age>=0&&age<=32;
        float a=b.Blade(pass);
        FaceClock(c,Battle.SweepReach,Mathf.Clamp01(1+age/42f),SectorField,true,b.facing-1.8f,3.6f);
        float width=active?8:4;
        float reach=ReachFloor(c,Point.Dir(a),Battle.SweepReach,true);
        Needle(c,a,reach,17,width,active?0xffb230:0xff763c);
        if(!active)return;
        int sign=pass%2==0?1:-1;
        for(int i=0;i<10;i++){
            float u=i/10f;
            float swing=a-sign*.38f*u;
            Point dir=Point.Dir(swing);
            float r=ReachFloor(c,dir,Battle.SweepReach,true);
            if(r<6)continue;
            if(i%2==0)Needle(c,swing,r*(1-.11f*u),13-i*.6f,(1-u)*2.6f,0xea7751);
            Flake(c+dir*(r-3),17+u*11,2.6f*(1-u),17*(1-u),swing,Gold);
        }
    }
    void Causeway(Point p,Point axis,float back,float forward,float halfWidth,float t,int mode,float height){
        Point n=new Point(-axis.y,axis.x);
        float k=Motif(mode,t),length=back+forward;
        int slices=mode==RamField?32:1;
        Point lastA=p,lastB=p;Vector3 u=Vector3.zero,v=Vector3.zero;
        for(int j=0;j<=slices;j++){
            float s=2f*j/slices-1;
            Point start=p-axis*back+n*(halfWidth*s);
            float span=mode==RamField?ReachFloor(start,axis,length,true):length;
            Point end=start+axis*span;
            Vector3 a=V(-back/48,s,k),b=V((span-back)/48,s,k);
            if(j>0)Etch(lastA,lastB,end,start,height,u,v,b,a);
            lastA=start;lastB=end;u=a;v=b;
        }
    }
    void Fault(Point origin,Point axis,float back,float forward,float width,int left,int mode,float height){
        float power=Mathf.Clamp01(1-left/(mode==CrossField?72f:58f));
        Causeway(origin,axis,back,forward,width,power,mode,height);
        if(left>36)return;
        Point side=new Point(-axis.y,axis.x);
        for(int j=-(int)(back/23);j<=(int)(forward/23);j++){
            float u=.5f+.5f*Mathf.Sin(7*j+anim*.13f);
            float t=left>0?power*.25f:Mathf.Clamp01(1+left/14f);
            float z=left>0?u*8+4:(7+u*9)*t+5;
            Point at=origin+axis*(j*23)+side*(Mathf.Sin(j*3.7f)*width*.6f);
            Flake(at,z,4*t,(26+u*34)*t,anim*.11f+j,mode==CrossField?0xffb250:0xef645d);
        }
    }
    void ChimeWave(Battle b){
        float radius=b.WaveRadius;
        if(radius<1||radius>1680)return;
        int n=Mathf.Clamp(Mathf.CeilToInt(radius*.68f),64,640);
        float k=Motif(WaveField,1);
        Point center=b.landing;
        for(int j=0;j<n;j++){
            float a=Tau*j/n;
            Point d=Point.Dir(a),next=Point.Dir(Tau*(j+1)/n);
            if(ReachFloor(center,d,radius,true)<radius-.01f||ReachFloor(center,next,radius,true)<radius-.01f)continue;
            float inner=Mathf.Max(.2f,radius-12),outer=radius+12;
            float u=radius*a/42,v=radius*Tau*(j+1)/n/42;
            Etch(center+d*inner,center+next*inner,center+next*outer,center+d*outer,3,V(u,-1,k),V(v,-1,k),V(v,1,k),V(u,1,k));
            float y=13+Mathf.Sin(18*a+anim*.33f)*4;
            float z=13+Mathf.Sin(18*Tau*(j+1)/n+anim*.33f)*4;
            model=Matrix4x4.identity;
            Quad(World(center+d*radius,y),World(center+next*radius,z),World(center+next*radius,z+2),World(center+d*radius,y+2),0xffdb87);
            if(j%4==0)Flake(center+d*(radius-6),y+3,1.45f,13,a,Gold);
        }
    }
}
}
