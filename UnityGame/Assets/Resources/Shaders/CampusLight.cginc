#ifndef CAMPUS_LIGHT_INCLUDED
#define CAMPUS_LIGHT_INCLUDED
float4 _CampusTint;
float _CampusNight;
// Golden hour, lit windows, rain, and blue hour.
float4 _CampusAtmosphere;
// Street lamps, campus closing, and daylight reaching a room.
float4 _CampusLights;
float4 _CampusSunColor;
sampler2D _CampusWindowCircuits;

half3 CampusGrade(half3 baseColor,half indoors)
{
    half3 roomAmbient=lerp(half3(1.015,.989,.96),half3(.81,.85,.96),_CampusLights.y*.55);
    half3 tint=lerp(_CampusTint.rgb,roomAmbient,indoors*.74);
    half3 rich=saturate((baseColor-.46)*1.12+.46);
    half luminance=dot(rich,half3(.2126,.7152,.0722));
    half3 pigment=lerp(luminance.xxx,rich,1.055);
    half3 coolShadow=half3(.009,.014,.025)*(1-luminance)*(1-luminance);
    return saturate(pigment*tint+coolShadow);
}

float CampusRibbonSeed(float u,float tile,float pixels,float band)
{
    float column=min(pixels-1,floor(saturate(u)*pixels))+.5;
    return tex2D(_CampusWindowCircuits,float2((tile*312+column)/1248,1-(band+.5)/8)).r;
}

half CampusCircuitPower(float seed)
{
    // One circuit feeds a pair or triplet of panes. Neighboring circuits have staggered closing times.
    float starts=.08+.77*seed;
    half closing=1-smoothstep(starts,starts+.14,_CampusLights.y);
    half occupancy=lerp(.095,1,smoothstep(.23,.48,frac(seed*5.31+.27)));
    return step(.02,seed)*occupancy*closing;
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
    return lerp(half3(1,.89,.62),half3(1,.61,.32),frac(seed*2.7+.17));
}

half3 CampusWindowHue(float x,float floorIndex)
{
    return CampusCircuitHue(CampusWindowSeed(x,floorIndex));
}
#endif
