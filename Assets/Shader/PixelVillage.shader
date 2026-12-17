Shader "Custom/URP/Pixel Village"
{
    Properties
    {
        [Header(HD Lighting)]
        _LampStrength("Lantern intensity", Range(0, 3)) = 1
        _WindowGlow("Window brightness", Range(0, 6)) = 2.8
        [Header(Surface)]
        _BaseMap("Village palette", 2D) = "white" {}
        _Stone("Sandstone", 2D) = "white" {}
        _Mortar("Stone AO", 2D) = "white" {}
        _Roof("Clay tiles", 2D) = "white" {}
        _Oak("Wood grain", 2D) = "white" {}
        _Density("Pixels per metre", Range(6, 40)) = 14
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("Depth", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        ZWrite On
        ZTest LEqual
        Cull Back
        Blend Off
        
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Density;
            float _WindowGlow;
            float _LampStrength;
        CBUFFER_END
        
        #include "Includes/VillagePasses.hlsl"
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            
            HLSLPROGRAM
            
            #pragma vertex VillageVertex
            #pragma fragment VillageFragment
            // URP switches these variants for fog, cascades, light quality and local lights.
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            
            #include "Includes/VillageLighting.hlsl"
            
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Stone);
            SAMPLER(sampler_Stone);
            TEXTURE2D(_Mortar);
            TEXTURE2D(_Roof);
            TEXTURE2D(_Oak);

            struct VillageVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
                float2 paletteUV : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            // UV0 selects a material from the palette, leaving object space for texture projection.
            static const int PaletteWidth = 32;
            static const int LastWood = 2;
            static const int FirstStone = 3;
            static const int LastStone = 4;
            static const int Window = 5;
            static const int FirstDarkStone = 8;
            static const int LastDarkStone = 11;
            static const int FirstRoof = 16;

            float2 ProjectFace(float3 positionOS, float3 normalOS)
            {
                if (abs(normalOS.y) > 0.9) 
                {
                    return positionOS.xz;

                }                
                
                if (abs(normalOS.z) > 0.65) 
                {
                    return positionOS.xy;
                }    
                
                return positionOS.zy;
            }

            float3 SampleMasonry(float2 facePosition, bool isDarkStone)
            {
                // Shift each row by half a brick. Bevels and mortar use the same pixel grid.
                const float2 brickSize = float2(12, 5);
                
                float2 cell = floor(facePosition * _Density);
                float row = floor(cell.y / brickSize.y);
                cell.x += row * (brickSize.x * 0.5);

                float2 brickPixel = frac(cell / brickSize) * brickSize;

                const float stoneScale = 4.5;
                const float3 stoneTint = float3(1.17, 1.05, 0.87);

                float2 uv = facePosition / stoneScale;
                float3 stone = SAMPLE_TEXTURE2D_LOD(_Stone, sampler_Stone, uv, 4).rgb;
                float occlusion = SAMPLE_TEXTURE2D_LOD(_Mortar, sampler_Stone, uv, 3).r;
                float3 color = (stone * 1.52 + 0.13) * stoneTint * occlusion;

                if (brickPixel.x < 0.5 || brickPixel.y < 0.5)
                {
                    color *= float3(0.26, 0.21, 0.19);
                }
                else if (brickPixel.y > brickSize.y - 1.5 || brickPixel.x < 1.5)
                {
                    color *= 1.34;
                }
                else if (brickPixel.x > brickSize.x - 1.5)
                {
                    color *= 0.72;
                }

                return isDarkStone ? color * 0.58 : color;
            }

            float3 SampleRoof(float3 positionOS, float paletteRed)
            {
                float2 uv = float2(positionOS.z, positionOS.y * 1.35) / float2(4.5, 4);
                float3 clay = SAMPLE_TEXTURE2D_LOD(_Roof, sampler_Stone, uv, 3).rgb;
                return clay * float3(3.1, 2.8, 2.15) * (0.76 + paletteRed * 0.65);
            }

            float3 SampleFacade(int paletteIndex, float3 paletteColor, float3 positionOS, float3 normalOS)
            {
                float2 facePosition = ProjectFace(positionOS, normalOS);
                
                bool isStone = paletteIndex >= FirstStone && paletteIndex <= LastStone;
                bool isDarkStone = paletteIndex >= FirstDarkStone && paletteIndex <= LastDarkStone;
                
                if (isStone || isDarkStone) 
                return SampleMasonry(facePosition, isDarkStone);
                
                if (paletteIndex >= FirstRoof) 
                return SampleRoof(positionOS, paletteColor.r);
                
                if (paletteIndex <= LastWood)
                {
                    float2 grainUV = facePosition.yx / 2.5;
                    float3 grain = SAMPLE_TEXTURE2D_LOD(_Oak, sampler_Stone, grainUV, 4).rgb;
                    return paletteColor * (0.4 + grain * 3.1);
                }

                return paletteColor;
            }

            VillageVaryings VillageVertex(SurfaceAttributes input)
            {
                VillageVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.positionOS = input.positionOS;
                output.normalOS = input.normalOS;
                output.paletteUV = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                
                return output;
            }

            half4 VillageFragment(VillageVaryings input) : SV_Target
            {
                int paletteIndex = (int)floor(input.paletteUV.x * PaletteWidth);
                
                float3 paletteColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.paletteUV).rgb;
                float3 pixelCenterOS = (floor(input.positionOS * _Density) + 0.5) / _Density;
                float3 surface = SampleFacade(paletteIndex, paletteColor, pixelCenterOS, input.normalOS);

                float3 positionWS = TransformObjectToWorld(input.positionOS);
                half3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                half3 litSurface = surface * VillageSurfaceLight(positionWS, normalWS, _LampStrength);

                // Quantise before adding window emission so the glow keeps its warm gradient.
                const float bandCount = 15;
                float3 bands = floor(sqrt(max(0, litSurface)) * bandCount + 0.5) / bandCount;
                float3 color = bands * bands * _BaseColor.rgb;
                
                if (paletteIndex == Window)
                {
                    float brightness = 0.56 + 0.1 * frac(pixelCenterOS.y * 4);
                    color += float3(1, 0.54, 0.15) * brightness * _WindowGlow;
                }

                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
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
            Tags { "LightMode" = "DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex SurfaceVertex
            #pragma fragment DepthFragment
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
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
