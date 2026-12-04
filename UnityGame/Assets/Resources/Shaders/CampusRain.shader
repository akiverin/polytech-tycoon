Shader "Campus/Autumn rain" {
 Properties { [HideInInspector] _Bolt("Lightning",Float)=0 }
 SubShader { Tags { "Queue"="Transparent+25" "DisableBatching"="True" "RenderType"="Transparent" }
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Stencil { Ref 4 ReadMask 4 Comp NotEqual }
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Input { float4 vertex:POSITION; float2 corner:TEXCOORD0; };
 struct Output { float4 position:SV_POSITION; fixed4 color:COLOR; };
 float _Bolt,_RainTime;
 float4 _CampusWeather;
 Output vert(Input i){
   Output o;
   if(_Bolt>.5){
     o.position=UnityObjectToClipPos(i.vertex);
     o.color=fixed4(.80,.88,1,_CampusWeather.w*.88);
     return o;
   }
   float depth=i.vertex.z;
   float2 cam=float2(dot(_WorldSpaceCameraPos,UNITY_MATRIX_V[0].xyz),dot(_WorldSpaceCameraPos,UNITY_MATRIX_V[1].xyz));
   float2 view=max(float2(.01,.01),unity_OrthoParams.xy*2);
   float drift=_RainTime*(.16+.16*depth);
   float2 centre=frac(i.vertex.xy-cam/view*(.64+.24*depth)+float2(-drift*.14,-drift)*float2(_ScreenParams.y/_ScreenParams.x,1));
   float h=lerp(2.2,8.5,depth)*clamp(_ScreenParams.y/680,.72,2.2);
   float w=clamp(_ScreenParams.y/720,.84,2.0)*(.66+depth*.55);
   float2 offset=float2(i.corner.x*w+i.corner.y*h*.18,i.corner.y*h);
   o.position=float4(centre*2-1+offset*2/_ScreenParams.xy,0,1);
   #if defined(UNITY_REVERSED_Z)
   o.position.z=o.position.w;
   #else
   o.position.z=UNITY_NEAR_CLIP_VALUE;
   #endif
   o.color=fixed4(.72+depth*.13,.82+depth*.10,.94,(.20+depth*.32)*smoothstep(depth*.56,depth*.56+.32,_CampusWeather.x));
   return o;
 }
 fixed4 frag(Output i):SV_Target {return i.color;}
 ENDCG
 }
 }
}
