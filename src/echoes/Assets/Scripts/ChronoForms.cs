using System.IO;
using UnityEngine;
namespace EchoRoom {
public sealed partial class ArenaMesh {
    // Chrono1..3 are compact exports from the three GLBs. Each rigid part retains
    // its own pivot. The cloth and roots have continuous procedural skin weights.
    sealed class Segment {
        public string name;
        public Vector3 pivot;
        public Vector3[] p,uv;
        public Color32[] tint;
        public int[] indices;
        public float[] flex,phase;
        public int side;
    }
    static readonly Segment[][] forms=new Segment[4][];
    static Vector3 ReadPoint(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static Segment[] ReadForm(int number){
        if(forms[number]!=null)return forms[number];
        TextAsset data=Resources.Load<TextAsset>("Chrono"+number);
        if(!data)throw new InvalidDataException("Missing Chrono"+number);
        using(var r=new BinaryReader(new MemoryStream(data.bytes))){
            if(r.ReadInt32()!=0x31454342)throw new InvalidDataException(data.name);
            Segment[] list=new Segment[r.ReadInt32()];
            for(int k=0;k<list.Length;k++){
                Segment a=list[k]=new Segment{name=r.ReadString(),pivot=ReadPoint(r)};
                int n=r.ReadInt32(),count=r.ReadInt32();
                a.side=a.name.EndsWith("-1")?1:-1;
                a.p=new Vector3[n];a.tint=new Color32[n];a.uv=new Vector3[n];
                a.flex=new float[n];a.phase=new float[n];
                for(int i=0;i<n;i++){
                    var v=a.p[i]=ReadPoint(r);
                    a.tint[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                    int kind=r.ReadByte();
                    Vector3 full=v+a.pivot;
                    a.uv[i]=V(.51f+full.x*.004f,.23f+full.y*.004f,kind==1?.1f:kind==2?10.25f:10);
                    if(a.name=="Heart"||a.name=="Eclipse"||a.name=="Porcelain1"||a.name=="Porcelain-1")
                        a.uv[i]=V(v.x/11,v.y/11,a.name=="Heart"?9.61f:a.name=="Eclipse"?9.71f:9.81f);
                    a.flex[i]=Mathf.Clamp01((70-full.y)/42);
                    a.phase[i]=Mathf.Atan2(full.x,full.z)*3+full.y*.055f;
                }
                a.indices=new int[count];
                for(int i=0;i<count;i++)a.indices[i]=r.ReadUInt16();
            }
            return forms[number]=list;
        }
    }
    public static void WarmForms(){for(int i=1;i<=3;i++)ReadForm(i);}
    int replayForm;
    static Matrix4x4 Around(Vector3 p,Quaternion q){
        return Matrix4x4.TRS(p,q,Vector3.one)*Matrix4x4.Translate(-p);
    }
    void NewWarden(Point c,int stage,bool midnight){
        Battle b=sceneGame;
        bool cut=!isReplay&&b.InCut;
        BossPose pose=visualPose;
        float t=cut?b.cutTime:0;
        bool last=cut&&b.cutStage==3;
        float sink=last?FadeStep(t,0,.92f)*(1-FadeStep(t,1.94f,2.55f)):0;
        float rise=last?FadeStep(t,2.59f,3.55f):1;
        float ending=isReplay?0:b.finishProgress;
        float aim=cut||!pose.oriented?((isReplay?replayTarget:b.pos)-c).Angle:pose.heading;
        float wave=Mathf.Sin(anim*.054f),walk=Mathf.Clamp01(rootStep.Length*.5f);
        float bob=cut?0:2+wave*(stage==3?3.5f:1.6f);
        float angle=pose.bank+walk*2*Mathf.Sin(rootPhase*Tau);
        float tilt=pose.lean;
        if(cut){pose=new BossPose();tilt=9*sink;angle=0;}
        Vector3 impulse=Quaternion.Inverse(Quaternion.Euler(0,90+aim*Mathf.Rad2Deg,0))*V(pose.recoil.x,0,-pose.recoil.y);
        Place(c,(bob-12*sink+pose.height/Battle.WardenScale)*Battle.WardenScale,aim);
        model*=Matrix4x4.Scale(Vector3.one*Battle.WardenScale);
        Matrix4x4 basis=model;
        Matrix4x4 body=basis*Matrix4x4.Translate(V(0,-10*pose.coil,0))*
            Around(V(0,55,0),Quaternion.Euler(tilt-impulse.z*13,pose.twist*19,angle+impulse.x*14));
        float progress=b.beat>0?Mathf.Clamp01(b.age/(float)b.beat):0;
        float crank=anim*.45f+progress*progress*140;
        if(!isReplay&&(b.CastingRewind||b.Rewinding))crank=-anim*4;
        if(cut)crank=-360*FadeStep(t,1.1f,2.95f);
        crank-=ending*1100;
        float sway=Mathf.Sin(anim*.063f)*4;
        float clutch=last?FadeStep(t,0,.78f)*(1-FadeStep(t,2,2.54f)):0;
        bool rush=!isReplay&&!cut&&b.RushActive;
        foreach(Segment a in ReadForm(stage)){
            string id=a.name;
            bool mantle=id=="Mantle",roots=id=="RootMass";
            Vector3 pivot=a.pivot;
            Matrix4x4 m=body;
            Quaternion spin=Quaternion.identity;
            float size=1;int s=a.side;
            if(roots)m=basis;
            if(id.StartsWith("Bough_")||id.StartsWith("WristBell_")){
                Vector3 joint=V(s*15,75,0);
                Vector3 wrist=V(s*(stage==2&&s<0?43:51),stage==3?98:stage==2?55-11*s:59-18*s,stage==2&&s<0?32:13);
                Vector3 rest=wrist-joint;
                Vector3 offset=V(0,wave*3+s*walk*4,0);
                Vector3 target=Vector3.Lerp(wrist+offset,V(s*40,109,14),pose.arms);
                target=Vector3.Lerp(target,V(s*22,54,38),rush?1:pose.summon);
                target=Vector3.Lerp(target,V(s*5,64,31),clutch);
                target=Vector3.Lerp(target,V(s*26,59,19),1-rise);
                Quaternion q=Quaternion.FromToRotation(rest,target-joint);
                if(id.StartsWith("WristBell_"))pivot=joint+q*rest+(pivot-wrist);
                else m*=Around(joint,q);
            }
            if(id.Contains("Bell")&&!id.StartsWith("Split"))
                spin=Quaternion.Euler(sway+5*tilt/3,0,sway+s*pose.arms*18+(cut&&!last?29*Mathf.Sin(t*10)*FadeStep(t,1.6f,2):0));
            if(id=="DialFan"){
                float breakTurn=cut&&!last?1-FadeStep(t,1.18f,2.9f):0;
                spin=Quaternion.Euler(0,0,stage==2?44*breakTurn-4*wave:0);
            }
            if(id=="Hour"||id=="Minute"){
                float reverse=cut&&!last?1-FadeStep(t,1.18f,2.72f):0;
                if(stage==2){
                    pivot=Vector3.Lerp(pivot,V(0,100,-3),reverse);
                    pivot.y+=3*Mathf.Sin(anim*.044f+s+pivot.x);
                }
                spin=Quaternion.Euler(0,0,reverse*285+wave*10+pose.arms*60);
            }
            if(id.StartsWith("HeartHand"))spin=Quaternion.Euler(0,0,crank*(s>0?1:.25f));
            if(id=="Heart")size=1+.045f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(anim*.134f)),8);
            if(id.StartsWith("SplitBell")){
                if(cut)pivot.x*=.3f+.7f*FadeStep(t,2.59f,3.15f);
                spin=Quaternion.Euler(0,0,s*16*rise);
            }
            if(id.StartsWith("Shard_")){
                Quaternion plane=Quaternion.Euler(40.1f,0,0);
                spin=plane*Quaternion.Euler(0,0,anim*.47f-ending*650)*Quaternion.Inverse(plane);
                size=.36f+.64f*rise+ending*.6f;
            }
            if(id.StartsWith("Memory_"))pivot.y+=Mathf.Sin(anim*.06f+pivot.x)*1.6f;
            model=m*Matrix4x4.TRS(pivot,spin,Vector3.one*size);
            int first=vertices.Count;
            for(int i=0;i<a.p.Length;i++){
                Vector3 v=a.p[i];
                if(mantle){
                    float flutter=Mathf.Sin(anim*.086f+a.phase[i]);
                    v+=V(flutter*2.7f,2*wave+flutter,-walk*6+2.2f*flutter)*a.flex[i];
                }else if(roots){
                    float stride=Mathf.Sin(rootPhase*Tau+a.phase[i]);
                    float lightness=stage==3?1:walk;
                    v.y+=a.flex[i]*lightness*(stage==3?3*Mathf.Sin(anim*.079f+a.phase[i]):4*Mathf.Max(0,stride));
                    v.z+=a.flex[i]*stride*lightness*3;
                }
                Vertex(v,a.tint[i],a.uv[i]);
            }
            for(int i=0;i<a.indices.Length;i++)triangles.Add(first+a.indices[i]);
        }
        model=body;
        if(cut||ending>0)return;
        if(pose.exposed||midnight){
            Ring(c,55*Battle.WardenScale,4,3,Gold);
            int n=b.Exposed?Mathf.CeilToInt(12f*b.OpeningLeft/b.OpeningTicks):12;
            for(int i=0;i<12;i++){
                Point ray=Point.Dir(-Mathf.PI*.5f+i*Tau/12)*Battle.WardenScale;
                Line(c+ray*58,c+ray*(i%3==0?74:68),5,i<n?4:2,i<n?0xfff0a6:Brass);
            }
        }else Ring(c,56,2.3f,1.7f,stage==3?0xbf4837:0xda8053);
    }
}
}
