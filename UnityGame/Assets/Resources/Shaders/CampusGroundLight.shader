Shader "Campus/Daylight on paving" {
 SubShader {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "CampusLight.cginc"

   struct V { float4 position:SV_POSITION; float2 ground:TEXCOORD0; };
   float4 _Cast;
   float _MainRoof;
   V vert(float4 vertex:POSITION) {
       V o; o.position=UnityObjectToClipPos(vertex); o.ground=vertex.xz; return o;
   }

   // Project an oblique rectangular prism. These are the three pairs of parallel
   // supporting edges of the ground footprint swept through the sun vector.
   float building(float2 groundPos,float2 center,float2 halfSize,float shear,float roof) {
       float2 p=groundPos-center;
       float2 sweep=_Cast.xy*roof;
       p.y-=shear*p.x; sweep.y-=shear*sweep.x;
       p-=sweep*.5;
       float2 edge=abs(p)-(halfSize+abs(sweep)*.5);
       float2 normal=float2(-sweep.y,sweep.x)*rsqrt(max(dot(sweep,sweep),.00001));
       float side=abs(dot(p,normal))-dot(halfSize,abs(normal));
       return 1-smoothstep(-.06,.22,max(max(edge.x,edge.y),side));
   }

   fixed4 frag(V i):SV_Target {
       // The shallow steps in the penumbra match the ground texture at close zoom.
       float2 p=floor(i.ground*9+.5)/9;
       float shore=-8.3+.10*p.x-.45*sin(.13*p.x);
       clip(p.y-shore);
       float coverage=0;
       if (_Cast.z>.001) {
           float mainHeight=min(_MainRoof,_CampusSectionCuts.x);
           float brickHeight=min(4.7,_CampusSectionCuts.y);
           coverage=building(p,float2(-6.575,2.825),float2(5.925,2.5),4.65/11.85,mainHeight);
           coverage=max(coverage,building(p,float2(5.325,4.75),float2(5.975,2.5),-.8/11.95,mainHeight));
           coverage=max(coverage,building(p,float2(-.65,20),float2(10.5,2.1),0,brickHeight));
           coverage=max(coverage,building(p,float2(-.65,14.57),float2(2,3.38),0,brickHeight));
           if(_CampusSectionCuts.z<1.5)
               coverage=max(coverage,building(p-_Cast.xy*2.15,float2(-.65,9.21),float2(1.05,2.1),0,_CampusSectionCuts.z>.5?.54:1.4));
       }
       float shade=coverage*_Cast.z*(.32+_CampusAtmosphere.x*.18);
       // The LED heads project a broad oval over the waterfront paving.
       float dx=min(min(abs(p.x+18),abs(p.x+10)),min(abs(p.x+3),min(abs(p.x-6),abs(p.x-14))));
       float r=length(float2(dx*.83,(p.y+5.33)*1.12));
       float pool=1-smoothstep(.12,2.82,r);
       float inner=1-smoothstep(.04,1.14,r);
       float flakes=frac(dot(floor(p*9+.5),float2(.647,.83)))*.07+.93;
       float wet=step(.68,frac(floor(p.y*14)*.37+floor(p.x*3)*.51))*_CampusAtmosphere.z;
       float warm=(pool*.38+inner*.24+pool*wet*.09)*_CampusLights.x*flakes;
       // Golden streaks reach across the plaza on either side of noon.
       float mosaic=floor((sin(floor(p.x*7)/18+p.y*.92)+sin(p.x*.62-p.y*.27))*3)*.10+.56;
       float daylight=(1-coverage)*saturate(mosaic)*(1-smoothstep(.4,6,abs(p.y+3)))*_CampusAtmosphere.x*.20;
       float alpha=saturate(warm+daylight+shade*(1-warm));
       clip(alpha-.003);
       half3 amber=lerp(half3(.93,.69,.45),half3(1,.95,.77),1-smoothstep(.13,2.30,r));
       half3 pixel=(half3(.18,.22,.35)*shade*(1-warm)+amber*warm+_CampusSunColor.rgb*daylight)/max(alpha,.003);
       return fixed4(pixel,alpha);
   }
   ENDCG
  }
 }
}
