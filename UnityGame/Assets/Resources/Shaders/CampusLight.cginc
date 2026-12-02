#ifndef CAMPUS_LIGHT_INCLUDED
#define CAMPUS_LIGHT_INCLUDED
float4 _CampusTint;
float _CampusNight;
// Gold sunlight, artificial lights, rainfall and blue-hour haze.
float4 _CampusAtmosphere;
half3 CampusGrade(half3 baseColor,half indoors)
{
    half3 tint=lerp(_CampusTint.rgb,half3(1.015,.989,.96),indoors*.74);
    half3 rich=saturate((baseColor-.46)*1.12+.46);
    half luminance=dot(rich,half3(.2126,.7152,.0722));
    half3 pigment=lerp(luminance.xxx,rich,1.055);
    half3 coolShadow=half3(.009,.014,.025)*(1-luminance)*(1-luminance);
    return saturate(pigment*tint+coolShadow);
}

half CampusWindowPower(float x,float floorIndex)
{
    float room=floor((x+12.65)*.71);
    float circuit=frac(room*.618034+floorIndex*.173205+floor(room*.35+floorIndex*.55)*.241+.30);
    return lerp(.03,.93+circuit*.10,smoothstep(.23,.44,circuit));
}

half3 CampusWindowHue(float x,float floorIndex)
{
    half amber=frac(floor((x+12.65)*.71)*.37+floorIndex*.29);
    return lerp(half3(1,.86,.54),half3(1,.54,.24),amber);
}
#endif
