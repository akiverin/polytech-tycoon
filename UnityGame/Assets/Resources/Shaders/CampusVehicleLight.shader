Shader "Campus/Pixel road lights" {
 SubShader {
  Tags { "Queue"="Transparent-7" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend OneMinusDstColor One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "CampusLight.cginc"

   // Road tangent, x-coordinate at z=0, and longitudinal position of the crossing.
   float4 _RoadAxis;
   struct A { float4 vertex:POSITION; float3 optic:TEXCOORD0; float2 receiver:TEXCOORD1; fixed4 tint:COLOR; };
   struct V { float4 position:SV_POSITION; float3 optic:TEXCOORD0; float receiver:TEXCOORD1;
       float2 world:TEXCOORD2; fixed4 tint:COLOR; };
   V vert(A v) {
       V o; o.position=UnityObjectToClipPos(v.vertex);
       o.optic=v.optic;o.receiver=v.receiver.x;o.tint=v.tint;
       o.world=mul(unity_ObjectToWorld,v.vertex).xz;
       return o;
   }
   float groundPool(float2 pixel,float wet,float grain) {
       float radius=length(pixel);
       float broad=1-smoothstep(.22,1.,radius);
       float center=1-smoothstep(.02,.56,radius);
       return (broad*.35+center*.15+broad*wet*.10)*(.86+.14*grain);
   }
   fixed4 frag(V i):SV_Target {
       float2 pixel=floor(i.optic.xy*float2(29,35)+.5)/float2(29,35);
       float mode=i.optic.z, wet=_CampusAtmosphere.z;
       float power=mode>3.5 && mode<5.5?_CampusLights.x:max(_CampusLights.x,wet*.30);
       clip(power-.006);
       float2 p=floor(i.world*21);
       float grain=frac(dot(p,float2(.374,.713)));
       float strength;
       if (i.receiver>.5) {
           float2 fromDatum=i.world-float2(_RoadAxis.z,0);
           float lane=dot(fromDatum,float2(_RoadAxis.y,-_RoadAxis.x));
           float along=dot(fromDatum,_RoadAxis.xy);
           float crossing=step(abs(along-_RoadAxis.w),.786);
           clip(.25-abs(crossing-(i.receiver-1)));
           float edge=1-smoothstep(4.29,4.74,abs(lane));
           if (mode>3.5) {
               strength=groundPool(pixel,wet,grain);
           } else {
               float distance=pixel.y;
               float body=1-smoothstep(.53,1,abs(pixel.x));
               float cutoff=1-smoothstep(.50,1,distance);
               float core=(1-smoothstep(.09,.84,abs(pixel.x)))*(1-smoothstep(.03,.61,distance));
               float bands=step(.73,frac(dot(p,float2(.016,.257))));
               strength=(body*cutoff*.42+core*.27+wet*bands*body*cutoff*.14)*(.82+.18*grain);
               if (mode>1.5) strength*=.44;
           }
           strength*=edge;
       } else if (mode>3.5 && mode<4.5) {
           strength=groundPool(pixel,wet,grain);
       } else if (mode>5.5) {
           strength=(1-smoothstep(.17,1,abs(pixel.x)))*(1-pixel.y)*(.028+wet*.19);
       } else {
           float rim=max(abs(pixel.x),abs(pixel.y));
           if (mode>4.5) strength=1-smoothstep(.63,1,rim);
           else if (mode>2.5) strength=(1-smoothstep(.16,1,length(pixel)))*(.20+wet*.16);
           else strength=(1-smoothstep(.64,1,rim))*(.67+.33*(1-smoothstep(.12,.75,rim)));
       }
       strength*=power*i.tint.a;
       clip(strength-.004);
       return fixed4(i.tint.rgb*strength,0);
   }
   ENDCG
  }
 }
}
