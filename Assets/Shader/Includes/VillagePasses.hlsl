#ifndef VILLAGE_PASSES_INCLUDED
#define VILLAGE_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// URP supplies these values for directional and punctual shadow casters.
float3 _LightDirection;
float3 _LightPosition;

struct SurfaceAttributes
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
};

struct SurfaceVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
    half4 color : COLOR;
};

SurfaceVaryings SurfaceVertex(SurfaceAttributes input)
{
    SurfaceVaryings output;
    
    #if defined(VILLAGE_SPRITE)
        input.positionOS.xy *= unity_SpriteProps.xy;
        input.color *= unity_SpriteColor;
    #endif

    output.positionWS = TransformObjectToWorld(input.positionOS);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.uv = input.uv;
    output.color = input.color;

    return output;
}

SurfaceVaryings ShadowVertex(SurfaceAttributes input)
{
    SurfaceVaryings output = SurfaceVertex(input);

    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
        float3 lightDirWS = SafeNormalize(_LightPosition - output.positionWS);
    #else
        float3 lightDirWS = _LightDirection;
    #endif
    
    half3 normalWS = output.normalWS;
    
    #if defined(VILLAGE_SPRITE)
        // Backlit cards have no back face, so bias toward the light on either side.
        normalWS *= dot(normalWS, lightDirWS) < 0 ? -1 : 1;
    #endif
    
    float3 biasedPositionWS = ApplyShadowBias(output.positionWS, normalWS, lightDirWS);
    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(biasedPositionWS));
    return output;
}

// Match the visible sprite outline in the depth, normal and shadow passes.
void ClipSilhouette(SurfaceVaryings input)
{
    #if defined(VILLAGE_SPRITE)
        clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a * input.color.a - _Cutoff);
    #endif
}

half4 DepthFragment(SurfaceVaryings input) : SV_Target
{
    ClipSilhouette(input);
    return 0;
}

half4 NormalsFragment(SurfaceVaryings input) : SV_Target
{
    ClipSilhouette(input);
    
    float3 normalWS = NormalizeNormalPerPixel(input.normalWS);

    #if defined(_GBUFFER_NORMALS_OCT)
        float2 octNormal = PackNormalOctQuadEncode(normalWS);
        return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
    #else
        return half4(normalWS, 0);
    #endif
}

#endif
