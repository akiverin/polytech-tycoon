Shader "Campus/Amber lantern glass" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct A {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
   struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
   float _CampusNight;
   V vert(A v){V o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
   fixed4 frag(V i):SV_Target {
       float glow=smoothstep(.17,.85,_CampusNight);
       clip(glow-.01);
       float2 tile=floor(i.uv*6);
       float center=1-saturate(length((tile-float2(2.5,2.0))*.27));
       return fixed4(lerp(half3(.98,.65,.27),half3(1,.94,.71),center),glow);
   }
   ENDCG
  }
 }
}
