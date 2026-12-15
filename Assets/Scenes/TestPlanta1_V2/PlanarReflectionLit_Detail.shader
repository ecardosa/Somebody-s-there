
Shader "Custom/PlanarReflectionLit_Detail"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}

        _MetallicGlossMap("Metallic Map", 2D) = "black" {}
        _Smoothness("Smoothness", Range(0,1)) = 1

        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = 0.5

        [Normal] [NoScaleOffset] _DetailNormalMap("Detail Normal Map", 2D) = "bump" {}
        _DetailNormalStrength("Detail Normal Strength", Range(0,2)) = 0.7
        _DetailTiling("Detail Tiling", Float) = 30

        _ReflectionIntensity("Reflection Intensity", Range(0,2)) = 1
        _PuddleThreshold("Puddle Threshold", Range(0,1)) = 0.7
        _PuddleSoftness("Puddle Softness", Range(0.01,0.3)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            ZWrite On
            Cull Back

            HLSLPROGRAM

            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _FORWARD_PLUS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            TEXTURE2D(_MetallicGlossMap);
            SAMPLER(sampler_MetallicGlossMap);

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            TEXTURE2D(_DetailNormalMap);
            SAMPLER(sampler_DetailNormalMap);

            TEXTURE2D(_PlanarReflectionTexture);
            SAMPLER(sampler_PlanarReflectionTexture);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Smoothness;
                half _BumpScale;
                half _DetailNormalStrength;
                float _DetailTiling;
                half _ReflectionIntensity;
                half _PuddleThreshold;
                half _PuddleSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                VertexPositionInputs pos =
                    GetVertexPositionInputs(IN.positionOS.xyz);

                VertexNormalInputs normals =
                    GetVertexNormalInputs(
                        IN.normalOS, IN.tangentOS);

                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;

                OUT.normalWS = normals.normalWS;

                OUT.tangentWS = float4(
                    normals.tangentWS,
                    IN.tangentOS.w * GetOddNegativeScale());

                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.screenPos = ComputeScreenPos(pos.positionCS);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 baseColor =
                    SAMPLE_TEXTURE2D(
                        _BaseMap, sampler_BaseMap, IN.uv)
                    * _BaseColor;

                half4 metallicMap =
                    SAMPLE_TEXTURE2D(
                        _MetallicGlossMap,
                        sampler_MetallicGlossMap, IN.uv);

                half metallic = metallicMap.r;
                half smoothness =
                    metallicMap.a * _Smoothness;

                // Identificar els bassals mitjançant
                // el canal Alpha del Metallic Map.

                half puddleMask = smoothstep(
                    _PuddleThreshold,
                    _PuddleThreshold + _PuddleSoftness,
                    smoothness);

                half3 normalTS = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(
                        _BumpMap, sampler_BumpMap, IN.uv),
                    _BumpScale);

                // Detall del formigo, atenuat als bassals.
                half3 detailNormalTS = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_DetailNormalMap,
                        sampler_DetailNormalMap, IN.uv * _DetailTiling),
                    _DetailNormalStrength * (1.0h - puddleMask));

                // Combinar normals en espai tangent (whiteout blending).
                normalTS = normalize(half3(
                    normalTS.xy + detailNormalTS.xy,
                    normalTS.z * detailNormalTS.z));

                float3 normalWS = normalize(IN.normalWS);
                float3 tangentWS = normalize(IN.tangentWS.xyz);

                float3 bitangentWS =
                    cross(normalWS, tangentWS)
                    * IN.tangentWS.w;

                float3x3 tangentToWorld = float3x3(
                    tangentWS, bitangentWS, normalWS);

                normalWS = normalize(
                    TransformTangentToWorld(
                        normalTS, tangentToWorld));

                InputData inputData = (InputData)0;

                inputData.positionWS = IN.positionWS;
                inputData.positionCS = IN.positionCS;
                inputData.normalWS = normalWS;

                inputData.viewDirectionWS =
                    GetWorldSpaceNormalizeViewDir(
                        IN.positionWS);

                inputData.shadowCoord =
                    TransformWorldToShadowCoord(
                        IN.positionWS);

                inputData.normalizedScreenSpaceUV =
                    GetNormalizedScreenSpaceUV(
                        IN.positionCS);

                inputData.bakedGI = SampleSH(normalWS);

                SurfaceData surfaceData = (SurfaceData)0;

                surfaceData.albedo = baseColor.rgb;
                surfaceData.metallic = metallic;
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;

                half4 litColor =
                    UniversalFragmentPBR(
                        inputData, surfaceData);

                // Llegir la textura de la càmera reflectida.

                float2 screenUV =
                    IN.screenPos.xy / IN.screenPos.w;

                half3 reflectionColor =
                    SAMPLE_TEXTURE2D(
                        _PlanarReflectionTexture,
                        sampler_PlanarReflectionTexture,
                        screenUV).rgb;

                // Efecte Fresnel.

                half fresnel = pow(
                    1.0 - saturate(dot(
                        normalWS,
                        inputData.viewDirectionWS)),
                    5.0);

                half reflectionWeight = saturate(
                    puddleMask *
                    _ReflectionIntensity *
                    (0.25 + 0.75 * fresnel));

                half3 finalColor = lerp(
                    litColor.rgb,
                    reflectionColor,
                    reflectionWeight);

                return half4(finalColor, 1);
            }

            ENDHLSL
        }
    }

    FallBack Off
}
