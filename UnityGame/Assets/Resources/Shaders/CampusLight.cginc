#ifndef CAMPUS_LIGHT_INCLUDED
#define CAMPUS_LIGHT_INCLUDED
float4 _CampusTint;
float _CampusNight;
float _CampusColorGrade;
// Golden hour, lit windows, rain, and blue hour.
float4 _CampusAtmosphere;
// Street lamps, progress toward closing time, daylight and the saved evening’s room roster.
float4 _CampusLights;
float4 _CampusSunColor;

// Falling rain, standing water, morning mist and the diffuse light of a distant storm.
float4 _CampusWeather;
half3 CampusMorningVeil(half3 ink,float3 world)
{
    if(_CampusWeather.z<=0)return ink;
    float shoreWeight=1-smoothstep(3,38,abs(world.z+12));
    float stream=sin(world.z*.31+world.x*.13+_Time.y*.075)+sin(world.x*.21-world.z*.18-_Time.y*.051)*.62;
    float ribbon=smoothstep(-1.3,1.05,stream);
    float low=1-smoothstep(.22,3.8+ribbon*1.6,world.y);
    half density=_CampusWeather.z*low*(.035+shoreWeight*.105+ribbon*.092);
    return lerp(ink,half3(.76,.80,.78),density);
}

half3 CampusGrade(half3 baseColor,half indoors)
{
    half3 roomAmbient=lerp(half3(1.015,.989,.96),half3(.81,.85,.96),_CampusLights.y*.55);
    half3 tint=lerp(_CampusTint.rgb,roomAmbient,indoors*.74);
    half3 rich=saturate((baseColor-.46)*(1.12+_CampusColorGrade*.22)+.46);
    half luminance=dot(rich,half3(.2126,.7152,.0722));
    half3 pigment=lerp(luminance.xxx,rich,1.055+_CampusColorGrade*.14);
    half3 coolShadow=half3(.009,.014,.025)*(1-luminance)*(1-luminance);
    return saturate(pigment*tint+coolShadow);
}

float2 CampusRibbonCircuit(float u,float tile,float pixels,float band)
{
    // The daylight texture has 26 panes across a wing and 11 across its narrow end.
    float panes=pixels>200?26:11;
    float margin=pixels>200?6:4;
    float usable=pixels-2*margin;
    float column=floor(saturate(u)*pixels)+.5-margin;
    if(column<0 || column>=usable)return 0;
    float bay=column*panes/usable;
    // Alternating offices, seminar rooms and large studios group whole panes together.
    float shifted=bay+fmod(band*3+tile*2,9);
    float block=floor(shifted/9);
    float part=shifted-block*9;
    float start=part<2?0:part<5?2:part<6?5:6;
    float end=part<2?2:part<5?5:part<6?6:9;
    float room=block*9+start;
    float seed=frac(room*.618034+band*.413+tile*.733+frac(room*.173+band*.721)*.317+.053);
    return float2((1+floor(seed*249))/255,saturate((part-start)/(end-start)));
}

half CampusCircuitPower(float seed)
{
    // A stable roster for each calendar day. The vestibule is the last room to close.
    float roster=frac(seed*13.37+_CampusLights.w);
    bool entrance=seed>.994;
    float cutoff=entrance?1.0:lerp(.075,.955,saturate((roster-.32)/.68));
    float off=1-smoothstep(cutoff-.028,cutoff,_CampusLights.y);
    return seed>.001 && (entrance || roster>=.32)?off:0;
}

float CampusWindowSeed(float x,float floorIndex)
{
    float room=floor((x+12.65)*.71);
    return frac(room*.618034+floorIndex*.173205+floor(room*.35+floorIndex*.55)*.241+.30);
}

half CampusWindowPower(float x,float floorIndex)
{
    return CampusCircuitPower(.10+.8*CampusWindowSeed(x,floorIndex));
}

half3 CampusCircuitHue(float seed)
{
    return lerp(half3(1,.72,.44),half3(1,.85,.66),frac(seed*9.73+.17));
}

// Interior light is shared by the panes of a room. A ceiling wash and a low, warm
// bounce at the sill give the glass depth even on the smallest pixel-art windows.
half3 CampusLampFace(float seed,half down,half across)
{
    down=saturate(down);
    half center=lerp(.27,.73,frac(seed*17.53));
    half spread=abs(across-center);
    half pool=1-smoothstep(.04,.76,spread+.31*down);
    half head=(1-smoothstep(.02,.25,down))*(.2+.8*pool);
    half sill=smoothstep(.83,1,down)*(.16+.22*pool);
    half3 amber=CampusCircuitHue(seed);
    half warmth=.37+.59*pool-.26*down;
    half3 light=lerp(amber*half3(.66,.53,.49),amber,saturate(warmth));
    return lerp(light,half3(1,.928,.768),.39*head)+sill*half3(.09,.048,.018);
}

half3 CampusWindowHue(float x,float floorIndex)
{
    return CampusCircuitHue(CampusWindowSeed(x,floorIndex));
}
#endif
