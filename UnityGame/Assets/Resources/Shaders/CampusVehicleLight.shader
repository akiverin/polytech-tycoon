Shader "Campus/Pixel vehicle lights" {
 SubShader {
  Tags { "Queue"="Transparent-7" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend OneMinusDstColor One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "CampusLight.cginc"

   struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 part:TEXCOORD1; fixed4 tint:COLOR; };
   struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float part:TEXCOORD1; fixed4 tint:COLOR; };
   V vert(A v) {
       V o; o.position=UnityObjectToClipPos(v.vertex);
       o.uv=v.uv;o.part=v.part.x;o.tint=v.tint;return o;
   }
   fixed4 frag(V i):SV_Target {
       float2 pixel=floor(i.uv*float2(28,37)+.5)/float2(28,37);
       float spread=1-smoothstep(.57,1,abs(pixel.x));
       float range=1-smoothstep(.08,1,pixel.y);
       float core=spread*range*(.50+.32*spread);
       float reflection=step(.73,frac(pixel.y*7+pixel.x*1.7))*range*spread;
       float lens=step(.5,i.part);
       float rim=max(abs(pixel.x),abs(pixel.y));
       float bulb=lerp(.49,.99,1-smoothstep(.32,.89,rim));
       float lamp=lerp(core*(.67+_CampusAtmosphere.z*.15)+reflection*_CampusAtmosphere.z*.18,bulb,lens);
       float fade=max(_CampusAtmosphere.y,_CampusAtmosphere.z*.25);
       float strength=lamp*fade*i.tint.a;
       clip(strength-.004);
       return fixed4(i.tint.rgb*strength,0);
   }
   ENDCG
  }
 }
}
