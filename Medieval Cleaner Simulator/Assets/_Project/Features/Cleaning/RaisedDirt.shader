Shader "Medieval/RaisedDirt"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        [NoScaleOffset] _DirtNormal ("Dirt Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,2)) = 1
        _Opacity ("Opacity", Range(0,1)) = 1
        _Gloss ("Gloss", Range(0,1)) = 0
        _LampLight ("Lamp Light", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_DirtNormal);
            SAMPLER(sampler_DirtNormal);
            half _NormalStrength;
            half _Opacity;
            half _Gloss;
            half _LampLight;
            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                half3 tint : TEXCOORD3;
            };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = input.uv;
                output.tint = input.tint.rgb;
                return output;
            }
            // 밀가루처럼 밝은 오염은 실내등을 받지 않으면 하늘빛만 남아 물처럼 파랗게 보인다.
            half3 LampLight(Varyings input, half3 normal)
            {
                half3 lamps = 0;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, input.world);
                    lamps += lamp.color * lamp.distanceAttenuation * saturate(dot(normal, lamp.direction));
                LIGHT_LOOP_END
                #endif
                return lamps * _LampLight;
            }
            half4 frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // 접선이 없는 메시도 표면 UV 방향으로 요철을 적용한다.
                half3 baseNormal = normalize(input.normal);
                half3 detail = SAMPLE_TEXTURE2D(_DirtNormal, sampler_DirtNormal, input.uv).xyz * 2.0h - 1.0h;
                float3 dx = ddx(input.world);
                float3 dy = ddy(input.world);
                float2 du = ddx(input.uv);
                float2 dv = ddy(input.uv);
                float3 perpendicularX = cross(dy, baseNormal);
                float3 perpendicularY = cross(baseNormal, dx);
                float3 tangent = perpendicularX * du.x + perpendicularY * dv.x;
                float3 bitangent = perpendicularX * du.y + perpendicularY * dv.y;
                float strength = rsqrt(max(1e-20, max(dot(tangent, tangent), dot(bitangent, bitangent))));
                float3 slope = (tangent * detail.x + bitangent * detail.y) * strength;
                half3 normal = normalize(baseNormal * max(0.2h, detail.z) + slope * (_NormalStrength * _Opacity));
                Light light = GetMainLight(TransformWorldToShadowCoord(input.world));
                half3 lit = light.color * saturate(dot(normal, light.direction)) * light.shadowAttenuation + SampleSH(normal) + LampLight(input, normal);
                // 잉크와 비늘처럼 젖거나 반들거리는 표면만 반사광을 더한다.
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                half shine = pow(saturate(dot(normal, normalize(light.direction + view))), 60) * _Gloss * light.shadowAttenuation;
                half rim = pow(1 - saturate(dot(normal, view)), 4) * _Gloss;
                half3 result = color.rgb * input.tint * lit + light.color * shine + SampleSH(reflect(-view, normal)) * rim;
                return half4(result, color.a * _Opacity);
            }
            ENDHLSL
        }
    }
}
