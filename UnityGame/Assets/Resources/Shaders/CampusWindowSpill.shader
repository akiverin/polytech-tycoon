Shader "Campus/Pixel window spill" {
 SubShader {
  Tags { "Queue"="Transparent-8" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend OneMinusDstColor One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "CampusLight.cginc"

   struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; float3 window:TEXCOORD1; };
   struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 window:TEXCOORD1; float2 ground:TEXCOORD2; };
   V vert(A v) {
       V o; o.position=UnityObjectToClipPos(v.vertex);
       o.uv=v.uv;o.window=v.window;o.ground=v.vertex.xz;return o;
   }
   fixed4 frag(V i):SV_Target {
       float depth=floor(i.uv.y*26)/26;
       float across=floor(i.uv.x*18+.5)/18;
       float body=1-smoothstep(.57,1,abs(across));
       float shape=1-smoothstep(.11,.99,depth);
       float grain=frac(dot(floor(i.ground*13),float2(.37,.73)));
       float kind=i.window.z;
       float strength;
       half3 amber;
       if (kind>2.5 && kind<3.5) {
           // Thin downward volumetric wedges, more apparent in rain than in clear air.
           strength=_CampusLights.x*(.022+.067*_CampusAtmosphere.z)*body*(.30+.7*shape);
           amber=half3(1,.82,.59);
       } else if (kind>1.5 && kind<2.5) {
           strength=.34*(1-_CampusLights.y*.70)*_CampusAtmosphere.y*body*shape;
           amber=half3(1,.76,.49);
       } else {
           float seed=i.window.x;
           if(kind<3.5){
               float right=step(-.65,i.window.x);
               float u=lerp((i.window.x+12.5)/11.85,(i.window.x+.65)/11.95,right);
               seed=CampusRibbonSeed(u,right*2,312,i.window.y);
           }
           float air=step(.5,kind)*(1-step(1.5,kind))+step(4.5,kind);
           float gain=lerp(.46,.065+_CampusAtmosphere.z*.09,air);
           float frame=lerp(.82,1,smoothstep(.025,.12,abs(across)));
           strength=gain*body*shape*frame*CampusCircuitPower(seed)*_CampusAtmosphere.y;
           amber=CampusCircuitHue(seed);
       }
       strength*=.87+.13*grain;
       clip(strength-.003);
       return fixed4(amber*strength,0);
   }
   ENDCG
  }
 }
}
