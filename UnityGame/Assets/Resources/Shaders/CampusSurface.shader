Shader "Campus/Pixel Surface" {
 Properties { _CampusFacade("Window bands", Float)=0  [HideInInspector] _CampusCircuitTile("Circuit atlas tile", Float)=0  _MainTex ("Surface",2D)="white"{} [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source blend",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend",Float)=0 _Write ("Depth write",Float)=1 }
 SubShader { Tags { "RenderType"="Opaque" }
   Pass { Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #include "CampusLight.cginc"
    struct A {float4 pos:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
    struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float3 world:TEXCOORD1;};
    sampler2D _MainTex; float4 _MainTex_TexelSize; float _CampusFacade, _CampusCircuitTile;
    V vert(A v){
      V o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;
      o.world=mul(unity_ObjectToWorld,v.pos).xyz;return o;
    }
    fixed4 frag(V i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv)*i.color;
      half3 shaded=CampusGrade(c.rgb,0);
      if(_CampusFacade>3.5){
        float seed=i.color.a;
        half source=CampusCircuitPower(seed)*_CampusAtmosphere.y;
        half details=.58+dot(c.rgb,half3(.22,.62,.16))*.52;
        shaded=lerp(shaded,saturate(CampusCircuitHue(seed)*details+half3(.08,.063,.034)),source);
      }
      else if(_CampusFacade>2.5){
        half3 hot=lerp(half3(1,.80,.52),half3(1,.97,.81),c.r);
        shaded=lerp(shaded,hot,_CampusLights.x*.98);
      }
      else if(_CampusFacade>1.5){
        float wall=step(.49,abs(frac(i.world.z*.25)-.5));
        float room=floor(i.world.y/1.09);
        float bay=i.world.x+wall*i.world.z*.43;
        half source=CampusWindowPower(bay,room+1.0)*_CampusAtmosphere.y;
        half glass=saturate((c.b+c.g-c.r*1.77)*3.1+.08);
        half3 hot=lerp(half3(1,.70,.39),half3(.98,.89,.64),frac(floor(bay*.7)*.618+room*.173));
        half details=.58+dot(c.rgb,half3(.22,.62,.16))*.52;
        shaded=lerp(shaded,saturate(hot*details+half3(.08,.063,.034)),glass*source*.98);
      }
      else if(_CampusFacade>.5){
        float y=floor((1-i.uv.y)*_MainTex_TexelSize.w);
        float pane=fmod(y-24+330,33);
        float band=clamp(floor((y-24)/33),0,7);
        float seed=CampusRibbonSeed(i.uv.x,_CampusCircuitTile,_MainTex_TexelSize.z,band);
        half source=CampusCircuitPower(seed)*_CampusAtmosphere.y;
        half glass=saturate((c.b-c.r-.04)*9)*step(24,y)*step(1,pane)*step(pane,22);
        half3 hot=CampusCircuitHue(seed);
        half detail=.57+dot(c.rgb,half3(.24,.56,.20))*.46+(1-step(5,pane))*.11;
        // Keep the drawn mullions and shutters inside a bright room readable.
        shaded=lerp(shaded,saturate(hot*detail+half3(.09,.077,.05)),glass*source);
        half bounced=step(23,pane)*step(pane,27)*(1-saturate((pane-23)*.2));
        shaded+=hot*source*bounced*.17;
        shaded+=_CampusSunColor.rgb*_CampusAtmosphere.x*glass*(1-step(5,pane))*.09;
      }
      return fixed4(shaded,c.a);}
    ENDCG
   }
 }
}
