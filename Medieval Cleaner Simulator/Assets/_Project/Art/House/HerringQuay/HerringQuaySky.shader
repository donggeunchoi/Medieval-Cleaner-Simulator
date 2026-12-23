Shader "Medieval/HerringQuaySky"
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

            half4 Frag(SkyVertex _input) : SV_Target
            {
                float3 direction = normalize(_input.direction);
                float height = saturate(direction.y);
                float3 sky = lerp(float3(1.0, 0.69, 0.43), float3(0.18, 0.5, 0.68), smoothstep(0, 0.54, height));
                float sun = saturate(dot(direction, normalize(float3(-0.54, 0.33, 1))));
                sky += float3(1, 0.62, 0.21) * pow(sun, 29) * 0.58;
                sky += smoothstep(0.99945, 0.99956, sun) * float3(1.5, 1.3, 0.78);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
