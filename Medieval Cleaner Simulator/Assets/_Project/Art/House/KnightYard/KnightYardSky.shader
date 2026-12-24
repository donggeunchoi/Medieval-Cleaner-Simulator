Shader "Medieval/KnightYardSky"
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
                float3 sky = lerp(float3(0.80, 0.88, 0.95), float3(0.20, 0.43, 0.76), smoothstep(0, 0.6, height));
                // 지평선 가까이에서는 구름이 뭉개지므로 옅게 한다
                float2 plane = direction.xz / (height + 0.16);
                float cloud = Noise(plane * 1.7) * 0.5 + Noise(plane * 3.6 + 7) * 0.28 + Noise(plane * 7.9 + 3) * 0.14 + Noise(plane * 17) * 0.08;
                float cover = smoothstep(0.54, 0.72, cloud) * smoothstep(0.02, 0.2, height);
                sky = lerp(sky, lerp(float3(0.84, 0.88, 0.94), float3(1.0, 0.98, 0.94), smoothstep(0.54, 0.82, cloud)), cover * 0.85);
                float sun = saturate(dot(direction, normalize(float3(-0.55, 0.72, -0.62))));
                sky += float3(1, 0.86, 0.56) * pow(sun, 48) * 0.4;
                sky += smoothstep(0.9993, 0.9996, sun) * float3(1.4, 1.3, 1.0);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
