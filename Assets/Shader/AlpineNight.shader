Shader "Custom/URP/Alpine Night"
{

    Properties
    {
        [Header(Mountain silhouettes)]
        [NoScaleOffset] _MainTex("Alpine panorama", 2D) = "grey" {}
        _NightTint("Sky tint", Color) = (0.14, 0.24, 0.46, 1)
        _Haze("Horizon blend", Range(0.01, 0.4)) = 0.18
        [Header(Moon and stars)]
        _MoonDirection("Moon direction in world space", Vector) = (0.235, 0.283, 1, 0)
        _MoonRadius("Moon angular radius", Range(0.005, 0.08)) = 0.031
        _StarBrightness("Star brightness", Range(0, 3)) = 0.9
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex SkyVertex
            #pragma fragment SkyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

            #include "Includes/VillageSampling.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_HDR;
                float4 _MoonDirection;
                half4 _NightTint;
                float _Haze;
                float _MoonRadius;
                float _StarBrightness;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 directionWS : TEXCOORD0;
            };

            half StarField(float3 directionWS)
            {
                // A spherical grid avoids stretching at the panorama's poles.
                const float starGridDensity = 96.0;
                float3 cell = directionWS * starGridDensity;
                float3 seed = frac(floor(cell) * float3(0.1031, 0.11369, 0.13787));
                seed += dot(seed, seed.yzx + 19.19);
                float starSeed = frac((seed.x + seed.y) * seed.z);
                float distanceToStar = length(frac(cell) - 0.5);
                float brightness = smoothstep(0.83, 1, starSeed);
                float starMask = 1 - smoothstep(0.04, 0.21, distanceToStar);
                return brightness * starMask;
            }

            half3 Moonlight(float3 directionWS)
            {
                const float minimumRadius = 1e-5;
                
                float3 moonDirectionWS = SafeNormalize(_MoonDirection.xyz);
                float radius = length(directionWS - moonDirectionWS) / max(_MoonRadius, minimumRadius);
                half disk = 1 - smoothstep(0.94, 1.03, radius);
                half halo = exp2(-radius * 0.94);

                return disk * half3(2.4, 2.7, 3) + halo * half3(0.15, 0.31, 0.66);
            }

            Varyings SkyVertex(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.directionWS = positionOS;
                return output;
            }

            half4 SkyFragment(Varyings input) : SV_Target
            {
                float3 directionWS = normalize(input.directionWS);
                float2 uv = PanoramaUV(directionWS);
                half4 encodedSky = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                half brightness = Luminance(DecodeHDREnvironment(encodedSky, _MainTex_HDR));

                // Dark mountains and the horizon both occlude the moon and stars.
                half skyMask = smoothstep(0.13, 0.31, brightness) * smoothstep(0.10, 0.19, directionWS.y);
                half altitudeTint = 0.93h - 0.64h * saturate(directionWS.y);
                half3 sky = _NightTint.rgb * min(brightness, 1.0h) * altitudeTint;
                sky += skyMask * (Moonlight(directionWS) + StarField(directionWS) * _StarBrightness);

                float visibility = smoothstep(0, _Haze, directionWS.y);
                
                return half4(lerp(unity_FogColor.rgb, sky, visibility), 1);
            }
            ENDHLSL
        }
    }
}
