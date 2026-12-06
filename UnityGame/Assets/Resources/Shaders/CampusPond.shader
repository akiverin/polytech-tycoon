Shader "Campus/Painted pond" {
 Properties { _MainTex ("Watercolour pixels", 2D) = "white" {} }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass {
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #include "CampusLight.cginc"

    struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
    struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 ground:TEXCOORD1; };
    sampler2D _MainTex;
    float _CampusWind, _CampusModelEast, _CampusModelScale;

    Output vert(Input v) {
        Output o; o.position=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
        o.ground=v.vertex.xz;return o;
    }

    float Speckle(float2 grid)
    {
        float3 p=frac(float3(grid.xyx)*float3(.1031,.1027,.1099));
        p+=dot(p,p.yzx+23.17);
        return frac((p.x+p.y)*p.z);
    }

    fixed4 frag(Output i) : SV_Target {
        float2 p=floor(i.ground*15)/15;
        float clock=floor(_Time.y*6)/6*_CampusWind;
        float row=floor(i.uv.y*34);
        float phase=clock*.83+row*2.7;
        float shift=floor(sin(phase)*2+sin(phase*.56+row)*(.6+_CampusWind));
        half3 water=tex2D(_MainTex,i.uv+float2(shift/256,0)).rgb;
        float shore=8.3-.1*p.x+.45*sin(.13*p.x);
        float waterDistance=max(0,-p.y-shore);
        float depth=saturate(waterDistance/20);
        half3 pigment=lerp(half3(.33,.56,.52),half3(.21,.41,.49),depth);
        float drift=sin(p.x*.51+p.y*.70+clock*.61);
        float weave=sin(2.46*p.y+.51*p.x+clock*.76+drift*.64);
        float grain=Speckle(floor(float2((p.x+drift*.24)*3.1,p.y*11.7)));
        half ridge=smoothstep(.57,.98,weave)*smoothstep(.46,.93,grain);
        half shade=smoothstep(.42,.91,-weave)*(.35+grain*.65);
        half coast=(1-smoothstep(.29,3.8,waterDistance))*
            smoothstep(.60,.97,sin(waterDistance*6.9+drift*1.14-clock*1.25))*
            smoothstep(.31,.82,grain);
        half3 ink=lerp(water,pigment,.25+depth*.26);
        ink+=half3(.12,.21,.19)*(ridge*.45+coast*.55)-half3(.09,.16,.17)*shade*.23;
        half3 painted=CampusGrade(ink,0);

        // Warm panes, and a second cooler band like a broken reflection of the sky.
        float reflectionDepth=saturate(waterDistance/12.3);
        float xf=p.x+shift*.16+reflectionDepth*sin(p.y*3.1+phase)*1.25;
        float facadeX=(xf-_CampusModelEast)/_CampusModelScale;
        float track=1-abs(frac((facadeX+12.65)*.71)-.5)*2;
        float pulse=Speckle(floor(float2(xf*3.6,p.y*10)));
        float bank=smoothstep(-13,-10,facadeX)*(1-smoothstep(10,13,facadeX))*(1-smoothstep(.04,1,reflectionDepth));
        float onWater=step(.51,pulse)*smoothstep(.18,.88,track)*bank;
        float right=step(-.65,facadeX);
        float ribbon=lerp((facadeX+12.5)/11.85,(facadeX+.65)/11.95,right);
        float circuit=CampusRibbonCircuit(ribbon,right*2,312,7).r;
        float shine=onWater*CampusCircuitPower(circuit)*_CampusAtmosphere.y;
        float lampDistance=min(min(abs(xf+18),abs(xf+10)),min(abs(xf+3),min(abs(xf-6),abs(xf-14))));
        float lampRipple=step(.54,pulse)*exp(-lampDistance*lampDistance*3.9)*
            (1-smoothstep(.04,.44,reflectionDepth))*_CampusLights.x;
        float sky=smoothstep(.54,.94,weave)*smoothstep(.52,.96,pulse);
        float sunSmear=sky*(1-smoothstep(2.15,13,abs(xf-4.1+drift*2.1)))*
            (1-smoothstep(.2,1,reflectionDepth))*_CampusAtmosphere.x;
        painted+=CampusCircuitHue(circuit)*shine*(.22+_CampusAtmosphere.z*.12);
        painted+=half3(.39,.28,.14)*lampRipple;
        painted+=_CampusSunColor.rgb*.33*sunSmear;
        painted+=half3(.08,.15,.23)*sky*_CampusAtmosphere.w*.41;

        if(_CampusAtmosphere.z>.5){
            float2 cell=p/1.26;
            float seed=Speckle(floor(cell));
            float age=frac(_Time.y*1.12+seed);
            float2 ripple=frac(cell)-float2(.33+seed*.29,.49+seed*.12);
            ripple.y*=1.22;
            float radius=.04+age*.25;
            float ring=1-smoothstep(.013,.029,abs(length(ripple)-radius));
            painted+=half3(.13,.25,.30)*ring*(1-age)*step(.38,seed)*.65;
        }
        return fixed4(CampusMorningVeil(saturate(painted),float3(i.ground.x,-.32,i.ground.y)),1);
    }
    ENDCG
 }
 }
}
