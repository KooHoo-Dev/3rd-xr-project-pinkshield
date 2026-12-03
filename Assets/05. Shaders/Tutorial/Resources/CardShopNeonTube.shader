// 가게 정면 간판 네온관 (12-03 PC 타이틀 다듬기). 사각형 판(Quad) 위에 둥근 모서리 관 + 옅은 후광을 계산으로 그림.
// 차분하게: 최대 밝기 1 이하(블룸이 켜져 있어도 번지지 않게), 무지개 없이 한 색, 느린 숨쉬기(_Hum)만.
// _Lit(0~1)은 SignNeonGlow가 점등 곡선(NeonIgnition)대로 바꿈. Resources 폴더에 있어야 빌드에 포함됨 (Resources.Load).
Shader "CardShop/NeonTube"
{
    Properties
    {
        _Color ("Tube color", Color) = (1, 0.55, 0.75, 1)
        _Size ("Quad size (m)", Vector) = (3.44, 0.74, 0, 0)
        _Half ("Tube half extents (m)", Vector) = (1.6, 0.25, 0, 0)
        _Radius ("Corner radius (m)", Float) = 0.06
        _Tube ("Tube thickness (m)", Float) = 0.022
        _Glow ("Halo falloff (m)", Float) = 0.05
        _HaloStrength ("Halo strength", Range(0, 1)) = 0.32
        _Hum ("Breathing amount", Range(0, 0.2)) = 0.04
        _Lit ("Lit", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Neon"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Size;
                float4 _Half;
                float _Radius;
                float _Tube;
                float _Glow;
                float _HaloStrength;
                float _Hum;
                float _Lit;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            // 둥근 모서리 사각형까지 거리 (안 = 음수)
            float RoundBox(float2 p, float2 ext, float r)
            {
                float2 q = abs(p) - (ext - r);
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size.xy;
                float a = abs(RoundBox(p, _Half.xy, _Radius));
                float aa = fwidth(a) * 1.5 + 1e-5;
                float core = 1.0 - smoothstep(_Tube * 0.5, _Tube * 0.5 + aa, a);
                float halo = exp(-max(a - _Tube * 0.5, 0.0) / max(_Glow, 1e-4)) * _HaloStrength;

                // 느린 숨쉬기 (두 주기를 섞어 기계적이지 않게, 폭은 아주 작게)
                float hum = 1.0 - _Hum * (0.5 + 0.5 * sin(_Time.y * 1.3)) - _Hum * 0.5 * (0.5 + 0.5 * sin(_Time.y * 3.1 + 1.7));

                half3 hot = lerp(_Color.rgb, half3(1.0, 0.95, 0.97), 0.3); // 관 가운데는 조금 하얗게
                half3 rgb = (hot * core * 0.9 + _Color.rgb * halo * (1.0 - core)) * saturate(_Lit) * hum;
                return half4(min(rgb, 1.0), 1.0);
            }
            ENDHLSL
        }
    }
}
