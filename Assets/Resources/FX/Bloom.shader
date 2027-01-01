// 밝은 부분(탄, 폭발, 레이저)이 은은하게 번지게 하는 화면 효과. PC에서만 쓴다 (Feel/Bloom.cs)
Shader "Hidden/Space/Bloom"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _BloomTex;
    float4 _MainTex_TexelSize;
    half _Threshold, _Knee, _Intensity, _Vignette;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    half3 box(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        half3 s = tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb;
        return s * 0.25;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: 밝은 부분만 남기며 절반 크기로
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                half3 c = box(i.uv, 1);
                half b = max(c.r, max(c.g, c.b));
                half soft = clamp(b - _Threshold + _Knee, 0, 2 * _Knee);
                soft = soft * soft / (4 * _Knee + 1e-4);
                half k = max(soft, b - _Threshold) / max(b, 1e-4);
                return half4(c * k, 1);
            }
            ENDCG
        }

        // 1: 절반 크기로 줄이며 흐리게
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target { return half4(box(i.uv, 1), 1); }
            ENDCG
        }

        // 2: 키우면서 더하기
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target { return half4(box(i.uv, 0.5), 1); }
            ENDCG
        }

        // 3: 원래 화면에 얹고 가장자리를 살짝 어둡게
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                float2 uv = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
                #endif
                c.rgb += tex2D(_BloomTex, uv).rgb * _Intensity;
                float2 d = i.uv - 0.5;
                c.rgb *= 1 - _Vignette * saturate(dot(d, d) * 2.2 - 0.25);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
