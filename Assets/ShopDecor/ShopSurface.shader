// Walls, floor and furniture that can be repainted. The pattern is laid on in world space, so it fits any model,
// and a new look spreads over the old one from the point where it was applied.
Shader "Shop/Surface"
{
    Properties
    {
        [NoScaleOffset] _MapNew ("New Pattern", 2D) = "black" {}
        _ColorANew ("New Color", Color) = (1, 1, 1, 1)
        _ColorBNew ("New Pattern Color", Color) = (1, 1, 1, 1)
        _ParamsNew ("New: Size, Uses Model UV, Smoothness", Vector) = (1, 0, 0.1, 0)
        [NoScaleOffset] _MapOld ("Old Pattern", 2D) = "black" {}
        _ColorAOld ("Old Color", Color) = (1, 1, 1, 1)
        _ColorBOld ("Old Pattern Color", Color) = (1, 1, 1, 1)
        _ParamsOld ("Old: Size, Uses Model UV, Smoothness", Vector) = (1, 0, 0.1, 0)
        _Spread ("Spread: Center, Radius", Vector) = (0, 0, 0, 100)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _ColorANew, _ColorBNew, _ColorAOld, _ColorBOld;
        float4 _ParamsNew, _ParamsOld, _Spread;
    CBUFFER_END
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MapNew); SAMPLER(sampler_MapNew);
            TEXTURE2D(_MapOld); SAMPLER(sampler_MapOld);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half4 fogAndVertexLight : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fogAndVertexLight = half4(ComputeFogFactor(position.positionCS.z), VertexLighting(position.positionWS, output.normalWS));
                return output;
            }

            // Looks at the surface from the side it faces, so patterns are never stretched
            float2 WorldUV(float3 position, float3 normal)
            {
                float3 facing = abs(normal);
                if (facing.y > facing.x && facing.y > facing.z) return position.zx;
                return facing.x > facing.z ? position.zy : position.xy;
            }

            half3 Paint(half3 patternSample, half4 colorA, half4 colorB, float4 params)
            {
                return params.y > 0.5 ? patternSample * colorA.rgb : lerp(colorA.rgb, colorB.rgb, patternSample.r);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float2 worldUV = WorldUV(input.positionWS, cross(ddx(input.positionWS), ddy(input.positionWS))); // The real side, not the smoothed one

                half3 newSample = SAMPLE_TEXTURE2D(_MapNew, sampler_MapNew, _ParamsNew.y > 0.5 ? input.uv : worldUV / _ParamsNew.x).rgb;
                half3 oldSample = SAMPLE_TEXTURE2D(_MapOld, sampler_MapOld, _ParamsOld.y > 0.5 ? input.uv : worldUV / _ParamsOld.x).rgb;
                half3 newColor = Paint(newSample, _ColorANew, _ColorBNew, _ParamsNew);
                half3 oldColor = Paint(oldSample, _ColorAOld, _ColorBOld, _ParamsOld);

                // A slightly wavy edge, like paint
                float wave = sin(input.positionWS.y * 9 + input.positionWS.z * 5) * 0.06 + sin(input.positionWS.z * 13 - input.positionWS.x * 7) * 0.04;
                float inside = _Spread.w - distance(input.positionWS, _Spread.xyz) + wave;
                half isNew = smoothstep(0, 0.03, inside);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normal;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogAndVertexLight.x;
                inputData.vertexLighting = input.fogAndVertexLight.yzw;
                inputData.bakedGI = SampleSH(normal);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(oldColor, newColor, isNew);
                surface.smoothness = lerp(_ParamsOld.z, _ParamsNew.z, isNew);
                surface.occlusion = 1;
                surface.alpha = 1;

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirection = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection)));
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            struct NormalsVaryings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            NormalsVaryings NormalsVert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                NormalsVaryings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }
            half4 NormalsFrag(NormalsVaryings input) : SV_Target { return half4(normalize(input.normalWS), 0); }
            ENDHLSL
        }
    }
}
