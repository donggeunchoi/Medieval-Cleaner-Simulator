Shader "Medieval/Landscape Parallax"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Continuous landscape", 2D) = "white" {}
        _Projection ("Far radius, ground Y, reference eye height, heading", Vector) = (75, -1.5, 6, 0.5)
        _Daylight ("Daylight, dusk, use scene sky, country sector", Vector) = (1, 0, 0, 0)
        [Toggle(_QUAY_WATER)] _QuayWater ("Water below the playable quay", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _QUAY_WATER
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Projection;
                float4 _Daylight;
                float _QuayWater;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.positionOS = positionOS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 eye = TransformWorldToObject(GetCameraPositionWS());
                float3 ray = normalize(input.positionOS - eye);
                #if defined(_QUAY_WATER)
                    float3 quayEye = eye;
                #endif
                // Compress horizontal travel in the painted landscape to limit oblique stretching near the windows.
                eye.xz *= 0.4;
                float r = _Projection.x;
                float horizontal = max(dot(ray.xz, ray.xz), 0.000001);
                float b = dot(eye.xz, ray.xz);
                float farT = (sqrt(max(0.0, b*b + horizontal * (r*r - dot(eye.xz, eye.xz)))) - b) / horizontal;
                // The floor meets the cylinder at a common position and UV on both sides of the shoreline.
                float groundT = max(0.001, eye.y - _Projection.y) / max(0.000001, -ray.y);
                float3 hit = eye + ray * min(max(0.0, farT), groundT);
                float3 view = normalize(hit - float3(0, _Projection.y + _Projection.z, 0));
                // Distant clouds respond to rotation alone. Keep the skyline attached to its terrain.
                view = normalize(lerp(view, ray, smoothstep(0.35, 0.85, view.y)));
                float bearing = atan2(view.x, view.z);
                float u = frac(bearing / TWO_PI + _Projection.w);
                if (_Daylight.w > 0.5)
                    u = 0.84 + 0.115 * cos(bearing);
                float2 uv = float2(u, view.y * 0.5 + 0.5);
                float2 dx = ddx(uv), dy = ddy(uv);
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                // Overlap the two painted endpoints so a full turn has no hard seam.
                const float overlap = 0.022;
                uv.x = overlap + u * (1.0 - overlap);
                dx.x *= 1.0 - overlap;
                dy.x *= 1.0 - overlap;
                half4 color = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, dx, dy);
                if (uv.x > 1.0 - overlap)
                {
                    half4 start = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv - float2(1.0 - overlap, 0), dx, dy);
                    color = lerp(color, start, smoothstep(1.0 - overlap, 1.0, uv.x));
                }
                if (_Daylight.z > 0.5)
                    clip(color.a - 0.94h);
                #if defined(_QUAY_WATER)
                    // Both the quay's water mesh and the panorama use this map-local sea level.
                    // Lock the close ripples to the water under the boats as the player walks.
                    float waterT = (quayEye.y + 0.91) / max(0.00001, -ray.y);
                    float2 waterXZ = quayEye.xz + ray.xz * waterT;
                    float nearWater = 1.0 - smoothstep(18.0, 46.0, length(waterXZ));
                    if (ray.y < 0 && nearWater > 0)
                    {
                        float2 tile = waterXZ * float2(0.074, 0.093);
                        tile.x += 0.13 * sin(tile.y * 1.7);
                        float2 mirrorUV = 1.0 - abs(frac(tile * 0.5) * 2.0 - 1.0);
                        // This rectangle contains only open water in the shared harbor painting.
                        float2 waterUV = float2(0.44, 0.32) + mirrorUV * float2(0.14, 0.10);
                        half3 closeWater = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, waterUV).rgb;
                        color.rgb = lerp(color.rgb, closeWater, nearWater);
                    }
                #endif
                half3 dusk = color.rgb * half3(1.04h, 0.73h, 0.53h) + half3(0.025h, 0.01h, 0);
                return half4(lerp(color.rgb, dusk, _Daylight.y), 1);
            }
            ENDHLSL
        }
    }
}
