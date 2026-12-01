#ifndef CAMPUS_LIGHT_INCLUDED
#define CAMPUS_LIGHT_INCLUDED
float4 _CampusTint;
float _CampusNight;
half3 CampusGrade(half3 baseColor,half indoors)
{
    half3 tint=lerp(_CampusTint.rgb,half3(1,.96,.89),indoors*.74);
    half3 rich=saturate((baseColor-.46)*1.12+.46);
    return rich*tint;
}
#endif
