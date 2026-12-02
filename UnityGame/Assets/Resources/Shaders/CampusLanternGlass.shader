Shader "Campus/Pixel park lantern" {
 Properties { _MainTex ("Painted lantern",2D)="white"{} }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "CampusLight.cginc"
   struct Input { float4 anchor : POSITION; float2 uv : TEXCOORD0; float2 offset : TEXCOORD1; };
   struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
   sampler2D _MainTex;
   Output vert(Input v) {
       Output o;
       float3 foot=mul(unity_ObjectToWorld,v.anchor).xyz;
       float3 right=normalize(UNITY_MATRIX_V[0].xyz);
       foot+=v.offset.x*right+float3(0,v.offset.y,0);
       o.position=mul(UNITY_MATRIX_VP,float4(foot,1));o.uv=v.uv;return o;
   }
   fixed4 frag(Output i) : SV_Target {
       fixed4 pixel=tex2D(_MainTex,i.uv);
       clip(pixel.a-.5);
       half3 painted=CampusGrade(pixel.rgb,0);
       // The bright panes glow after dusk; the iron stays dark against them.
       half glass=step(.68,i.uv.y)*step(.60,pixel.r)*saturate((pixel.r-pixel.b)*2.8);
       return fixed4(lerp(painted,saturate(pixel.rgb*1.14+half3(.09,.06,.02)),glass*_CampusNight),1);
   }
   ENDCG
  }
 }
}
