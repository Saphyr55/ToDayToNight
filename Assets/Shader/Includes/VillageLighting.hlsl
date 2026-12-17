#ifndef VILLAGE_LIGHTING_INCLUDED
#define VILLAGE_LIGHTING_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Screen shadows expect projected coordinates, whereas cascade maps expect world positions.
Light SampleSun(float3 positionWS)
{
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(positionWS));
    #else
        float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
    #endif

    Light sun = GetMainLight(shadowCoord);
    sun.shadowAttenuation = lerp(sun.shadowAttenuation, 1.0h, GetMainLightShadowFade(positionWS));
    
    return sun;
}

// Light wrapping softens the transition on surfaces facing away from a lantern.
half3 SampleLanterns(float3 positionWS, half3 normalWS, half lightWrap)
{
    half3 irradiance = 0;

    #if defined(_ADDITIONAL_LIGHTS)
        uint count = GetAdditionalLightsCount();
        for (uint index = 0; index < count; ++index)
        {
            Light lamp = GetAdditionalLight(index, positionWS);
            half facing = saturate((dot(normalWS, lamp.direction) + lightWrap) / (1.0h + lightWrap));
            irradiance += lamp.color * (lamp.distanceAttenuation * facing);
        }
    #endif
    
    return irradiance;
}

// Village walls and bridge planks share the same ambient fill and wrapped sunlight.
half3 VillageSurfaceLight(float3 positionWS, half3 normalWS, half lampStrength)
{
    const half3 ambient = half3(0.44h, 0.46h, 0.57h);
    const half lanternWrap = 0.18h;

    Light sun = SampleSun(positionWS);
    half facing = saturate(dot(normalWS, sun.direction) * 0.75h + 0.25h);
    half3 sunlight = sun.color * facing * sun.shadowAttenuation;
    half3 lanterns = SampleLanterns(positionWS, normalWS, lanternWrap);
    
    return ambient + sunlight + lanterns * lampStrength;
}

#endif
