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
           coverage=building(p,float2(-6.575,2.825),float2(5.925,2.5),4.65/11.85,_MainRoof);
           coverage=max(coverage,building(p,float2(5.325,4.75),float2(5.975,2.5),-.8/11.95,_MainRoof));
           coverage=max(coverage,building(p,float2(-.65,20),float2(10.5,2.1),0,4.7));
           coverage=max(coverage,building(p,float2(-.65,14.57),float2(2,3.38),0,4.7));
           coverage=max(coverage,building(p-_Cast.xy*2.15,float2(-.65,9.21),float2(1.05,2.1),0,1.4));
       }
       float shade=coverage*_Cast.z*(.32+_CampusAtmosphere.x*.18);
       // The five promenade lanterns share one strip. The inner amber core is
       // smaller than the surrounding light, as with a warm bulb in frosted glass.
       float dx=min(min(abs(p.x+18),abs(p.x+10)),min(abs(p.x+3),min(abs(p.x-6),abs(p.x-14))));
       float r=length(float2(dx,p.y+5.8));
       float lantern=1-smoothstep(0,2.65,r);
       float core=1-smoothstep(.32,.89,r);
       float warm=(lantern*.47+core*.13)*_CampusAtmosphere.y;
       // Broad dappled sun along the riverside path; painted shapes stay sharp.
       float mosaic=floor((sin(floor(p.x*7)/18+p.y*.92)+sin(p.x*.62-p.y*.27))*3)*.10+.56;
       float daylight=(1-coverage)*saturate(mosaic)*(1-smoothstep(.4,6,abs(p.y+3)))*_CampusAtmosphere.x*.25;
       float alpha=warm+daylight+shade*(1-warm);
       clip(alpha-.003);
       half3 amber=lerp(half3(.94,.53,.19),half3(1,.83,.48),1-smoothstep(.10,1.75,r));
       half3 pixel=(half3(.18,.22,.35)*shade*(1-warm)+amber*warm+half3(1,.83,.47)*daylight)/max(alpha,.003);
       return fixed4(pixel,alpha);
   }
   ENDCG
  }
 }
}
