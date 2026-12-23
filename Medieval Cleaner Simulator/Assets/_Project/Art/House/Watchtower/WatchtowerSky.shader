Shader "Medieval/WatchtowerSky"
{
    Properties
    {
        _MoonDirection ("Moon direction", Vector) = (0.34, 0.49, 0.8, 0)
    }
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

            float4 _MoonDirection;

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

            float Hash(float3 _cell)
            {
                _cell = frac(_cell * 0.3183099 + 0.1);
                _cell *= 17.0;
                return frac(_cell.x * _cell.y * _cell.z * (_cell.x + _cell.y + _cell.z));
            }

            float Noise(float3 _point)
            {
                float3 cell = floor(_point);
                float3 f = frac(_point);
                f = f * f * (3.0 - 2.0 * f);
                float4 low = float4(Hash(cell), Hash(cell + float3(1, 0, 0)), Hash(cell + float3(0, 1, 0)), Hash(cell + float3(1, 1, 0)));
                float4 high = float4(Hash(cell + float3(0, 0, 1)), Hash(cell + float3(1, 0, 1)), Hash(cell + float3(0, 1, 1)), Hash(cell + float3(1, 1, 1)));
                float4 mixed = lerp(low, high, f.z);
                float2 row = lerp(mixed.xz, mixed.yw, f.x);
                return lerp(row.x, row.y, f.y);
            }

            half4 Frag(SkyVertex _input) : SV_Target
            {
                float3 direction = normalize(_input.direction);
                float height = saturate(direction.y);
                float3 sky = lerp(float3(0.10, 0.15, 0.27), float3(0.012, 0.022, 0.065), smoothstep(0, 0.62, height));
                float3 moonDirection = normalize(_MoonDirection.xyz);
                float toward = saturate(dot(direction, moonDirection));

                // 칸마다 별 하나를 놓고 셋 중 하나만 켠다
                float3 grid = direction * 62.0;
                float3 cell = floor(grid);
                float seed = Hash(cell);
                float3 offset = frac(grid) - 0.5 - (float3(Hash(cell + 7.0), Hash(cell + 13.0), Hash(cell + 29.0)) - 0.5) * 0.6;
                float star = smoothstep(0.11, 0.0, length(offset)) * step(0.72, seed) * (0.35 + 0.65 * Hash(cell + 41.0));
                sky += float3(0.85, 0.92, 1.0) * star * smoothstep(0.02, 0.25, height) * (1.0 - smoothstep(0.96, 0.995, toward));

                // 달무리와 보름달
                sky += float3(0.36, 0.48, 0.72) * (pow(toward, 14) * 0.22 + pow(toward, 160) * 0.5);
                float disc = smoothstep(0.99885, 0.99900, toward);
                float3 side = normalize(cross(float3(0, 1, 0), moonDirection));
                float2 face = float2(dot(direction, side), dot(direction, cross(moonDirection, side))) * 22.0;
                float spots = smoothstep(0.42, 0.75, Noise(float3(face * 2.6, 3.0)));
                float3 moon = lerp(float3(1.0, 0.97, 0.86), float3(0.74, 0.76, 0.76), spots * 0.6);

                // 달을 스치는 옅은 구름
                float2 drift = direction.xz / max(direction.y + 0.18, 0.05);
                float cloud = Noise(float3(drift * float2(1.6, 3.4), 1.0)) * 0.6 + Noise(float3(drift * float2(4.2, 8.0), 5.0)) * 0.4;
                cloud = smoothstep(0.52, 0.86, cloud) * smoothstep(0.02, 0.2, height) * 0.55;
                sky = lerp(sky, moon * 1.25, disc);
                sky = lerp(sky, float3(0.09, 0.13, 0.22) + float3(0.34, 0.42, 0.56) * pow(toward, 9) * 0.8, cloud);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
