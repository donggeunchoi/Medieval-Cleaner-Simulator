Shader "Medieval/MonasteryApiarySky"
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
                float2 part = frac(_point);
                part = part * part * (3 - 2 * part);
                float low = lerp(Hash(cell), Hash(cell + float2(1, 0)), part.x);
                float high = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), part.x);
                return lerp(low, high, part.y);
            }

            half4 Frag(SkyVertex _input) : SV_Target
            {
                float3 direction = normalize(_input.direction);
                float height = saturate(direction.y);
                float3 sky = lerp(float3(0.98, 0.84, 0.6), float3(0.2, 0.48, 0.76), smoothstep(0, 0.5, height));
                // 해의 방향은 MonasteryApiaryField의 Afternoon sun과 같다
                float sun = saturate(dot(direction, normalize(float3(-0.55, 0.6, -0.5))));
                sky += float3(1, 0.66, 0.3) * pow(sun, 24) * 0.4;
                sky += smoothstep(0.9994, 0.99955, sun) * float3(1.4, 1.2, 0.8);
                // 지평선 가까이에서 구름이 늘어지지 않게 분모에 여유를 둔다
                float2 plane = direction.xz / (height + 0.16) * 1.5;
                float cloud = Noise(plane) * 0.55 + Noise(plane * 2.1 + 7) * 0.28 + Noise(plane * 4.3 + 3) * 0.17;
                float cover = smoothstep(0.52, 0.72, cloud) * smoothstep(0.03, 0.16, height);
                sky = lerp(sky, lerp(float3(0.9, 0.8, 0.72), float3(1.05, 0.99, 0.9), smoothstep(0.55, 0.8, cloud)), cover * 0.85);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
