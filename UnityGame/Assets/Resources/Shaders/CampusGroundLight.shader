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
   float4 _Cast; float4 _CampusShift;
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
           coverage=building(p,float2(-15.47,20.65)+_CampusShift.xy,float2(13.94,5.88),4.65/11.85,29.7);
           coverage=max(coverage,building(p,float2(12.53,25.17)+_CampusShift.xy,float2(14.06,5.88),-.8/11.95,29.7));
           coverage=max(coverage,building(p,float2(-3.76,61.06)+_CampusShift.xy,float2(24.71,4.94),0,16.3));
           coverage=max(coverage,building(p,float2(-3.76,46.06)+_CampusShift.xy,float2(4.71,10.06),0,16.3));
           coverage=max(coverage,building(p,float2(-2.66,33.73)+_CampusShift.xy,float2(2.40,2.28),0,10.35));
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
