// 필살기 레이저: 도트 단위로 끊어 그리는 흐르는 광선.
// 사각형 하나에 총구(왼쪽)에서 끝(오른쪽)까지 그리고, 길이·굵기·흐름은 LaserBeam.cs가 매 프레임 넘겨준다.
Shader "Space/LaserBeam"
{
    Properties
    {
        _Edge ("Edge", Color) = (0.847, 0.263, 0.039, 0.85)
        _Outer ("Outer", Color) = (1, 0.478, 0.071, 1)
        _Middle ("Middle", Color) = (1, 0.706, 0.165, 1)
        _Inner ("Inner", Color) = (1, 0.878, 0.416, 1)
        _Core ("Core", Color) = (1, 0.984, 0.902, 1)
        _Glow ("Glow", Color) = (1, 0.45, 0.1, 0.4)
        _Dot ("Dot Size (world)", Float) = 0.0219
        _Radius ("Radius (dots)", Float) = 21

        [HideInInspector] _Size ("Quad Size", Vector) = (14, 3.2, 0, 0)
        [HideInInspector] _Margin ("Margin", Float) = 1
        [HideInInspector] _Head ("Head", Float) = 12
        [HideInInspector] _Tail ("Tail", Float) = 0
        [HideInInspector] _TailTaper ("Tail Taper (dots)", Float) = 26
        [HideInInspector] _Power ("Power", Float) = 1
        [HideInInspector] _Flare ("Flare", Float) = 1
        [HideInInspector] _Flow ("Flow", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        // 알파를 0으로 내보내면 가산(빛 번짐), 1이면 불투명한 도트
        Blend One OneMinusSrcAlpha
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Edge, _Outer, _Middle, _Inner, _Core, _Glow;
            float _Dot, _Radius;
            float4 _Size;
            float _Margin, _Head, _Tail, _TailTaper, _Power, _Flare, _Flow;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float hash2(float a, float b) { return frac(sin(a * 12.9898 + b * 78.233) * 43758.5453); }

            // 끝을 둥글게 (0 = 끝점, 1 = 원래 굵기)
            float roundEnd(float distance, float length)
            {
                float k = 1 - saturate(distance / max(1, length));
                return sqrt(saturate(1 - k * k));
            }

            fixed4 opaque(fixed4 c) { return fixed4(c.rgb * c.a, c.a); }

            fixed4 frag(v2f i) : SV_Target
            {
                // 총구 기준 좌표를 도트 단위로 끊음 (x = 앞으로, y = 옆으로)
                float x = floor((i.uv.x * _Size.x - _Margin) / _Dot);
                float y = floor((i.uv.y - 0.5) * _Size.y / _Dot) + 0.5;
                float ay = abs(y);
                float side = y > 0 ? 1 : 0;

                float flow = floor(_Flow / _Dot);
                float fromTail = x - _Tail / _Dot;
                float toHead = _Head / _Dot - x;
                if (fromTail < 0 || toHead < 0) return 0;

                // 가장자리 출렁임: 4도트 단위 무늬가 앞으로 흘러감 (좌우 모양이 다르게)
                float k = floor((x - flow) / 4) * 4;
                float wobble = 1.7 * sin(k * 0.11 + side * 0.9)
                             + 1.4 * sin(k * 0.047 + 1.7 + side * 0.5)
                             + (hash2(k, side * 57) - 0.5) * 2.4;
                // 앞으로 달려가는 굵은 마디
                float pulse = (frac((x - flow * 1.15) / 210) - 0.5) * 7;
                float r = _Radius + wobble + 4 * exp(-pulse * pulse);

                float flare = 13 * _Flare * pow(saturate(1 - fromTail / 46), 1.5);
                float shape = roundEnd(fromTail, _TailTaper) * roundEnd(toHead, 70);
                r = (r + flare) * shape * _Power;

                float a = ay / max(r, 0.001);
                if (a < 1)
                {
                    // 안쪽으로 갈수록 밝은 겹. 줄무늬가 빠르게 흘러 에너지가 뻗는 느낌
                    float row = floor(ay / 2) + side * 40;
                    float speed = 1.25 + hash(row) * 0.5;
                    float cell = (x - flow * speed + hash(row + 9) * 97) / 26;
                    float streak = hash2(floor(cell), row) > 0.74 && frac(cell) < 0.7 ? 1 : 0;

                    if (a < 0.24) return opaque(_Core);
                    if (a < 0.42) return opaque(streak > 0 ? _Core : _Inner);
                    if (a < 0.62) return opaque(streak > 0 ? _Inner : _Middle);
                    if (a < 0.83) return opaque(streak > 0 ? _Middle : _Outer);
                    return opaque(_Edge);
                }

                // 옆으로 튀는 불티: 줄마다 다른 속도로 흘러감
                float sparkRow = floor(ay / 3);
                if (sparkRow > 8 && sparkRow < 16 && toHead > 30 && fromTail > 12)
                {
                    float id = sparkRow + side * 31;
                    float cell = (x - flow * (0.65 + hash(id) * 0.55)) / 34;
                    float h = hash2(floor(cell), id);
                    if (h > lerp(1, 0.86, saturate(_Power)) && frac(cell) * 34 < 2 + hash(h * 91) * 5 && frac(ay / 3) < 0.67)
                        return opaque(h > 0.95 ? _Inner : (h > 0.9 ? _Middle : _Outer));
                }

                // 빛 번짐: 출렁임 없이 매끈하게, 양 끝은 둥글게 모임
                float body = (_Radius + flare) * shape * _Power;
                float spread = (34 * _Power + 4) * roundEnd(fromTail, _TailTaper * 0.5 + 40) * roundEnd(toHead, 90);
                float g = saturate(1 - (ay - body * 0.8) / max(spread, 0.001));
                g *= g * saturate(_Power * 1.4);
                return fixed4(_Glow.rgb * (_Glow.a * g), 0);
            }
        ENDCG
        }
    }
}
