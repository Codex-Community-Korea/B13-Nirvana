Shader "EchoRoom/Faceted" {
 Properties {
    _Player("Masked pilgrim",2D)="white"{}
    _Memories("Pilgrim and memories",2D)="white"{}
    _PlayerBack("Pilgrim rear reference",2D)="white"{}
    _Warden("Bell keeper",2D)="white"{}
    _Forest("Ash forest",2D)="white"{}
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _Player,_PlayerBack,_Memories,_Warden,_Forest;
   float3 _SightTarget;
   float4 _HeroShadow,_RootShadow,_ShellHit,_GunLight;
   float4 _CoverShade[6];
   float _DuskTime,_PhaseTint;
   // Distance, light and fog share a single low western sun.
   static const float3 sunDir=float3(.234,.116,.965);
   float hash21(float2 p){
      float3 a=frac(p.xyx*float3(.1031,.103,.0973));
      a+=dot(a,a.yzx+33.33);
      return frac((a.x+a.y)*a.z);
   }
   float hazeNoise(float2 uv){
      float2 f=frac(uv);uv=floor(uv);
      f=f*f*(3-2*f);
      return lerp(lerp(hash21(uv),hash21(uv+float2(1,0)),f.x),
                  lerp(hash21(uv+float2(0,1)),hash21(uv+1),f.x),f.y);
   }
   float3 sunset(float3 d){
      float alt=max(0,d.y);
      float facing=saturate(dot(d,normalize(sunDir)));
      float heat=pow(facing,6);
      float3 horizon=lerp(float3(.78,.365,.425),float3(1,.575,.275),heat);
      float3 sky=lerp(horizon,float3(.495,.225,.416),smoothstep(.0,.25,alt));
      sky=lerp(sky,float3(.092,.099,.247),smoothstep(.16,.57,alt));
      sky=lerp(sky,float3(.036,.053,.14),smoothstep(.55,1,alt));
      float2 q=d.xz/(alt+.095)*float2(1.65,1.22)+float2(.011*_DuskTime,0);
      float cloud=.53*hazeNoise(q)+.29*hazeNoise(2.31*q)+.18*hazeNoise(q*5.27);
      float mask=smoothstep(.38,.71,cloud)*smoothstep(.025,.19,alt);
      float3 edge=lerp(float3(.98,.44,.352),float3(.27,.19,.384),smoothstep(.08,.42,alt));
      sky=lerp(sky,lerp(edge,float3(.182,.116,.271),smoothstep(.54,.79,cloud)),.71*mask);
      sky+=float3(.37,.16,.04)*pow(facing,22)+float3(.96,.46,.135)*pow(facing,260);
      float3 disc=lerp(sky,float3(1,.947,.72),smoothstep(.99815,.99848,facing));
      float eclipse=saturate(_PhaseTint-1);
      float rim=exp(-abs(facing-.99813)*3300.);
      disc=lerp(disc,float3(.026,.016,.043),smoothstep(.99813,.99839,facing)*eclipse);
      return disc+float3(2.3,1.4,.48)*rim*eclipse;
   }
   float shadeTrail(float2 world,float4 caster){
      float2 delta=world-caster.xy;
      float t=saturate(-dot(delta,float2(.235,.972))/max(.001,caster.w));
      float r=length(delta+t*float2(.235,.972)*caster.w);
      return (1-smoothstep(caster.z*.48,1.32*caster.z+.24*t,r))*(1-.56*t);
   }
   struct Input { float4 pos:POSITION; float4 color:COLOR; float3 uv:TEXCOORD0; };
   struct Varyings { float4 pos:SV_POSITION; float4 color:COLOR; float3 uv:TEXCOORD0; float3 world:TEXCOORD1; };
   Varyings vert(Input i) {
      Varyings o;
      o.pos=UnityObjectToClipPos(i.pos);
      o.color=i.color;o.uv=i.uv;o.world=mul(unity_ObjectToWorld,i.pos).xyz;
      #ifndef UNITY_COLORSPACE_GAMMA
      o.color.rgb=GammaToLinearSpace(o.color.rgb);
      #endif
      return o;
   }
   // Engraved metal, amber enamel and light from beneath the floor.
   // The mesh clips each glyph against cover before these details are shaded.
   float stroke(float d,float w){
      float aa=clamp(fwidth(d)*.65,.0005,.03);
      return 1-smoothstep(w,w+aa,abs(d));
   }
   float tooth(float phase,float width){
      return stroke(frac(phase+.5)-.5,width);
   }
   float3 warningInk(float3 coord,float3 world,float3 atmosphere,float dist){
      float mode=floor(coord.z+.001);
      float t=saturate((coord.z-mode)*2.5);
      float2 q=coord.xy;
      float2 pos=world.xz;
      float time=_DuskTime;
      float grain=hazeNoise(pos*3.2);
      float patina=hazeNoise(pos*13);
      float3 copper=float3(1,.49,.145);
      float3 gold=float3(1,.79,.39);
      float3 hot=float3(1,.305,.084);
      float3 coal=float3(.124,.057,.105);
      float light=0,halo=0,filigree=0;
      if(mode>=12&&mode<=15){
         float u=q.x,v=abs(q.y);
         float phase=u-time*1.65;
         float ripple=sin(u*5.6+time*2.7)*.47+sin(9*u-time*4.3)*.17;
         float serration=abs(frac(u*2)-.5)*2;
         float rail=stroke(v-.94,.027)+.7*stroke(v-.78,.011);
         float small=tooth(u*7,.11)*step(.79,v);
         filigree=rail+small;
         if(mode==12){
            // Uneven crack with branching, incandescent edges.
            float crack=(hazeNoise(float2(u*4,31))-.5)*.7+.28*ripple;
            float d=abs(q.y-crack);
            float split=abs(v-abs(crack)-.50*serration);
            light=stroke(d,.035+.07*t)+.67*stroke(split,.018)*step(.47,grain);
            halo=exp(-5*d)+.45*exp(-11*split);
            filigree+=.75*tooth(u,.035)*step(.5,v);
            hot=float3(1,.17,.078);
         }else if(mode==13){
            // Opposed clock chains converge at midnight.
            float loop=length(float2((frac(phase*.8)-.5)*1.25,q.y));
            light=stroke(loop-.44,.047)+.7*stroke(v,.032);
            halo=exp(-6*abs(loop-.44))+.51*exp(-4*v);
            filigree+=stroke(v-.71+.17*serration,.016);
            hot=float3(1,.26,.09);
         }else if(mode==14){
            float thorn=abs(frac((u+v*.85)*.59-time*.94)-.5);
            float root=abs(v-.4-.15*sin(u*2.2-time*3.1)-.07*ripple);
            light=stroke(thorn,.032)*(1-smoothstep(.5,.85,v))+.6*stroke(root,.024);
            halo=exp(-6*thorn)+.55*exp(-9*root);
            filigree+=tooth(u*1.4,.16)*step(.8,v);
         }else{
            float wave=abs(q.y-.4*sin(6.283*u+time*6));
            light=stroke(wave,.086)+.72*stroke(v-.74,.06);
            halo=exp(-3*wave)+.5;
            hot=gold;
         }
         halo+=.34*exp(-9*(1-v));
      }else{
         float r=length(q);
         float a=atan2(q.x,-q.y+.00001)/6.2831853;
         float arc=frac(a+1);
         float winding=a-time*.037;
         float quarter=cos(a*25.13274);
         float leaf=abs(sin(a*37.69911));
         float rose=abs(r-.21-.37*leaf);
         float ring=abs(r-.88);
         float rim=stroke(r-.979,.014)+stroke(r-.812,.005)+.56*stroke(r-.758,.004);
         float teeth=tooth(winding*36,.21)*step(.656,r)*step(r,.717);
         float tick=tooth(a*60,.058)*step(.893,r)*step(r,.966);
         float hour=tooth(a*12,.031)*step(.78,r)*step(r,.98);
         filigree=rim+.67*tick+.65*teeth+hour+stroke(r-.653,.005);
         light=stroke(rose,.007)+.83*stroke(r-.187,.013)+stroke(r-.1,.009);
         light+=stroke(r-.87,.012)*step(arc,t)+.74*tooth(a*12,.007)*step(.27,r)*step(r,.71);
         halo=exp(-18*ring)+.7*exp(-29*rose)+.8*exp(-12*r)+.32*exp(-19*abs(r-.66));
         if(mode==16||mode==20){
            hot=mode==16?float3(.913,.235,.72):float3(.92,.55,.24);
            coal=float3(.089,.058,.163);
            light+=stroke(r-.43-.12*sin(a*18.84956+time*3),.009);
         }
         if(mode==17){
            float path=abs(r-.931);
            light=stroke(path,.012)+.72*tooth(a*24,.015)*step(.59,r);
            halo=exp(-13*path)+.19*grain;
            filigree=rim+hour+tick+stroke(r-.49,.004);
         }
         if(mode==18||mode==21){
            float u=length(world.xz)*.76;
            float ray=tooth(a*(mode==18?12:48),.019);
            float edge=abs(frac(u+time*.38)-.5);
            halo=.28*grain+exp(-8*edge)*.47+.48*ray;
            light=stroke(edge,.015)+ray;
            filigree=tooth(a*96,.12)*step(.33,edge)+tooth(a*24,.03);
            if(mode==21){halo*=.75;light*=.65;}
         }
         if(mode==19){
            filigree+=stroke(max(abs(q.x),abs(q.y))-.973,.011);
            hot=float3(.98,.22,.45);
         }
      }
      float beat=.82+.18*sin(time*(5+8*t)+grain*1.3);
      float3 base=coal+float3(.135,.061,.071)*grain+float3(.14,.015,.003)*t;
      float3 c=base+hot*halo*(.26+.48*t)*beat;
      c=lerp(c,lerp(copper,gold,patina)*(.72+.28*t),saturate(filigree));
      c+=hot*pow(saturate(halo),3)*.25;
      c=lerp(c,lerp(hot,float3(1,.939,.674),t*t),saturate(light));
      c+=float3(.28,.18,.105)*smoothstep(.98,1,t)*(.55+grain);
      return lerp(c,atmosphere,.24*smoothstep(7,43,dist));
   }
   float4 pigment(Varyings i) {
      // Fade the section of the boss blocking the player without tilting the view.
      if(i.color.a<.5){
         float3 ray=_SightTarget-_WorldSpaceCameraPos;
         float3 eye=i.world-_WorldSpaceCameraPos;
         float t=dot(eye,ray)/max(dot(ray,ray),.001);
         if(t<1){
            float radius=length(eye-t*ray)/max(t,.1);
            float fade=(1-smoothstep(.82,1.85,radius))*smoothstep(0,.08,1-t);
            float noise=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584))));
            clip(noise-fade*.96);
         }
      }
      float k=i.uv.z;
      float3 c=i.color.rgb;
      float2 uv=i.uv.xy;
      if(k>10.15&&k<10.4){
          float3 fabric=tex2D(_Warden,uv).rgb;
          c*=.77+1.42*fabric;
      }
      if(k>0.5&&k<2.5){
        float4 ink=k<1.5?tex2D(_Player,uv):tex2D(_Warden,uv);
        c*=lerp(float3(.19,.145,.15),ink.rgb,ink.a)*1.48;
      }
      if(k>6.5&&k<7.5){
        float4 ink=tex2D(_PlayerBack,uv);
        c*=lerp(float3(.19,.145,.15),ink.rgb,ink.a)*1.48;
      }
      if((k>.5&&k<1.5||k>6.5&&k<7.5)&&i.color.b>i.color.r*1.2)c=c*float3(.42,.95,1.28)+float3(.018,.18,.24);
      float3 eyeRay=i.world-_WorldSpaceCameraPos;
      float dist=length(eyeRay);
      float3 d=eyeRay/max(.0001,dist);
      float facing=saturate(dot(d,normalize(sunDir)));
      float3 air=lerp(float3(.41,.255,.431),float3(.971,.438,.282),pow(facing,5));
      if(k>=29.9){
         // Integer portion selects the underlying mesh material. The fractional
         // part follows the advancing cleansing wave, not a global recolor.
         float skin=floor(k+.001)-30;
         float saved=saturate(frac(k+.001)*2.5);
         float shine=4*saved*(1-saved);
         float visible=saturate((i.color.a*255-step(.5,i.color.a)*128)/127);
         clip(visible-.008);
         float3 face=cross(ddy(i.world),ddx(i.world));
         float3 n=face*rsqrt(max(1e-12,dot(face,face)));
         float rim=pow(saturate(1-abs(dot(d,n))),1.6);
         float2 q=float2(i.world.x+i.world.z*.81,i.world.y);
         float noise=hazeNoise(q*23.5);
         float3 gold=float3(1,.64,.28);
         float3 ember=float3(1,.038,.024);
         float3 light=lerp(ember,gold,saved);
         float3 surface=c;
         if(skin==1){
             // The middle and right robes are sampled on the curved front
             // panels. Keep the existing seamless rear and articulated mask.
             float2 cloth=(uv-float2(.495,.052))*56;
             float h=saturate(cloth.y/53);
             float x=clamp(cloth.x,-7,7)*.0083;
             float2 a=float2(.516+x,.058+h*.915);
             float2 b=float2(.823+x+.024*h,.068+h*.848);
             surface*=lerp(tex2D(_Memories,b).rgb,tex2D(_Memories,a).rgb,saved);
         }
         if(skin==3){
             float3 feather=lerp(tex2D(_Memories,uv+float2(.32,.006)).rgb,tex2D(_Memories,uv).rgb,saved);
             surface=feather*(.69+surface.r);
         }
         if(skin==7){
             float4 back=tex2D(_PlayerBack,uv);
             surface*=lerp(float3(.19,.145,.15),back.rgb,back.a);
         }
         float l=dot(surface,float3(.39,.47,.14));
         float vein=abs(hazeNoise(q*14+noise*.56)-.51);
         float cracks=(1-smoothstep(.012,.061,vein))*smoothstep(.44,.8,noise);
         float pulse=.79+.21*sin(_DuskTime*5.1+noise);
         float trim=skin==9?saturate((c.r-c.b)*1.62):0;
         float ivory=skin==9?smoothstep(.45,.71,c.b)*smoothstep(.52,.82,c.g):0;
         float3 soot=float3(.038,.018,.036)+l*float3(.45,.245,.285);
         soot+=ember*(cracks*.45*pulse+.34*rim+.13*trim);
         soot=lerp(soot,surface*float3(.58,.46,.43),ivory*.87);
         float3 memory=float3(.048,.026,.041)+max(0,l-.045)*float3(1.07,.84,.75);
         memory+=gold*(rim*(.68+.42*noise)+.19*trim+.036*noise);
         float3 color=lerp(soot,memory,saved);
         if(skin==4)color=light*1.5+.32;
         color+=shine*float3(1,.72,.29)*(.68+noise*.38);
         float a=lerp(.957,.86,saved)+.15*rim;
         return float4(color,saturate(a)*visible);
      }
      if(k>=23){
         float opacity=saturate(frac(k)*2.5);
         float2 mistUV=float2(i.world.x+i.world.z*.63,i.world.y)*3.8;
         float mist=hazeNoise(mistUV+float2(0,-_DuskTime*1.35));
         mist+=.42*hazeNoise(mistUV*2.92+float2(_DuskTime*.86,-_DuskTime*2.4));
         if(k>=28){
            float shade=saturate(1-dot(uv,uv));
            clip(shade*opacity-.025);
            return float4(.054,.015,.074,.53*shade*opacity);
         }
         if(k>=27){
            float r=length(uv);
            float peak=4*opacity*(1-opacity);
            float glow=exp(-5*r)+peak*.57*exp(-12*abs(r-.56));
            glow+=exp(-37*min(abs(uv.x),abs(uv.y)))*exp(-3*r);
            clip(glow-.035);
            return float4(lerp(float3(1,.024,.01),float3(1,.77,.32),opacity)+.38*peak,saturate(glow));
         }
         if(k>=26){
            float3 face=cross(ddy(i.world),ddx(i.world));
            float rim=1-saturate(abs(dot(d,face*rsqrt(max(1e-12,dot(face,face))))));
            float a=(.14+.88*rim)*opacity*(.62+mist*.49);
            clip(a-.022);
            return float4(float3(1,.68,.31),a);
         }
         if(k>=25){
            float plume=abs(uv.y+.39*sin(uv.x*12+mist*5-_DuskTime*2));
            float a=(1-smoothstep(.16,.98,plume))*(1-uv.x)*opacity;
            clip(a-.032);
            return float4(float3(.059,.008,.034)+float3(.49,.023,.038)*stroke(plume-.47,.055),a);
         }
         float vapor=1-length(uv)+mist*.68-.31;
         float alpha=saturate(vapor*1.34)*opacity*.74*(1-smoothstep(.72,1,length(uv)));
         clip(alpha-.012);
         return float4(lerp(float3(.064,.029,.063),float3(.77,.42,.19),saturate(mist*1.16-.44)),alpha);
      }
      if(k>=11&&k<22)return float4(warningInk(i.uv,i.world,air,dist),1);
      if(k>2.5&&k<3.5){
        float3 rock=tex2D(_Forest,uv).rgb;
        float rough=tex2D(_Forest,frac(uv*6)*.4+.3).g;
        float l=dot(rock,float3(.299,.587,.114))*(.86+.29*rough);
        float shadow=max(shadeTrail(i.world.xz,_HeroShadow),shadeTrail(i.world.xz,_RootShadow));
        [unroll] for(int j=0;j<6;j++)shadow=max(shadow,shadeTrail(i.world.xz,_CoverShade[j]));
        float sheen=pow(facing,10)*(.55+rough);
        float warm=(.29+.68*sheen)*(1-shadow);
        c=float3(.035,.034,.088)+l*float3(.67,.545,.753);
        c+=float3(.44,.189,.065)*warm*(l+.16+rough*.25);
        c*=1-.45*shadow;
        c=lerp(c,air,smoothstep(9,42,dist)*.46);
      }else if(k>3.5&&k<4.5){
        float3 sky=sunset(d);
        float img=dot(tex2D(_Forest,uv).rgb,float3(.299,.587,.114));
        float mixSky=smoothstep(.88,.987,uv.y)+1-smoothstep(.77,.86,uv.y);
        c=lerp(lerp(float3(.176,.11,.253),air,saturate(img*1.43)),sky,.25+.75*saturate(mixSky));
      }else if(k>4.5&&k<5.5){
        clip(dist-4.5);
        float fog=saturate(.075+dist*.009+.24*saturate(1-i.world.y*.33));
        c=lerp(c*float3(.39,.38,.68)+float3(.042,.025,.085),air,fog);
      }else if(k>5.5&&k<6.5){
        c=sunset(d);
      }else if(k>.5){
        float3 face=cross(ddy(i.world),ddx(i.world));
        float3 n=face*rsqrt(max(.00000000001,dot(face,face)));
        n*=dot(n,d)>0?-1:1;
        float key=saturate(dot(n,sunDir));
        float rim=pow(1-saturate(dot(-d,n)),2.3);
        float amber=key*.71+rim*(.13+.8*key);
        float blue=pow(saturate(dot(n,float3(-.91,.31,-.265))),3);
        c=c*float3(.81,.75,.97)+float3(.03,.021,.057);
        c+=float3(.97,.415,.125)*amber*(.29+c*.75)+float3(.055,.095,.207)*blue;
        if(k>7.5&&k<8.5)c=lerp(c*.78,air,.08+.28*smoothstep(9,26,dist));
        if((k>1.5&&k<2.5)||k>9.5){
            float3 h=i.world-_ShellHit.xyz;
            c+=float3(1,.48,.14)*_ShellHit.w*saturate(1-dot(h,h)*.91);
        }
      }
      if(k>9.55&&k<9.88){
          float radius=length(uv);
          if(k<9.66){
              float beat=.65+.35*sin(_DuskTime*8.);
              c+=float3(.67,.073,.012)*beat*exp(-radius*1.65);
              c+=float3(.34,.04,.01)*stroke(radius-.71,.012);
          }else if(k<9.76){
              float edge=smoothstep(.83,1.03,radius);
              c=lerp(float3(.011,.005,.019),float3(1,.55,.16),edge*edge)+
                step(.65,i.color.r)*float3(.98,.8,.56);
          }else{
              float age=hazeNoise(uv*32.);
              c*=.64+.32*saturate(1.-uv.x*.5)+.095*age;
              c*=1.-.24*stroke(uv.y+.14-abs(uv.x)*.91,.009);
          }
      }
      if(abs(_GunLight.w)>.001 && (k<3.5||k>6.5)){
          float3 v=i.world-_GunLight.xyz;
          float light=saturate(1-dot(v,v)*.49);
          c+=(_GunLight.w<0?float3(.11,1,.44):float3(1,.55,.19))*abs(_GunLight.w)*light*light*.50;
      }
      return float4(c,1);
   }
   fixed4 frag(Varyings i):SV_Target {
      float4 paint=pigment(i);
      float k=i.uv.z;
      float l=dot(paint.rgb,float3(.28,.6,.12));
      // Keep hot metal readable in the darker, smoke-coloured landscape.
      bool landscape=k>2.5&&k<6.5;
      if(landscape){
          float rust=saturate(_PhaseTint);
          float eclipse=saturate(_PhaseTint-1.);
          paint.rgb*=lerp(float3(1,1,1),float3(1.17,.74,.64),rust);
          paint.rgb*=lerp(float3(1,1,1),float3(.52,.63,.92),eclipse);
          l=dot(paint.rgb,float3(.28,.6,.12));
      }
      float saturation=landscape?.59:(k>=11?.84:.74);
      float3 tone=lerp(l.xxx,paint.rgb,saturation);
      float3 shadow=float3(.81,.81,.85);
      float3 warm=float3(1,.941,.82);
      tone*=lerp(shadow,warm,smoothstep(.21,.81,l));
      float light=landscape?.85:(k>=11?.98:.96);
      tone*=light;
      float2 uv=i.pos.xy/_ScreenParams.xy-.5;
      paint.rgb=tone*(1-.29*dot(uv,uv));
      return paint;
   }
   ENDCG
  }
 }
}
