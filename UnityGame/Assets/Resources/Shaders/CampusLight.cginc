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
sampler2D _CampusWindowCircuits;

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
    float column=min(pixels-1,floor(saturate(u)*pixels))+.5;
    return tex2D(_CampusWindowCircuits,float2((tile*312+column)/1248,1-(band+.5)/8)).rg;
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

// A soft ceiling lamp brightens the top of the room and falls away towards its jambs and sill.
half3 CampusLampFace(float seed,half down,half across)
{
    half shade=saturate(down);
    half radius=(across-.49)*1.6;
    half core=saturate(1-radius*radius)*(.32+.68*(1-shade));
    half3 amber=CampusCircuitHue(seed);
    return lerp(amber*half3(.73,.65,.64),amber+half3(.035,.045,.055),.16+.84*core);
}

half3 CampusWindowHue(float x,float floorIndex)
{
    return CampusCircuitHue(CampusWindowSeed(x,floorIndex));
}
#endif
