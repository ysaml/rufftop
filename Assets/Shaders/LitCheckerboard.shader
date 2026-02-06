Shader "Custom/LitTwoColorChecker_Shadows"
{
    Properties
    {
        _ColorA ("Color A", Color) = (1,1,1,1)
        _ColorB ("Color B", Color) = (0,0,0,1)
        _Density ("Density", Range(0.1, 10)) = 1.0
        _Sharpness ("Triplanar Sharpness", Range(1, 64)) = 8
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
            
            // 1. Required Keywords for Shadows
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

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
                // 2. Added to pass shadow coordinates
                float4 shadowCoord : TEXCOORD3; 
            };

            float4 _ColorA;
            float4 _ColorB;
            float _Density;
            float _Sharpness;

            float GetCheckerValue(float2 uv) {
                float2 c = floor(uv * _Density) / 2;
                return frac(c.x + c.y) * 2;
            }

            Varyings vert (Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                
                output.positionCS = posInputs.positionCS;
                output.worldPos = posInputs.positionWS;
                output.worldNormal = TransformObjectToWorldNormal(input.normalOS);
                
                // 3. Calculate shadow coordinates in the vertex shader
                output.shadowCoord = GetShadowCoord(posInputs);
                
                return output;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 normal = normalize(i.worldNormal);
                float3 blending = pow(abs(normal), _Sharpness);
                blending /= (blending.x + blending.y + blending.z);

                float xCheck = GetCheckerValue(i.worldPos.zy);
                float yCheck = GetCheckerValue(i.worldPos.xz);
                float zCheck = GetCheckerValue(i.worldPos.xy);

                float finalCheckValue = xCheck * blending.x + yCheck * blending.y + zCheck * blending.z;
                float3 baseAlbedo = lerp(_ColorA.rgb, _ColorB.rgb, step(0.5, finalCheckValue));

                // 4. Lighting + Shadow Attenuation
                // GetMainLight(shadowCoords) fetches the shadow data for this pixel
                Light mainLight = GetMainLight(i.shadowCoord);
                
                // mainLight.shadowAttenuation is 0.0 in shadow, 1.0 in light
                float shadow = mainLight.shadowAttenuation;
                
                float3 ambient = SampleSH(normal);
                float lightIntensity = saturate(dot(normal, mainLight.direction));
                
                // Multiply light by shadow
                float3 diffuseLight = mainLight.color * (lightIntensity * shadow);
                float3 finalRGB = baseAlbedo * (diffuseLight + ambient);

                return float4(finalRGB, 1.0);
            }
            ENDHLSL
        }
    }
}