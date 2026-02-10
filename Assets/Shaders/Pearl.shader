Shader "Custom/Pearlescent_URP"
{
    Properties
    {
        _Color ("Base Color", Color) = (1,1,1,1)
        _ColorDirect("Iridescent Color 1", Color) = (0.5,1,1,1)
        _ColorThird("Iridescent Color 2", Color) = (1,0.5,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.8
        _Metallic ("Metallic", Range(0,1)) = 0.5
        _SpecularColor("Specular Color", Color) = (1,1,1,1)
        _SpecularIntensity("Specular Intensity", Range(0,2)) = 1.0
        _Iterations("Iridescence Function Iterations (Power)", Range(0,20)) = 5
        _IridescenceStrength("Iridescence Strength", Range(0,1)) = 1.0
        _PulseSpeed("Pulse Speed", Range(0,10)) = 2.0
        _PulseIntensity("Pulse Intensity", Range(0,1)) = 0.3
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline" 
        }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _ColorDirect;
                float4 _ColorThird;
                float4 _SpecularColor;
                float _Glossiness;
                float _Metallic;
                float _SpecularIntensity;
                float _Iterations;
                float _IridescenceStrength;
                float _PulseSpeed;
                float _PulseIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            float map(float val, float minVal, float maxVal, float newMin, float newMax)
            {
                float ratio = abs(val - minVal) / abs(maxVal - minVal);
                return newMin + ratio * abs(newMax - newMin);
            }

            float4 mixColors(float4 col1, float4 col2, float mixAmount)
            {
                return lerp(col2, col1, mixAmount);
            }

            float iridFunc(float x)
            {
                if (x < 0) x = 0;
                float result = pow(abs(x), _Iterations);
                return result;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 worldNormal = normalize(input.normalWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - input.positionWS);
                
                // Pulsing effect using time
                float pulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5; // Oscillates between 0 and 1
                float pulseModifier = 1.0 + (pulse - 0.5) * _PulseIntensity;
                
                // Iridescence calculation based on view angle
                float dotProduct = dot(worldNormal, viewDir);
                float iridVal = iridFunc(abs(dotProduct));
                
                // Mix between the three colors based on iridescence value with pulse
                float4 iridColor1 = mixColors(_ColorDirect, _ColorThird, iridVal);
                float pulsedIridescence = iridVal * _IridescenceStrength * pulseModifier;
                float4 iridColor = mixColors(_Color, iridColor1, pulsedIridescence);
                
                // Get main light
                Light mainLight = GetMainLight();
                float3 lightDir = mainLight.direction;
                float3 halfDir = normalize(viewDir + lightDir);
                
                // Diffuse lighting
                float NdotL = saturate(dot(worldNormal, lightDir));
                float3 diffuse = mainLight.color * NdotL;
                
                // Specular lighting with metallic and smoothness
                float NdotH = saturate(dot(worldNormal, halfDir));
                float roughness = 1.0 - _Glossiness;
                float specPower = exp2(10 * _Glossiness + 1);
                float3 specular = _SpecularColor.rgb * pow(NdotH, specPower) * _SpecularIntensity * _Metallic;
                
                // Fresnel effect enhanced for iridescence
                float fresnel = pow(1.0 - max(0.0, dot(viewDir, worldNormal)), 2.0);
                specular += _SpecularColor.rgb * fresnel * iridVal * _Metallic * _SpecularIntensity * mainLight.color;
                
                // Combine all lighting
                float3 lighting = diffuse + specular + unity_AmbientSky.rgb * 0.3;
                float3 finalColor = iridColor.rgb * lighting;
                
                return float4(finalColor, iridColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            float3 _LightDirection;

            float4 GetShadowPositionHClip(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));

            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
            #endif

                return positionCS;
            }

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = GetShadowPositionHClip(input);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }

            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
