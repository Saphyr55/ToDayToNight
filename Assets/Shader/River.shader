Shader "Custom/URP/River"
{
    Properties
    {
        [Header(HD Lighting)]
        _LampStrength("Lantern intensity", Range(0, 3)) = 1
        _Sparkle("Sun glints", Range(0, 5)) = 2.1
        [Header(Surface)]
        [NoScaleOffset] _Sky("Sky reflection", 2D) = "white" {}
        _Shallow("Shallows", Color) = (0.22, 0.74, 0.72, 1)
        _Deep("Current", Color) = (0.04, 0.28, 0.43, 1)
        _Speed("Flow speed", Range(0, 3)) = 0.68
        _Ripple("Ripple strength", Range(0, 0.35)) = 0.11
        _Foam("Bank foam", Range(0, 0.25)) = 0.075
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        ZWrite On
        ZTest LEqual
        Cull Back
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Sky_HDR;
            float4 _Shallow;
            float4 _Deep;
            float _Speed;
            float _Ripple;
            float _Foam;
            float _Sparkle;
            float _LampStrength;
        CBUFFER_END

        #include "Includes/VillagePasses.hlsl"

        ENDHLSL

        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForwardOnly"
            }

            HLSLPROGRAM

            #pragma vertex RiverVertex
            #pragma fragment RiverFragment
            // URP switches these variants for fog, cascades, light quality and local lights.
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            
            #include "Includes/VillageLighting.hlsl"
            #include "Includes/VillageSampling.hlsl"

            TEXTURE2D(_Sky);
            SAMPLER(sampler_Sky);

            struct RiverVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            struct Waves
            {
                float ripple;
                float chop;
            };

            float SampleNoise(float2 position)
            {
                float2 cell = floor(position);
                float2 offset = frac(position);
                float2 weight = offset * offset * (3 - 2 * offset);

                float bottom = lerp(HashCell(cell), HashCell(cell + float2(1, 0)), weight.x);
                float top = lerp(HashCell(cell + float2(0, 1)), HashCell(cell + 1), weight.x);

                return lerp(bottom, top, weight.y);
            }

            Waves SampleWaves(float2 positionXZ)
            {
                // Anchor pixels to the river bed while the noise moves through them.
                const float pixelsPerMetre = 26;
                float2 grid = floor(positionXZ * pixelsPerMetre) / pixelsPerMetre;
                
                float time = _Time.y * _Speed;
                float2 current = grid - float2(time, 0);
                float2 crossCurrent = grid + float2(-time * 0.46, time * 0.17);

                Waves waves;
                waves.ripple = SampleNoise(current * float2(1.7, 8) + float2(0, time * 0.53));
                waves.chop = SampleNoise(crossCurrent * float2(3.2, 15));
                return waves;
            }

            half3 WaveNormalWS(Waves waves)
            {
                const float rippleSlope = 2.7;
                
                float slopeX = (waves.chop - 0.5) * _Ripple;
                float slopeZ = (waves.ripple - 0.5) * _Ripple * rippleSlope;

                return normalize(float3(slopeX, 1, slopeZ));
            }

            float3 ReflectedWater(Waves waves, float bankDistance, half3 reflectionWS, float fresnel)
            {
                const float reflectionMip = 1.5;
                const float reflectionLimit = 1.6;

                // Reflections below the horizon sample the horizon itself.
                float2 skyUV = PanoramaUV(float3(reflectionWS.x, saturate(reflectionWS.y), reflectionWS.z));
                float4 encodedSky = SAMPLE_TEXTURE2D_LOD(_Sky, sampler_Sky, skyUV, reflectionMip);
                float3 sky = DecodeHDREnvironment(encodedSky, _Sky_HDR);

                float depth = smoothstep(0.03, 0.89, bankDistance + 0.28 * (waves.ripple - 0.5));
                float3 water = lerp(_Shallow.rgb, _Deep.rgb, depth) * (0.76 + 0.4 * waves.chop);
                
                return lerp(water, min(sky, reflectionLimit), 0.2 + 0.49 * fresnel);
            }

            float3 BankFoam(Waves waves, float bankDistance)
            {
                const half3 foamColor = half3(0.64h, 0.87h, 0.93h);
                
                float foamDistance = bankDistance + 0.09 * (waves.ripple - 0.5);
                float coverage = 1 - smoothstep(_Foam * 0.4, _Foam + 0.012, foamDistance);
                
                return foamColor * coverage * (0.45h + 0.35h * waves.chop);
            }

            half SunSparkle(Waves waves, half3 reflectionWS, half3 sunDirectionWS)
            {
                float crest = waves.ripple * 0.72 + waves.chop * 0.28;
                float glint = smoothstep(0.79, 0.88, crest);
                
                half alignment = saturate(dot(reflectionWS, sunDirectionWS));
                half intensity = lerp(0.22h, 1.3h, alignment * alignment);
                
                return smoothstep(0.7h, 0.96h, glint) * _Sparkle * intensity;
            }

            RiverVaryings RiverVertex(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                RiverVaryings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = uv;
                output.fog = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            half4 RiverFragment(RiverVaryings input) : SV_Target
            {
                // UV.y runs from one bank to the other. The channel centre has distance one.
                float bankDistance = min(input.uv.y, 1 - input.uv.y) * 2;
                
                Waves waves = SampleWaves(input.positionWS.xz);
                half3 normalWS = WaveNormalWS(waves);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 reflectionWS = reflect(-viewDirWS, normalWS);
                float fresnel = pow(1 - saturate(dot(viewDirWS, normalWS)), 4);

                Light sun = SampleSun(input.positionWS);
                half3 sunColor = sun.color * sun.shadowAttenuation;
                half3 lamps = SampleLanterns(input.positionWS, normalWS, 0.15h);
                half sparkle = SunSparkle(waves, reflectionWS, sun.direction);

                float3 water = ReflectedWater(waves, bankDistance, reflectionWS, fresnel);
                water *= half3(0.46h, 0.59h, 0.77h) + sunColor * 0.46h;
                water += BankFoam(waves, bankDistance);
                water += sunColor * sparkle + lamps * _LampStrength * (0.2h + waves.ripple * 0.4h);
                
                return half4(MixFog(water, input.fog), 1);
            }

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

