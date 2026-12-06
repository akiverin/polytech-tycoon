Shader "Campus/Pixel Surface" {
 Properties { [HideInInspector] _CampusGroundPaths("Ground material mask",2D)="black"{} [HideInInspector] _CampusRoadApron("Street apron", Float)=0  _CampusRoofSign ("Roof sign",Float)=0 _CampusStorey ("Floor pitch",Float)=1.09 _CampusFacade("Window bands", Float)=0  [HideInInspector] _CampusCircuitTile("Circuit atlas tile", Float)=0  _MainTex ("Surface",2D)="white"{} [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source blend",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend",Float)=0 _Write ("Depth write",Float)=1 }
 SubShader { Tags { "RenderType"="Opaque" }
   Pass { Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_local __ CAMPUS_PAVING
    #pragma multi_compile_local __ CAMPUS_TERRAIN_PATHS
    #include "UnityCG.cginc"
    #include "CampusLight.cginc"
    struct A {float4 pos:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
    struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float3 world:TEXCOORD1;};
    sampler2D _MainTex; float4 _MainTex_TexelSize; float _CampusFacade, _CampusCircuitTile, _CampusRoofSign, _CampusStorey;
    sampler2D _CampusGroundPaths;
    float4 _CampusPathMap;
    float _CampusRoadApron, _CampusExtraParking;
    float4 _CampusExtraParkingBounds;
    half GroundGrain(float2 id) {
      float3 h=frac(float3(id.xyx)*float3(.1031,.1027,.1099));
      h+=dot(h,h.yzx+19.19);
      return frac((h.x+h.y)*h.z);
    }
    half3 WornDrive(float2 position) {
      half cobble=GroundGrain(floor(position*13));
      half freckles=GroundGrain(floor(position*26)+13.8);
      half oldTar=GroundGrain(floor(position*2.7)+37.0);
      half3 asphalt=lerp(half3(.368,.381,.365),half3(.49,.488,.445),oldTar*.52+cobble*.39);
      asphalt+=step(.958,freckles)*half3(.034,.028,.019)-step(freckles,.035)*.019;
      return asphalt;
    }
    half3 GroundMaterials(half3 lawn,float2 position) {
      float2 texel=(position-_CampusPathMap.xy)*_CampusPathMap.z;
      half4 mask=tex2D(_CampusGroundPaths,texel);
      clip(.5-mask.r);
      if(all(abs(position-_CampusExtraParkingBounds.xy)<_CampusExtraParkingBounds.zw))
        mask.b*=_CampusExtraParking;
      half grit=GroundGrain(floor(position*18));
      half field=GroundGrain(floor(position*3.4)+7);
      half clump=lerp(.24,-.26,grit);
      half4 cover=smoothstep(.15,.80,mask+clump*mask*(1-mask)*3.2);
      half3 gravel=lerp(half3(.43,.424,.37),half3(.57,.542,.461),grit*.70+field*.19);
      half3 sand=lerp(half3(.505,.444,.293),half3(.702,.619,.425),grit*.61+field*.25);
      half3 color=lerp(lawn,sand,cover.a*.86);
      color=lerp(color,gravel,cover.b*.98);
      half edge=smoothstep(.04,.44,mask.g)*(1-smoothstep(.55,.88,mask.g));
      half3 dust=lerp(half3(.43,.410,.345),half3(.53,.504,.422),grit*.55+field*.25);
      color=lerp(color,dust,edge*.58);
      return lerp(color,WornDrive(position),cover.g);
    }
    V vert(A v){
      V o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;
      o.world=mul(unity_ObjectToWorld,v.pos).xyz;return o;
    }
    #ifdef CAMPUS_PAVING
    float BasinSeed(float2 cell){
      float3 h=frac(float3(cell.xyx)*float3(.1031,.1027,.1099));
      h+=dot(h,h.yzx+27.19);return frac((h.x+h.y)*h.z);
    }
    half3 WetPavement(half3 ink,float2 ground){
      float wet=_CampusWeather.y;
      if(wet<.003)return ink;
      float2 p=floor(ground*19)/19;
      float2 cell=p/float2(3.2,2.4);
      float seed=BasinSeed(floor(cell));
      float2 q=frac(cell)-float2(.42+seed*.16,.39+frac(seed*7.7)*.22);
      float radius=(.32+.25*seed)*(.45+wet*.55);
      q.y+=.084*sin(q.x*9+seed*3.4);
      float edge=length(q*float2(1.02+seed*.39,1.63+frac(seed*8.6)*.92));
      edge+=.052*sin(p.x*4.3+p.y*2)+.053*sin(p.y*5.2-seed*7);
      float pool=(1-smoothstep(radius-.024,radius+.022,edge))*smoothstep(.41,.70,seed)*wet;
      float reflection=.5+.5*sin(p.y*6.2+seed*3.1+sin(p.x*1.8)*.6);
      float rim=1-smoothstep(.008,.045,abs(edge-radius));
      float splashAge=frac(_Time.y*.86+seed*8);
      float rippleRadius=length(q*float2(1.22,1.6));
      float ripple=(1-smoothstep(.009,.029,abs(rippleRadius-splashAge*.33)))*(1-splashAge)*_CampusWeather.x;
      half3 sky=lerp(half3(.36,.52,.57),half3(.17,.28,.39),_CampusNight);
      sky+=half3(.17,.12,.068)*_CampusLights.x*step(.79,reflection);
      sky+=half3(.18,.23,.27)*(reflection*.26+rim*.30+ripple*.80+_CampusWeather.w*.60);
      return lerp(ink*(1-wet*.074),sky,pool*(.42+.30*reflection));
    }
    #endif
    fixed4 frag(V i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv)*i.color;
      #ifdef CAMPUS_TERRAIN_PATHS
      c.rgb=GroundMaterials(c.rgb,i.world.xz);
      #endif
      if(_CampusRoadApron>.5)c.rgb=lerp(c.rgb,WornDrive(i.world.xz),i.color.a);
      half3 shaded=CampusGrade(c.rgb,0);
      if(_CampusRoofSign>.5) return fixed4(lerp(shaded,half3(1,1,1),smoothstep(.57,.84,_CampusNight)),c.a);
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
        float room=floor(i.world.y/_CampusStorey);
        float bay=(i.world.x+wall*i.world.z*.43)*(1.09/_CampusStorey);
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
      #ifdef CAMPUS_PAVING
      shaded=WetPavement(shaded,i.world.xz);
      #endif
      return fixed4(CampusMorningVeil(shaded,i.world),c.a);}
    ENDCG
   }
 }
}
