Shader "Campus/Observed Person" {
 Properties { [PerRendererData] _MainTex("Atlas",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Transparent-5" "RenderType"="TransparentCutout" "CanUseSpriteAtlas"="True" }
 UsePass "Campus/Student Pixels/PIXELS"
 // Only the employee the player chose gets a dotted silhouette behind lamps and foliage.
 Pass {
 Cull Off ZTest Greater ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 V vert(A v){ V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o; }
 fixed4 frag(V i):SV_Target {
   fixed4 color=tex2D(_MainTex,i.uv);
   clip(color.a-.45);
   float2 d=_MainTex_TexelSize.xy;
   fixed neighbour=min(min(tex2D(_MainTex,i.uv+float2(d.x,0)).a,tex2D(_MainTex,i.uv-float2(d.x,0)).a),
                       min(tex2D(_MainTex,i.uv+float2(0,d.y)).a,tex2D(_MainTex,i.uv-float2(0,d.y)).a));
   if(neighbour<.45)return fixed4(.98,.82,.39,.94);
   float2 cell=floor(i.uv*_MainTex_TexelSize.zw);
   if(fmod(cell.x+cell.y,3)<1)return fixed4(.32,.43,.45,.72);
   return fixed4(.67,.87,.82,.53);
 }
 ENDCG
 }
 }
}
