Shader "Custom/URP/Pixel Character"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite texture", 2D) = "white" {}
        [Header(Silhouette)]
        _Cutoff("Alpha threshold", Range(0.01, 0.95)) = 0.18
        _RimWidth("Sunlit edge in texels", Range(0.5, 5)) = 1
        _RimIntensity("Edge brightness", Range(0, 2)) = 0.47
        [Header(Lighting)]
        _Shade("Ambient fill", Color) = (0.67, 0.71, 0.83, 1)
        _SunStrength("Sunlight", Range(0, 2)) = 0.65
        _LampStrength("Lantern light", Range(0, 2)) = 0.75
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "CanUseSpriteAtlas" = "True"
        }
        ZWrite On
        ZTest LEqual
        Cull Off
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        
        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_TexelSize;
            half4 _Shade;
            float _Cutoff;
            float _RimWidth;
            float _RimIntensity;
            float _SunStrength;
            float _LampStrength;
        CBUFFER_END
        
        #define VILLAGE_SPRITE
        
        #include "Includes/VillagePasses.hlsl"
        ENDHLSL

        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForwardOnly"
            }
            HLSLPROGRAM
            #pragma vertex SurfaceVertex
            #pragma fragment CharacterFragment
            // URP switches these variants for fog, cascades, light quality and local lights.
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #include "Includes/VillageLighting.hlsl"

            half SampleSunlitEdge(float2 uv, half3 lightDirWS)
            {
                // Follow sprite flips when looking for transparent neighbours towards the sun.
                half2 lightDirOS = TransformWorldToObjectDir(lightDirWS).xy * unity_SpriteProps.xy;
                float2 offset = _MainTex_TexelSize.xy * _RimWidth * lightDirOS;
                
                half horizontalAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(offset.x, 0)).a;
                half verticalAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, offset.y)).a;

                return saturate(dot(1 - half2(horizontalAlpha, verticalAlpha), abs(lightDirOS)));
            }

            half4 CharacterFragment(SurfaceVaryings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                clip(sprite.a - _Cutoff);

                const half spriteLightWrap = 0.8h;
                Light sun = SampleSun(input.positionWS);
                half3 sunlight = sun.color * sun.shadowAttenuation;
                half3 lamps = SampleLanterns(input.positionWS, input.normalWS, spriteLightWrap);
                half3 light = _Shade.rgb + sunlight * _SunStrength + lamps * _LampStrength;

                half edge = SampleSunlitEdge(input.uv, sun.direction) * _RimIntensity;
                half3 color = sprite.rgb * light + edge * sunlight * input.color.rgb;

                float fog = ComputeFogFactor(TransformWorldToHClip(input.positionWS).z);
                return half4(MixFog(color, fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment DepthFragment
            // Point and spot lights supply a position instead of a direction.
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex SurfaceVertex
            #pragma fragment DepthFragment
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags
            {
                "LightMode" = "DepthNormalsOnly"
            }
            ColorMask RGBA
            HLSLPROGRAM
            #pragma vertex SurfaceVertex
            #pragma fragment NormalsFragment
            // Match the normal encoding selected by the active renderer.
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
    }
}
