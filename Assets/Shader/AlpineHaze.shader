Shader "World/Alpine Horizon"
{

    Properties
    {
        [Header(Panorama)]
        [NoScaleOffset] _MainTex("Panorama", 2D) = "grey" {}
        _Exposure("Exposure", Range(0, 4)) = 1
        _Rotation("Rotation", Range(0, 360)) = 0
        _Haze("Horizon blend", Range(0.01, 0.4)) = 0.16
    }

    SubShader
    {
        Tags 
        { 
            "Queue" = "Background" 
            "RenderType" = "Background" 
            "PreviewType" = "Skybox" 
        }
        
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex HorizonVertex
            #pragma fragment HorizonFragment
            // Use the scene fog color below the horizon when fog is enabled.
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Includes/VillageSampling.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
                float _Rotation;
                float _Haze;
                float4 _MainTex_HDR;
            CBUFFER_END

            struct HorizonVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 directionWS : TEXCOORD0;
            };

            HorizonVaryings HorizonVertex(float3 positionOS : POSITION)
            {
                HorizonVaryings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.directionWS = positionOS;

                return output;
            }

            half4 HorizonFragment(HorizonVaryings input) : SV_Target
            {
                const float degreesPerTurn = 360.0;
                
                float3 directionWS = normalize(input.directionWS);
                float2 uv = PanoramaUV(directionWS);
                uv.x += _Rotation / degreesPerTurn;

                half4 encodedSky = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                half3 sky = DecodeHDREnvironment(encodedSky, _MainTex_HDR) * _Exposure;
                
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    float visibility = smoothstep(0, _Haze, directionWS.y);
                    sky = lerp(unity_FogColor.rgb, sky, visibility);
                #endif
                
                return half4(sky, 1);
            }

            ENDHLSL
        }

    }

}

