Shader "Hidden/Medieval/MessOutline"
{
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
        _CleanAlpha ("Clean Alpha", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        sampler2D _MainTex;

        struct Varyings
        {
            float4 position : SV_POSITION;
            float2 uv : TEXCOORD0;
            float depth : TEXCOORD1;
        };

        Varyings vert(float4 position : POSITION, float2 uv : TEXCOORD0)
        {
            Varyings output;
            output.position = UnityObjectToClipPos(position);
            output.uv = uv;
            output.depth = -UnityObjectToViewPos(position).z;
            return output;
        }

        // R은 눈에 보이는 부분, G는 가려진 부분까지 포함한 전체 모양이다.
        // 둘을 나눠 두어야 손에 든 도구나 가구가 앞을 가려도 그 윤곽을 따라 선이 생기지 않는다.
        half4 coverage(Varyings input)
        {
            float2 uv = input.position.xy / _ScreenParams.xy;
            float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
            return half4(step(input.depth, scene + 0.004), 1, 0, 0);
        }
        ENDCG

        Pass
        {
            Name "Solid"
            BlendOp Max
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings input) : SV_Target
            {
                return coverage(input);
            }
            ENDCG
        }

        Pass
        {
            Name "Painted"
            BlendOp Max
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // 닦인 표면의 투명도. 0보다 크면 유리다.
            half _CleanAlpha;
            // 흩어진 알갱이를 한 묶음으로 뭉뚱그리는 반지름. 오염 면의 폭에 대한 비율이다.
            static const float gather = 0.045;
            static const half density = 0.1;
            static const int samples = 16;
            // 창틀이 유리 앞으로 나올 수 있는 거리(m)
            static const float frameDepth = 0.3;

            half dirt(float2 uv)
            {
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).a;
            }

            half4 frag(Varyings input) : SV_Target
            {
                if (_CleanAlpha > 0)
                {
                    // 닦은 자리마다 선이 생기지 않도록 얼룩이 아니라 유리 전체를 한 모양으로 본다.
                    // 유리 가장자리는 창틀 뒤에 있으므로 창틀 안쪽으로 보이는 만큼을 유리의 모양으로 본다.
                    // 더 앞에 있는 손과 도구는 모양에 넣지 않는다.
                    float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, input.position.xy / _ScreenParams.xy));
                    half4 glass = coverage(input);
                    glass.g = max(glass.r, step(frameDepth, input.depth - scene));
                    return glass;
                }
                half sum = 0;
                [unroll] for (int i = 0; i < samples; i++)
                {
                    float2 direction;
                    sincos(i * 2.39996, direction.y, direction.x);
                    sum += dirt(input.uv + direction * gather * sqrt((i + 0.5) / samples));
                }
                clip(sum / samples - density);
                return coverage(input);
            }
            ENDCG
        }

        Pass
        {
            Name "Shrink"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 _MainTex_TexelSize;

            // 거미줄처럼 가는 실도 놓치지 않도록 4×4 픽셀의 최댓값을 남긴다.
            half4 frag(v2f_img input) : SV_Target
            {
                half2 found = 0;
                [unroll] for (int y = 0; y < 4; y++)
                {
                    [unroll] for (int x = 0; x < 4; x++)
                    {
                        found = max(found, tex2Dlod(_MainTex, float4(input.uv + (float2(x, y) - 1.5) * _MainTex_TexelSize.xy, 0, 0)).rg);
                    }
                }
                return half4(found, 0, 0);
            }
            ENDCG
        }

        Pass
        {
            Name "Fill"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            // 메울 틈의 폭. 화면 높이에 대한 비율이다.
            float _Gap;
            static const int directions = 16;
            static const int steps = 24;
            static const int surrounded = 12;

            half2 reaches(float2 uv, int direction)
            {
                float2 heading;
                sincos(direction * UNITY_TWO_PI / directions, heading.y, heading.x);
                heading *= float2(_ScreenParams.y / _ScreenParams.x, 1) * _Gap / steps;
                [loop] for (int i = 1; i <= steps; i++)
                {
                    half2 found = tex2Dlod(_MainTex, float4(uv + heading * i, 0, 0)).rg;
                    if (found.g > 0.5)
                    {
                        return half2(step(0.5, found.r), 1);
                    }
                }
                return 0;
            }

            // 대부분의 방향이 같은 물건으로 막힌 빈틈을 안쪽으로 본다.
            half4 frag(v2f_img input) : SV_Target
            {
                half4 mask = tex2Dlod(_MainTex, float4(input.uv, 0, 0));
                if (mask.g > 0.5)
                {
                    return mask;
                }
                half2 hits = 0;
                [loop] for (int i = 0; i < 4; i++)
                {
                    hits += reaches(input.uv, i * 4);
                }
                // 화면 대부분은 여기서 끝난다.
                if (hits.g < 2)
                {
                    return mask;
                }
                // 앞에서 검사한 네 축 사이의 세 방향씩, 기존 순서대로 검사한다.
                [loop] for (int j = 1; j < directions; j += 4)
                {
                    hits += reaches(input.uv, j);
                    hits += reaches(input.uv, j + 1);
                    hits += reaches(input.uv, j + 2);
                }
                // 메운 곳은 둘레가 보이면 보이는 곳으로 친다.
                return hits.g >= surrounded ? half4(hits.r * 2 >= hits.g, 1, 0, 0) : mask;
            }
            ENDCG
        }

        Pass
        {
            Name "Line"
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 _MainTex_TexelSize;
            half4 _LineTint;
            // 1080p 화면 기준 픽셀
            float _LineWidth;

            half4 frag(v2f_img input) : SV_Target
            {
                half shape = 0;
                half visible = 0;
                [unroll] for (int y = -1; y <= 1; y++)
                {
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        half2 mask = tex2D(_MainTex, input.uv + float2(x, y) * _MainTex_TexelSize.xy).rg;
                        shape += mask.g / 9;
                        visible = max(visible, mask.r);
                    }
                }
                float away = abs(shape - 0.5) / max(fwidth(shape), 0.0001);
                float reach = _LineWidth * _ScreenParams.y / 1080 * 0.5;
                half edge = saturate(reach + 0.5 - away) * saturate(_LineWidth);
                return half4(_LineTint.rgb, _LineTint.a * edge * step(0.5, visible));
            }
            ENDCG
        }
    }
}
