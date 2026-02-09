Shader "Custom/LitTwoColorChecker_Fixed"
{
    Properties
    {
        _ColorA ("Color A", Color) = (1,1,1,1)
        _ColorB ("Color B", Color) = (0,0,0,1)
        _Density ("Density", Range(0.1, 10)) = 1.0
        _Sharpness ("Triplanar Sharpness", Range(1, 64)) = 8
        
        // Shadow controls
        _NormalBias ("Normal Bias", Range(0, 0.1)) = 0.005
        _PixelatedShadows ("Pixelated Shadows", Range(0, 1)) = 1.0
        _ShadowPixelSize ("Shadow Pixel Size", Range(1, 64)) = 16
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos   : TEXCOORD0;
                float3 worldNormal: TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA;
                float4 _ColorB;
                float _Density;
                float _Sharpness;
                float _NormalBias;
                float _PixelatedShadows;
                float _ShadowPixelSize;
            CBUFFER_END

            float GetCheckerValue(float2 uv) {
                float2 c = floor(uv * _Density) / 2;
                return frac(c.x + c.y) * 2;
            }

            // Pixelated shadow sampling
            float SampleShadowPixelated(float4 shadowCoord)
            {
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    // Quantize shadow coordinates for pixelated effect
                    float2 shadowUV = shadowCoord.xy / shadowCoord.w;
                    float pixelSize = _ShadowPixelSize;
                    
                    // Mix between smooth and pixelated
                    float2 pixelatedUV = floor(shadowUV * pixelSize) / pixelSize;
                    shadowUV = lerp(shadowUV, pixelatedUV, _PixelatedShadows);
                    
                    shadowCoord.xy = shadowUV * shadowCoord.w;
                    
                    return MainLightRealtimeShadow(shadowCoord);
                #else
                    return 1.0;
                #endif
            }

            Varyings vert (Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
                
                output.positionCS = posInputs.positionCS;
                output.worldPos = posInputs.positionWS;
                output.worldNormal = normalInputs.normalWS;
                
                // Apply custom bias to reduce shadow streaks on curved surfaces
                float3 biasedWorldPos = posInputs.positionWS + normalInputs.normalWS * _NormalBias;
                output.shadowCoord = TransformWorldToShadowCoord(biasedWorldPos);
                
                return output;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // Triplanar checker pattern
                float3 normal = normalize(i.worldNormal);
                float3 blending = pow(abs(normal), _Sharpness);
                blending /= (blending.x + blending.y + blending.z);

                float xCheck = GetCheckerValue(i.worldPos.zy);
                float yCheck = GetCheckerValue(i.worldPos.xz);
                float zCheck = GetCheckerValue(i.worldPos.xy);

                float finalCheckValue = xCheck * blending.x + yCheck * blending.y + zCheck * blending.z;
                float3 baseAlbedo = lerp(_ColorA.rgb, _ColorB.rgb, step(0.5, finalCheckValue));

                // Lighting with pixelated shadows
                Light mainLight = GetMainLight();
                float shadow = SampleShadowPixelated(i.shadowCoord);
                
                // Quantize shadow value for hard pixel-art style
                shadow = lerp(shadow, step(0.5, shadow), _PixelatedShadows);
                
                float3 ambient = SampleSH(normal);
                float lightIntensity = saturate(dot(normal, mainLight.direction));
                
                float3 diffuseLight = mainLight.color * (lightIntensity * shadow);
                float3 finalRGB = baseAlbedo * (diffuseLight + ambient * 0.3);

                return float4(finalRGB, 1.0);
            }
            ENDHLSL
        }

        // Shadow Caster Pass - required for this object to cast shadows
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, output.positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, output.positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // Depth Only Pass
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
