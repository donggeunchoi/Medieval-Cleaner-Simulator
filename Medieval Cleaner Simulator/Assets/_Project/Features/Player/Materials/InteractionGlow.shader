Shader "Hidden/Medieval/InteractionGlow"
{
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
    }
    SubShader
    {
        ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct Vertex
            {
                float4 position : SV_POSITION;
                float depth : TEXCOORD0;
            };

            Vertex vert(float4 position : POSITION)
            {
                Vertex output;
                output.position = UnityObjectToClipPos(position);
                output.depth = -UnityObjectToViewPos(position).z;
                return output;
            }

            float frag(Vertex input) : SV_Target
            {
                float2 uv = input.position.xy / _ScreenParams.xy;
                float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                clip(scene + 0.004 - input.depth);
                return 1;
            }
            ENDCG
        }

        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;

        half blur(float2 uv, float2 stepUV)
        {
            half value = tex2D(_MainTex, uv).r * 0.2;
            [unroll] for (int i = 1; i <= 4; i++)
            {
                float2 delta = stepUV * i;
                value += (tex2D(_MainTex, uv + delta).r + tex2D(_MainTex, uv - delta).r) * (5 - i) * 0.04;
            }
            return value;
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            half frag(v2f_img input) : SV_Target
            {
                return blur(input.uv, float2(_MainTex_TexelSize.x * 2, 0));
            }
            ENDCG
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            sampler2D _ItemMask;
            half4 _GlowTint;
            half4 frag(v2f_img input) : SV_Target
            {
                half inside = tex2D(_ItemMask, input.uv).r;
                half halo = blur(input.uv, float2(0, _MainTex_TexelSize.y));
                half edge = saturate(halo * 2.8);
                return half4(lerp(_GlowTint.rgb, 1, edge * edge * 0.28), edge * (1 - inside));
            }
            ENDCG
        }
    }
}
