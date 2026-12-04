Shader "Campus/Student Pixels" {
 Properties { [PerRendererData] _MainTex("Atlas",2D)="white"{} [HideInInspector] _CampusInterior("Indoor lighting",Float)=0 }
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
 float _CampusInterior;
 struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; fixed4 color:COLOR; };
 sampler2D _MainTex;
 V vert(A v){ V o; o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
 fixed4 frag(V i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv)*i.color;clip(c.a-.43);half3 ink=CampusGrade(c.rgb,max(.33,_CampusInterior));return fixed4(_CampusInterior>.5?ink:CampusMorningVeil(ink,i.world),1);}
 ENDCG
 }
 }
}
