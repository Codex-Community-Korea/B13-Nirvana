Shader "echoes/MoonType" {
 Properties { _MainTex("Paper",2D)="white"{} }
 SubShader {
  Pass {
   ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Vertex { float4 p:POSITION; float2 uv:TEXCOORD0; float4 ink:COLOR; };
   struct Interpolator { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 ink:COLOR; };
   sampler2D _MainTex;
   float _Letter;
   Interpolator vert(Vertex v){
    Interpolator o; o.p=UnityObjectToClipPos(v.p);o.uv=v.uv;o.ink=v.ink;return o;
   }
   fixed4 frag(Interpolator i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);
    return float4(lerp(c.rgb,1.0,_Letter),c.a)*i.ink;
   }
   ENDCG
  }
 }
}
