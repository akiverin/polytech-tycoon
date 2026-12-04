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
   // Keep the tree on the street and let the exposed rooms read through its crown.
   float3 view=-UNITY_MATRIX_V[2].xyz;
   bool activeMain=_CampusSectionCuts.x<10.1;
   float cut=activeMain?_CampusSectionCuts.x:_CampusSectionCuts.y;
   if((activeMain || cut<4.2) && i.world.y>cut+.35){
     float2 onDeck=i.world.xz+view.xz*((cut+.35-i.world.y)/view.y);
     float x=onDeck.x+.65;
     bool overlaps=activeMain
       ? onDeck.x>-12.5 && onDeck.x<11.3 && abs(onDeck.y-5.15-x*(x<0?4.65/11.85:-.8/11.95))<2.5
       : (abs(x)<10.5 && abs(onDeck.y-20)<2.1) || (abs(x)<2 && onDeck.y>11.19 && onDeck.y<17.90);
     if(overlaps){
       float2 pixel=floor(i.pos.xy);
       clip(frac(dot(pixel,float2(.7548777,.5698403)))-.73);
     }
   }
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
