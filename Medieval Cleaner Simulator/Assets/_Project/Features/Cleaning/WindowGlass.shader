Shader "Medieval/WindowGlass"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        [NoScaleOffset] _DirtNormal ("Dirt Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,2)) = 1
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _DirtNormal;
            half _NormalStrength;
            half _CleanAlpha;
            half _Opacity;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.uv = vertex.xy + 0.5;
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv);
                // 유리 본래 색은 유지하고 남은 오염에만 표면의 명암을 입힌다.
                half3 normal = tex2D(_DirtNormal, input.uv).xyz * 2.0h - 1.0h;
                half cover = saturate((color.a - _CleanAlpha) * 8.0h) * _Opacity;
                half relief = dot(normal.xy, half2(-0.52h, 0.68h)) + 0.25h * (normal.z - 1.0h);
                color.rgb *= max(0.2h, 1.0h + relief * cover * _NormalStrength);
                color.a *= _Opacity;
                return color;
            }
            ENDCG
        }
    }
}
