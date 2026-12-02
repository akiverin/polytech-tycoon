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
    struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
    sampler2D _MainTex;
    float _CampusWind;
    Output vert(Input v) {
        Output o; o.position=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o;
    }
    fixed4 frag(Output i) : SV_Target {
        // Draw the ripple in discrete texels. Wide bands move more slowly than their crests.
        float row=floor(i.uv.y*32);
        float phase=floor(_Time.y*4)*.22 + row*2.7;
        float shift=floor(sin(phase)*2+sin(phase*.56+row)*(.6+_CampusWind));
        half3 water=tex2D(_MainTex,i.uv+float2(shift/256,0)).rgb;
        return fixed4(CampusGrade(water,0),1);
    }
    ENDCG
 }
 }
}
