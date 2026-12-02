Shader "Campus/Signal Lamps" {
 SubShader {
  Tags { "Queue"="Geometry+4" "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input { float4 vertex:POSITION; fixed4 tint:COLOR; };
   struct Output { float4 clip:SV_POSITION; fixed4 tint:COLOR; };
   Output vert(Input v) {
     Output o; o.clip=UnityObjectToClipPos(v.vertex);o.tint=v.tint;return o;
   }
   fixed4 frag(Output i):SV_Target { return fixed4(saturate(i.tint.rgb*1.11),1); }
   ENDCG
  }
 }
}
