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
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; fixed4 color:COLOR; };
 sampler2D _MainTex;
 V vert(A v){ V o; o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
 fixed4 frag(V i):SV_Target {
     fixed4 c=tex2D(_MainTex,i.uv);
     clip(c.a-.43);
     float checker=frac(dot(floor(i.pos.xy),float2(.5,.5)));
     clip(i.color.a-(checker+.25));
     half3 ink=CampusGrade(c.rgb*i.color.rgb,max(.33,_CampusInside));
     return fixed4(_CampusInside>.5?ink:CampusMorningVeil(ink,i.world),1);
 }

 ENDCG
 }
 }
}
