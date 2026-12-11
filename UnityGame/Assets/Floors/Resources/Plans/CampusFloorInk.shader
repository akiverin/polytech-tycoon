Shader "Polytech/FloorInk"
{
    Properties { _MainTex ("Pigment masks", 2D) = "white" {} _LiftInlays ("Lift inlays", 2D) = "white" {} _PropAtlas ("Prop palette", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/CampusLight.cginc"
            #include "Assets/Resources/Shaders/CampusFinish.cginc"
            struct App { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 architecture : TEXCOORD1; fixed4 color : COLOR; };
            struct Vary { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wall : TEXCOORD1; fixed4 color : COLOR; };
            sampler2D _MainTex, _LiftInlays, _PropAtlas;
            float _CampusWallHeights[64];
            int _CampusCutaways;
            Vary vert(App v) {
                Vary o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;
                o.wall=float3(v.architecture.x,mul(unity_ObjectToWorld,v.vertex).y,v.architecture.y);
                return o;
            }
            fixed4 frag(Vary v) : SV_Target {
                if(_CampusCutaways!=0 && v.wall.x>.5){
                    int index=clamp((int)(v.wall.x+.5)-1,0,63);
                    clip(_CampusWallHeights[index]-v.wall.y);
                }
                if(v.wall.z < -4.5) return fixed4(CampusGrade(tex2D(_PropAtlas,v.uv).rgb*v.color.rgb,1),1);
                if(v.wall.z < -3.5) return fixed4(CampusGrade(tex2D(_LiftInlays,v.uv).rgb,1),1);
                half3 material=CampusGrade(v.color.rgb*CampusFinishTone(tex2D(_MainTex,v.uv),round(v.color.a*4)),1);
                if(v.wall.z<-1.5){
                    float2 cell=floor(v.uv*float2(28,36))/float2(28,36);
                    half height=cell.y;
                    half horizon=.20+.072*sin(cell.x*6.8)+.035*sin(cell.x*18);
                    half3 daylight=lerp(half3(.76,.84,.80),half3(.38,.66,.79),height);
                    half farBank=1-smoothstep(horizon,horizon+.04,height);
                    daylight=lerp(daylight,half3(.31,.48,.46),farBank*.83);
                    half reflection=1-smoothstep(.04,.12,abs(frac(cell.x*.72-cell.y*.31)-.48));
                    daylight+=reflection*half3(.062,.076,.068);
                    daylight=lerp(daylight,daylight*half3(1,.80,.68)+half3(.17,.057,.024),_CampusAtmosphere.x);
                    half3 dusk=lerp(half3(.10,.18,.23),half3(.20,.32,.45),height);
                    material=lerp(daylight,dusk,_CampusNight);
                } else if(v.wall.z<-.01){
                    half amount=-v.wall.z;
                    half beam=amount*_CampusLights.z;
                    half skylight=amount*(1-_CampusNight)*.043;
                    half3 glow=_CampusSunColor.rgb*(beam*(.17+.20*_CampusAtmosphere.x));
                    glow+=half3(.46,.69,1)*skylight;
                    material=saturate(material+(1-material*.52)*glow);
                } else if(v.wall.z>.01){
                    half pulse=step(.31,frac(_Time.y*.76+v.wall.z*.61));
                    material=lerp(material,1-(1-v.color.rgb)*.64,(.31+.45*pulse)*(1-_CampusLights.y*.38));
                }
                return fixed4(material,1);
            }
            ENDCG
        }
    }
}
