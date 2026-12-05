Shader "Campus/Pixel Canopy" {
 Properties { _MainTex ("Foliage",2D)="white"{} }
 SubShader { Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True" }
 Pass { Cull Off ZWrite On
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "CampusLight.cginc"
 struct A { float4 anchor:POSITION;float2 uv:TEXCOORD0;float2 offset:TEXCOORD1;fixed4 color:COLOR;};
 struct V { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;fixed4 color:COLOR;};
 sampler2D _MainTex;float _CampusWind;
 V vert(A v){
   V o;float3 right=normalize(UNITY_MATRIX_V[0].xyz);float3 up=float3(0,1,0)/max(.60,UNITY_MATRIX_V[1].y);
   float3 p=mul(unity_ObjectToWorld,v.anchor).xyz;
   // A narrow bend at the outer twigs keeps the painted trunk planted at the same pixel.
   float sway=sin(_Time.y*1.35+p.x*.78+p.z*.23)*.034*_CampusWind*v.uv.y*v.uv.y;
   p+=right*(v.offset.x+sway)+up*v.offset.y;
   o.world=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.uv=v.uv;o.color=v.color;return o;
 }
 fixed4 frag(V i):SV_Target {
   fixed4 c=tex2D(_MainTex,i.uv)*i.color;clip(c.a-.48);
   half3 foliage=CampusGrade(c.rgb,0);
   // Edges of leaf clusters pick up the low, warm sun while trunks stay cool.
   half crown=smoothstep(.31,.77,i.uv.y)*smoothstep(.29,.64,dot(c.rgb,half3(.30,.57,.13)));
   foliage+=half3(.20,.115,.029)*crown*_CampusAtmosphere.x;
   return fixed4(CampusMorningVeil(saturate(foliage),i.world),c.a);
 }
 ENDCG
 }
 }
}
