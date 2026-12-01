Shader "Campus/Daylight on paving" {
 SubShader {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"

   struct V { float4 position:SV_POSITION; float2 ground:TEXCOORD0; };
   float4 _Cast;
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
           coverage=building(p,float2(-6.575,2.825),float2(5.925,2.5),4.65/11.85,9.6);
           coverage=max(coverage,building(p,float2(5.325,4.75),float2(5.975,2.5),-.8/11.95,9.6));
           coverage=max(coverage,building(p,float2(-1.6,20),float2(10.5,2.1),0,4.7));
           coverage=max(coverage,building(p,float2(-1.6,13.65),float2(2,4.3),0,4.7));
           coverage=max(coverage,building(p,float2(-1.6,8.65),float2(1.05,1.05),0,1.69));
       }
       float shade=coverage*_Cast.z*.39;
       // The five promenade lanterns share one strip. The inner amber core is
       // smaller than the surrounding light, as with a warm bulb in frosted glass.
       float dx=min(min(abs(p.x+18),abs(p.x+10)),min(abs(p.x+3),min(abs(p.x-6),abs(p.x-14))));
       float r=length(float2(dx,p.y+5.8));
       float warm=(1-smoothstep(.22,2.30,r))*(1-smoothstep(.15,.83,_Cast.z))*.42;
       float alpha=warm+shade*(1-warm);
       clip(alpha-.003);
       half3 amber=lerp(half3(.94,.53,.19),half3(1,.83,.48),1-smoothstep(.10,1.75,r));
       half3 pixel=(half3(.12,.19,.24)*shade*(1-warm)+amber*warm)/max(alpha,.003);
       return fixed4(pixel,alpha);
   }
   ENDCG
  }
 }
}
