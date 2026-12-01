Shader "Campus/Pixel Surface" {
 Properties { _MainTex ("Surface",2D)="white"{} [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source blend",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend",Float)=0 _Write ("Depth write",Float)=1 }
 SubShader { Tags { "RenderType"="Opaque" }
   Pass { Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct A {float4 pos:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
    struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
    sampler2D _MainTex;
    V vert(A v){V o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;}
    fixed4 frag(V i):SV_Target {return tex2D(_MainTex,i.uv)*i.color;}
    ENDCG
   }
 }
}
