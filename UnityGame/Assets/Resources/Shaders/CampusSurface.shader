Shader "Campus/Pixel Surface" {
 Properties { [HideInInspector] _CampusPhotoMetal("Photographic campus fittings",Float)=0 [HideInInspector] _CampusSurfacePrint("Pigment masks",2D)="gray"{}  [HideInInspector] _CampusGroundPaths("Ground material mask",2D)="black"{} [HideInInspector] _CampusRoadApron("Street apron", Float)=0  _CampusRoofSign ("Roof sign",Float)=0 _CampusStorey ("Floor pitch",Float)=1.09 _CampusFacade("Window bands", Float)=0  [HideInInspector] _CampusCircuitTile("Circuit atlas tile", Float)=0  _MainTex ("Surface",2D)="white"{} [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source blend",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend",Float)=0 _Write ("Depth write",Float)=1 }
 SubShader { Tags { "RenderType"="Opaque" }
   Pass { Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_local __ CAMPUS_PAVING
    #pragma multi_compile_local __ CAMPUS_TERRAIN_PATHS
    #include "UnityCG.cginc"
    #include "CampusLight.cginc"
    #include "CampusFinish.cginc"
    struct A {float4 pos:POSITION;float3 uv:TEXCOORD0;fixed4 color:COLOR;};
    struct V {float4 pos:SV_POSITION;float3 uv:TEXCOORD0;fixed4 color:COLOR;float3 world:TEXCOORD1;};
    sampler2D _MainTex, _CampusSurfacePrint; float4 _MainTex_TexelSize; float _CampusFacade, _CampusCircuitTile, _CampusRoofSign, _CampusStorey;
    sampler2D _CampusGroundPaths;
    float4 _CampusPathMap;
    float _CampusRoadApron, _CampusExtraParking, _CampusPhotoMetal;
    float4 _CampusExtraParkingBounds;
    half GroundGrain(float2 id) {
      float3 h=frac(float3(id.xyx)*float3(.1031,.1027,.1099));
      h+=dot(h,h.yzx+19.19);
      return frac((h.x+h.y)*h.z);
    }
    half3 WornDrive(float2 position) {
      float2 p=floor(position*18)/18;
      half grain=GroundGrain(p*18);
      half weathering=.5+.5*sin(p.x*1.12+p.y*.83+sin(p.y*.51-p.x*.76)*1.8);
      half3 tar=lerp(half3(.356,.366,.363),half3(.433,.434,.412),weathering*.60+grain*.36);
      half aggregate=GroundGrain(floor(p*9)+7.3);
      return tar+.035*step(.91,aggregate)*grain-.023*step(grain,.08);
    }
    half3 GroundMaterials(half3 lawn,float2 position,out half pavement) {
      float2 texel=(position-_CampusPathMap.xy)*_CampusPathMap.z;
      half4 mask=tex2D(_CampusGroundPaths,texel);
      clip(.5-mask.r);
      if(all(abs(position-_CampusExtraParkingBounds.xy)<_CampusExtraParkingBounds.zw))
        mask.b*=_CampusExtraParking;
      half grit=GroundGrain(floor(position*18));
      half field=GroundGrain(floor(position*3.4)+7);
      half clump=lerp(.24,-.26,grit);
      half4 cover=smoothstep(.15,.80,mask+clump*mask*(1-mask)*3.2);
      pavement=max(cover.g,.37*cover.b);
      half3 gravel=lerp(half3(.48,.447,.383),half3(.61,.568,.491),grit*.44+field*.21);
      gravel+=step(.94,grit)*.047-step(grit,.06)*.033;
      half3 sand=lerp(half3(.505,.444,.293),half3(.702,.619,.425),grit*.61+field*.25);
      half3 color=lerp(lawn,sand,cover.a*.86);
      color=lerp(color,gravel,cover.b*.98);
      half edge=smoothstep(.04,.44,mask.g)*(1-smoothstep(.55,.88,mask.g));
      half3 dust=lerp(half3(.43,.410,.345),half3(.53,.504,.422),grit*.55+field*.25);
      color=lerp(color,dust,edge*(.55+.27*field));
      return lerp(color,WornDrive(position),cover.g);
    }
    V vert(A v){
      V o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;
      // The single coloured photo-model batch has no authored image UVs. Fixed
      // oblique axes keep bolts, coping and casings patterned on every elevation.
      if(_CampusPhotoMetal>.5)
        o.uv=float3(dot(v.pos.xyz,float3(.63,0,.49)),dot(v.pos.xyz,float3(0,.84,.38)),1);
      o.world=mul(unity_ObjectToWorld,v.pos).xyz;return o;
    }
#if defined(CAMPUS_PAVING) || defined(CAMPUS_TERRAIN_PATHS)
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
    fixed4 frag(V i):SV_Target {fixed4 c=i.color;
      if(i.uv.z>.5) c.rgb*=CampusFinishTone(tex2D(_CampusSurfacePrint,i.uv.xy),i.uv.z);
      else c*=tex2D(_MainTex,i.uv.xy);
      #ifdef CAMPUS_TERRAIN_PATHS
      half paved;
      c.rgb=GroundMaterials(c.rgb,i.world.xz,paved);
      #endif
      if(_CampusRoadApron>.5)c.rgb=lerp(c.rgb,WornDrive(i.world.xz),i.color.a);
      half3 shaded=CampusGrade(c.rgb,0);
      if(_CampusRoofSign>.5) return fixed4(lerp(shaded,half3(1,1,1),smoothstep(.57,.84,_CampusNight)),c.a);
      if(_CampusFacade>4.5){
        float seed=i.color.a;
        half power=CampusCircuitPower(seed)*_CampusAtmosphere.y;
        half sky=smoothstep(.12,.92,i.uv.y);
        half streak=1-smoothstep(.04,.16,abs(frac(i.uv.x*.52+i.uv.y*.19+seed*3)-.48));
        half3 outside=CampusGrade(c.rgb*lerp(.85,1.10,sky)
                                    +half3(.065,.092,.10)*(sky*.55+streak),0);
        shaded=lerp(outside,CampusLampFace(seed,1-i.uv.y,i.uv.x),power);
        c.a=1;
      }
      else if(_CampusFacade>3.5){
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
        // Glass coverage is painted per pixel; frames and the high ground-floor wall stay opaque.
        float row=(1-saturate(i.uv.y))*284;
        float band=clamp(floor(row/34),0,7);
        float down=band>6.5?(row-247)/11:(row-8-band*34)/22;
        float2 circuit=CampusRibbonCircuit(i.uv.x,_CampusCircuitTile,_MainTex_TexelSize.z,band);
        half power=CampusCircuitPower(circuit.x)*_CampusAtmosphere.y;
        half3 lamp=CampusLampFace(circuit.x,down,circuit.y);
        // Preserve the reflection in a lit pane. In an empty office only the sky is visible.
        half reflection=saturate((c.g-.36)*3);
        half3 sunset=half3(.20,.091,.032)*_CampusAtmosphere.x*(1-_CampusWeather.x*.7);
        half3 outside=shaded+sunset*reflection;
        half3 glass=lerp(outside,lamp+half3(.023,.037,.051)*(reflection-.45),power);
        // Amber catching the reveals, without flooding the opaque spandrel between floors.
        half falloff=1-smoothstep(0,.27,max(-down,down-1));
        half3 reveal=shaded+CampusCircuitHue(circuit.x)*power*falloff*.105;
        shaded=lerp(reveal,glass,c.a);
        c.a=1;
      }
      #ifdef CAMPUS_PAVING
      shaded=WetPavement(shaded,i.world.xz);
      #elif defined(CAMPUS_TERRAIN_PATHS)
      if(paved>.01)shaded=lerp(shaded,WetPavement(shaded,i.world.xz),paved);
      #endif
      return fixed4(CampusMorningVeil(shaded,i.world),c.a);}
    ENDCG
   }
 }
}
