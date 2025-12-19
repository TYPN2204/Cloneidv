Shader "Custom/BlurEdgeShader"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Range(0, 15)) = 1
        _ShadowColor ("Shadow Color", Color) = (0,0,0,0.5)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _ShadowColor;
            float _BlurSize;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float4 color = tex2D(_MainTex, uv);

                // Tạo hiệu ứng blur bằng cách lấy mẫu xung quanh
                float4 blurColor = 0;
                float2 offset = _BlurSize * 0.002; // Điều chỉnh kích thước mờ

                // Lấy mẫu 8 hướng xung quanh
                blurColor += tex2D(_MainTex, uv + float2(-offset.x, -offset.y));
                blurColor += tex2D(_MainTex, uv + float2( offset.x, -offset.y));
                blurColor += tex2D(_MainTex, uv + float2(-offset.x,  offset.y));
                blurColor += tex2D(_MainTex, uv + float2( offset.x,  offset.y));

                blurColor += tex2D(_MainTex, uv + float2(-offset.x, 0));
                blurColor += tex2D(_MainTex, uv + float2( offset.x, 0));
                blurColor += tex2D(_MainTex, uv + float2(0, -offset.y));
                blurColor += tex2D(_MainTex, uv + float2(0,  offset.y));

                blurColor /= 20.0;

                // Tô màu bóng với độ trong suốt
                float alpha = blurColor.a * color.a;
                return float4(_ShadowColor.rgb, alpha);
            }
            ENDCG
        }
    }
}
