Shader "EchoRoom/Faceted" {
 Properties {
    _Player("Masked pilgrim",2D)="white"{}
    _PlayerBack("Pilgrim rear reference",2D)="white"{}
    _Warden("Bell keeper",2D)="white"{}
    _Forest("Ash forest",2D)="white"{}
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _Player,_PlayerBack,_Warden,_Forest;
   float3 _SightTarget;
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
   fixed4 frag(Varyings i):SV_Target {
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
      if(k>0.5&&k<2.5){
        float4 ink=k<1.5?tex2D(_Player,uv):tex2D(_Warden,uv);
        c*=lerp(float3(.19,.145,.15),ink.rgb,ink.a)*1.48;
      }
      if(k>6.5&&k<7.5){
        float4 ink=tex2D(_PlayerBack,uv);
        c*=lerp(float3(.19,.145,.15),ink.rgb,ink.a)*1.48;
      }
      if((k>.5&&k<1.5||k>6.5&&k<7.5)&&i.color.b>i.color.r*1.2)c=c*float3(.42,.95,1.28)+float3(.018,.18,.24);
      if(k>2.5&&k<3.5){
        c*=tex2D(_Forest,uv).rgb;
        c*=.89+.18*tex2D(_Forest,frac(uv*6)*.4+.3).g;
      }
      if(k>3.5&&k<4.5){
        float mixSky=smoothstep(.89,.995,uv.y)+1-smoothstep(.77,.87,uv.y);
        float3 d=normalize(i.world);
        float sun=saturate(dot(d,normalize(float3(.18,.12,1))));
        float3 sky=lerp(float3(.97,.62,.31),float3(.23,.17,.215),saturate(d.y*2.2+.2));
        sky+=float3(.4,.32,.13)*pow(sun,12)+float3(.7,.55,.4)*smoothstep(.9979,.9982,sun);
        c=lerp(tex2D(_Forest,uv).rgb,sky,.24+.76*saturate(mixSky));
      }
      if(k>4.5&&k<5.5){
        float eye=distance(i.world,_WorldSpaceCameraPos);
        clip(eye-5.0);
        float fog=saturate(.16+(length(i.world.xz)-15)*.024+.18*saturate(1-i.world.y*.34));
        c=lerp(c,float3(.78,.425,.25),fog);
      }
      if(k>5.5&&k<6.5){
        float3 d=normalize(i.world);
        float sun=saturate(dot(d,normalize(float3(.18,.12,1))));
        c=lerp(float3(.97,.62,.31),float3(.23,.17,.215),saturate(d.y*2.2+.2));
        c+=float3(.4,.32,.13)*pow(sun,12)+float3(.7,.55,.4)*smoothstep(.9979,.9982,sun);
      }
      return float4(c,1);
   }
   ENDCG
  }
 }
}
