#ifndef CAMPUS_LIGHT_INCLUDED
#define CAMPUS_LIGHT_INCLUDED
float4 _CampusTint;
float _CampusNight;
half3 CampusGrade(half3 baseColor,half indoors)
{
    half3 tint=lerp(_CampusTint.rgb,half3(1.015,.989,.96),indoors*.74);
    half3 rich=saturate((baseColor-.46)*1.12+.46);
    half luminance=dot(rich,half3(.2126,.7152,.0722));
    half3 pigment=lerp(luminance.xxx,rich,1.055);
    half3 coolShadow=half3(.009,.014,.025)*(1-luminance)*(1-luminance);
    return saturate(pigment*tint+coolShadow);
}
#endif
