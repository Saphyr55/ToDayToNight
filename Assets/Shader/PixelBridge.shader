Shader "Custom/URP/Pixel Bridge"
{

    Properties
    {
        [Header(Timber)]
        _BaseColor("Wood tint", Color) = (0.61, 0.38, 0.22, 1)
        _Density("Pixels per metre", Range(10, 32)) = 18
        [ToggleUI] _HasNails("Deck plank nails", Float) = 0
    }

    SubShader
    {
        Tags 
        { 
            "RenderPipeline" = "UniversalPipeline" 
            "RenderType" = "Opaque" 
            "Queue" = "Geometry" 
            "DisableBatching" = "True" 
        }
        
        ZWrite On
        ZTest LEqual
        Cull Back
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Density;
            half _HasNails;
        CBUFFER_END
        
        #include "Includes/VillagePasses.hlsl"
        
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex BridgeVertex
            #pragma fragment BridgeFragment
            // Match village fog, directional shadows and local lanterns.
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #include "Includes/VillageLighting.hlsl"
            #include "Includes/VillageSampling.hlsl"

            struct BridgeVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 pixelUV : TEXCOORD2;
                nointerpolation float2 dimensions : TEXCOORD3;
                nointerpolation float seed : TEXCOORD4;
                half fog : TEXCOORD5;
            };

            float3 CubeSizeWS()
            {
                // Preserve the scale of each axis when converting the unit cube to metres.
                float width = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float height = length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                float depth = length(TransformObjectToWorldDir(float3(0, 0, 1), false));

                return float3(width, height, depth);
            }

            float2 ProjectCubeFace(float3 value, float3 normalOS)
            {
                if (abs(normalOS.y) > 0.5)
                {
                    return value.xz;
                }
                
                if (abs(normalOS.x) > 0.5)
                {
                    return value.zy;
                }

                return value.xy;
            }

            half WoodTone(float2 cell, float seed)
            {
                const float grainLength = 6;
                const float rowJitter = 8;
                const float toneCount = 4;
                
                float row = cell.y + seed;
                float alongGrain = cell.x + floor(HashCell(float2(row, 0)) * rowJitter);
                float grain = HashCell(float2(floor(alongGrain / grainLength), row));
                float fleck = HashCell(float2(cell.x, row));

                return 0.69h + 0.22h * floor(grain * toneCount) + 0.18h * step(0.86, fleck);
            }

            half3 SampleWood(BridgeVaryings input)
            {
                const float nailInset = 5;
                const half3 ironColor = half3(0.048h, 0.036h, 0.033h);
                
                float2 cell = floor(input.pixelUV);
                float2 edgeDistance = min(cell, input.dimensions - 1 - cell);
                
                bool isTopFace = input.normalWS.y > 0.9h;
                bool isCentreRow = cell.y == floor(input.dimensions.y * 0.5);
                
                if (_HasNails > 0.5h && isTopFace && isCentreRow && edgeDistance.x == nailInset)
                {
                    return ironColor;
                }

                half bevel = 1.0h;
                if (cell.y < 1) 
                {
                    bevel = 0.56h;
                }
                else if (edgeDistance.y < 1) 
                {
                    bevel = 1.45h;
                }
                
                half endShade = edgeDistance.x < 1 ? 0.62h : 1.0h;
                
                return _BaseColor.rgb * WoodTone(cell, input.seed) * bevel * endShade;
            }

            BridgeVaryings BridgeVertex(SurfaceAttributes input)
            {
                BridgeVaryings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);

                const float seedCount = 1024;
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                output.seed = floor(HashCell(originWS.xz) * seedCount);

                // Fit whole pixels to each face with the grain along the longest axis.
                float2 span = ProjectCubeFace(CubeSizeWS(), input.normalOS);
                float2 faceUV = ProjectCubeFace(input.positionOS + 0.5, input.normalOS);
                
                bool swapAxes = span.y > span.x;
                output.dimensions = max(1, round((swapAxes ? span.yx : span) * _Density));
                output.pixelUV = (swapAxes ? faceUV.yx : faceUV) * output.dimensions;

                return output;
            }

            half4 BridgeFragment(BridgeVaryings input) : SV_Target
            {
                const half bandCount = 20.0h;
                
                half3 light = VillageSurfaceLight(input.positionWS, input.normalWS, 1.0h);
                half3 litWood = SampleWood(input) * light;
                half3 bands = round(sqrt(max(0, litWood)) * bandCount) / bandCount;

                return half4(MixFog(bands * bands, input.fog), 1);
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
