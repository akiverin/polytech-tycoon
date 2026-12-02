Shader "Campus/Pixel window spill" {
 SubShader {
  Tags { "Queue"="Transparent-8" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend OneMinusDstColor One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "CampusLight.cginc"

   struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; float3 window:TEXCOORD1; };
   struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 window:TEXCOORD1; float2 ground:TEXCOORD2; };
   V vert(A v) {
       V o; o.position=UnityObjectToClipPos(v.vertex);
       o.uv=v.uv;o.window=v.window;o.ground=v.vertex.xz;return o;
   }
   fixed4 frag(V i):SV_Target {
       float depth=floor(i.uv.y*26)/26;
       float across=(floor(i.uv.x*18+.5)/18);
       float body=1-smoothstep(.72,1,abs(across));
       float floorIndex=floor(i.window.y/1.15);
       float lobby=step(1.5,i.window.z);
       float light=lerp(CampusWindowPower(i.window.x,floorIndex),1,lobby);
       float ambient=light*_CampusAtmosphere.y;
       float frame=lerp(.82,1,smoothstep(.025,.12,abs(across)));
       float atmospheric=saturate(i.window.z)*(1-lobby);
       float gain=lerp(lerp(.70,.40,lobby),.15+_CampusAtmosphere.z*.11,atmospheric);
       float end=1-smoothstep(.10,.99,depth);
       float grain=frac(dot(floor(i.ground*13),float2(.37,.73)));
       float strength=gain*body*end*frame*ambient*(.87+.13*grain);
       clip(strength-.003);
       half3 amber=lerp(CampusWindowHue(i.window.x,floorIndex),half3(1,.73,.45),lobby);
       return fixed4(amber*strength,0);
   }
   ENDCG
  }
 }
}
