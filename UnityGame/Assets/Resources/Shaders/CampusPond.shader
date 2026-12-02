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
    float _CampusWind;
    Output vert(Input v) {
        Output o; o.position=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
        o.ground=v.vertex.xz;return o;
    }
    fixed4 frag(Output i) : SV_Target {
        // Draw the ripple in discrete texels. Wide bands move more slowly than their crests.
        float row=floor(i.uv.y*32);
        float phase=floor(_Time.y*4)*.22 + row*2.7;
        float shift=floor(sin(phase)*2+sin(phase*.56+row)*(.6+_CampusWind));
        half3 water=tex2D(_MainTex,i.uv+float2(shift/256,0)).rgb;
        half3 painted=CampusGrade(water,0);
        // Trails of reflected glass and lanterns break into short horizontal marks.
        float2 p=floor(i.ground*13)/13;
        float depth=saturate((-p.y-8.6+.1*p.x)/11.5);
        float xf=p.x+shift*.16+depth*sin(p.y*3.1+phase)*1.25;
        float track=1-abs(frac((xf+12.65)*.71)-.5)*2;
        float pulse=frac(floor(p.y*10)*.692+floor(xf*3.6)*.173);
        float bank=smoothstep(-13,-10,xf)*(1-smoothstep(10,13,xf))*(1-smoothstep(.04,1,depth));
        float onWater=step(.51,pulse)*smoothstep(.18,.88,track)*bank;
        float shine=onWater*CampusWindowPower(xf,0)*_CampusAtmosphere.y;
        float sunSmear=smoothstep(.78,.97,pulse)*(1-smoothstep(2.5,13,abs(xf-4.1)))*
            (1-smoothstep(.35,1,depth))*_CampusAtmosphere.x;
        painted+=half3(.66,.34,.12)*shine*(.40+_CampusAtmosphere.z*.16);
        painted+=half3(.30,.20,.09)*sunSmear;
        return fixed4(saturate(painted),1);
    }
    ENDCG
 }
 }
}
