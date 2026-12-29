Shader "Medieval/Window Parallax"
{
    Properties
    {
        [NoScaleOffset] _Hills ("Hills and sky", 2D) = "black" {}
        [NoScaleOffset] _Village ("Cottage and lanterns", 2D) = "black" {}
        [NoScaleOffset] _Bank ("River and willows", 2D) = "black" {}
        _Distances ("Bank, village and hills distance (m)", Vector) = (20, 50, 250, 0)
        _Mapping ("Forward U, horizon V, vertical scale, centre setback (m)", Vector) = (0.346889, 0.365, 0.9562, 10.4)
        [NoScaleOffset] _Buildings ("Nearer buildings", 2D) = "black" {}
        [NoScaleOffset] _Details ("Stalls, boats and trees", 2D) = "black" {}
        _Daylight ("Daylight, dusk, use scene sky, country sector", Vector) = (0, 0, 0, 0)
        _LocalOffset ("Mesh origin relative to centre window (m)", Vector) = (0, 0, 0, 0)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Hills); SAMPLER(sampler_Hills);
            TEXTURE2D(_Village); SAMPLER(sampler_Village);
            TEXTURE2D(_Bank); SAMPLER(sampler_Bank);
            TEXTURE2D(_Buildings); SAMPLER(sampler_Buildings);
            TEXTURE2D(_Details); SAMPLER(sampler_Details);
            CBUFFER_START(UnityPerMaterial)
                float4 _Distances;
                float4 _Mapping;
                float4 _LocalOffset;
                float4 _Daylight;
            CBUFFER_END


            struct Varyings
            {
                float4 clipPosition : SV_POSITION;
                float3 aperture : TEXCOORD0;
                float3 sightline : TEXCOORD1;
            };

            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings output;
                output.clipPosition = TransformObjectToHClip(vertex);
                output.aperture = vertex + _LocalOffset.xyz;
                output.sightline = vertex - TransformWorldToObject(GetCameraPositionWS());
                return output;
            }

            // Intersect concentric cylinders in cottage coordinates so adjacent walls share a horizon.
            float2 PanoramaUV(float3 aperture, float3 ray, float depth)
            {
                float2 origin = aperture.xz + float2(0, _Mapping.w);
                float radius = depth + _Mapping.w;
                float projection = dot(origin, ray.xz);
                float travel = sqrt(max(0, projection * projection + radius * radius - dot(origin, origin))) - projection;
                float2 hit = origin + ray.xz * travel;
                float u = atan2(hit.x, hit.y) / TWO_PI + _Mapping.x;
                // The border fort looks onto fields on both sides of the ridge.
                if (_Daylight.w > 0.5)
                    u = 0.84 + 0.115 * cos((u - _Mapping.x) * TWO_PI);
                float v = _Mapping.y + (aperture.y + ray.y * travel) * _Mapping.z / depth;
                return float2(u, v);
            }

            half4 SamplePanorama(TEXTURE2D_PARAM(panorama, panoramaSampler), float2 uv)
            {
                // Across the rear seam, use the short wrapped distance for mip selection.
                float2 dx = ddx(uv);
                float2 dy = ddy(uv);
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                return SAMPLE_TEXTURE2D_GRAD(panorama, panoramaSampler, uv, dx, dy);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = input.sightline / max(length(input.sightline.xz), 0.0001);
                half3 hills = SamplePanorama(TEXTURE2D_ARGS(_Hills, sampler_Hills), PanoramaUV(input.aperture, ray, _Distances.z)).rgb;
                half4 village = SamplePanorama(TEXTURE2D_ARGS(_Village, sampler_Village), PanoramaUV(input.aperture, ray, _Distances.y));
                float2 bankUV = PanoramaUV(input.aperture, ray, _Distances.x);
                // Below the panoramic strip, continue the lowest water ripples when looking down.
                const float waterStrip = 0.12;
                if (_Daylight.x < 0.5 && bankUV.y < 0)
                    bankUV.y = waterStrip * (1 - abs(frac(-bankUV.y / (2 * waterStrip)) * 2 - 1));
                half4 bank = SamplePanorama(TEXTURE2D_ARGS(_Bank, sampler_Bank), bankUV);
                half3 landscape = lerp(lerp(hills, village.rgb, village.a), bank.rgb, bank.a);
                if (_Daylight.x > 0.5)
                {
                    float buildingDepth = lerp(_Distances.x, _Distances.y, 0.54);
                    float detailDepth = lerp(_Distances.x, _Distances.y, 0.22);
                    half4 buildings = SamplePanorama(TEXTURE2D_ARGS(_Buildings, sampler_Buildings), PanoramaUV(input.aperture, ray, buildingDepth));
                    half4 details = SamplePanorama(TEXTURE2D_ARGS(_Details, sampler_Details), PanoramaUV(input.aperture, ray, detailDepth));
                    float skyV = PanoramaUV(input.aperture, ray, _Distances.z).y;
                    hills = lerp(hills, half3(0.54h, 0.69h, 0.82h), smoothstep(0.93, 1.18, skyV));
                    landscape = lerp(hills, village.rgb, village.a);
                    landscape = lerp(landscape, buildings.rgb, buildings.a);
                    landscape = lerp(landscape, details.rgb, details.a);
                    landscape = lerp(landscape, bank.rgb, bank.a);
                    // Preserve the plaza rainbow and harbor sunset above the landscape.
                    if (_Daylight.z > 0.5)
                        clip(max(max(village.a, bank.a), max(buildings.a, details.a)) - 0.5h);
                    half3 dusk = landscape * half3(1.04h, 0.73h, 0.53h) + half3(0.025h, 0.01h, 0);
                    return half4(lerp(landscape, dusk, _Daylight.y), 1);
                }
                // Neutralize the blue cast in moonlit areas; retain the warm lanterns.
                half blueExcess = max(landscape.b - landscape.r, 0.0h);
                return half4(landscape + blueExcess * half3(0.57h, 0.25h, -0.32h), 1);
            }
            ENDHLSL
        }
    }
}
