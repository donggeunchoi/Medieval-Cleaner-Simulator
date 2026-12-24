Shader "Medieval/RoyalPlazaSky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct SkyVertex
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            SkyVertex Vert(float3 _position : POSITION)
            {
                SkyVertex output;
                output.positionCS = TransformObjectToHClip(_position);
                output.direction = _position;
                return output;
            }

            float Hash(float2 _cell)
            {
                return frac(sin(dot(_cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 _point)
            {
                float2 cell = floor(_point);
                float2 blend = frac(_point);
                blend = blend * blend * (3 - 2 * blend);
                float low = lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x);
                float high = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), blend.x);
                return lerp(low, high, blend.y);
            }

            half4 Frag(SkyVertex _input) : SV_Target
            {
                float3 direction = normalize(_input.direction);
                float height = saturate(direction.y);
                float3 sky = lerp(float3(0.88, 0.90, 0.92), float3(0.27, 0.47, 0.74), smoothstep(0, 0.6, height));
                // 지평선 가까이에서는 구름이 뭉개지므로 옅게 한다
                float2 plane = direction.xz / (height + 0.16);
                float cloud = Noise(plane * 1.7) * 0.5 + Noise(plane * 3.6 + 7) * 0.28 + Noise(plane * 7.9 + 3) * 0.14 + Noise(plane * 17) * 0.08;
                float cover = smoothstep(0.45, 0.68, cloud) * smoothstep(0.02, 0.2, height);
                sky = lerp(sky, lerp(float3(1.0, 0.96, 0.89), float3(0.70, 0.74, 0.82), smoothstep(0.50, 0.80, cloud)), cover * 0.85);
                float sun = saturate(dot(direction, normalize(float3(0.56, 0.56, -0.66))));
                // 해의 반대편 하늘에 뜬 무지개. 왕궁 지붕 위로 보이도록 실제보다 조금 높게 둔다
                float bow = acos(clamp(dot(direction, normalize(float3(-0.42, -0.30, 0.86))), -1, 1)) * 57.29578;
                float band = saturate((bow - 47.0) / 4.5);
                float3 hues = saturate(float3(1.6 - abs(band - 0.95) * 3.6, 1.5 - abs(band - 0.52) * 4.2, 1.5 - abs(band - 0.14) * 4.0));
                float glow = smoothstep(0, 0.2, band) * smoothstep(1, 0.8, band) * smoothstep(0.03, 0.16, height) * smoothstep(0.62, 0.3, height);
                sky = lerp(sky, sky * 0.72 + hues * 0.42, glow * 0.62);
                sky += float3(1, 0.86, 0.56) * pow(sun, 48) * 0.4;
                sky += smoothstep(0.9993, 0.9996, sun) * float3(1.4, 1.3, 1.0);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
