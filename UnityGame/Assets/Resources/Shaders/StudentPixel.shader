Shader "Campus/Student Pixels" {
 Properties { [PerRendererData] _MainTex("Atlas",2D)="white"{} }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "CanUseSpriteAtlas"="True" }
 Pass {
 Name "PIXELS"
 Cull Off ZWrite On
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "CampusLight.cginc"
 float _CampusInside;
 struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 sampler2D _MainTex;
 V vert(A v){ V o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
 fixed4 frag(V i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv)*i.color;clip(c.a-.43);return fixed4(CampusGrade(c.rgb,max(.33,_CampusInside)),1);}
 ENDCG
 }
 }
}
