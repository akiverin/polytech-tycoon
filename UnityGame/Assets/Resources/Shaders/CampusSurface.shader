Shader "Campus/Pixel Surface" {
 Properties { _CampusFacade("Window bands", Float)=0  _MainTex ("Surface",2D)="white"{} [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source blend",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend",Float)=0 _Write ("Depth write",Float)=1 }
 SubShader { Tags { "RenderType"="Opaque" }
   Pass { Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #include "CampusLight.cginc"
    struct A {float4 pos:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
    struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
    sampler2D _MainTex; float _CampusFacade;
    V vert(A v){V o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;}
    fixed4 frag(V i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv)*i.color;
      half3 shaded=CampusGrade(c.rgb,0);
      float2 pane=floor(float2(i.uv.x*29,i.uv.y*8));
      float lamps=step(.49,frac(sin(dot(pane,float2(22.7,64.9)))*1452.65));
      float glass=saturate((c.b-c.r-.015)*15)*lamps*_CampusFacade;
      shaded=lerp(shaded,half3(1,.76,.38)*(c.r*.47+.55),glass*_CampusNight*.9);
      return fixed4(shaded,c.a);}
    ENDCG
   }
 }
}
