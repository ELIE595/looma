// LOOMA — chute d'eau : eau turquoise transparente, bandes d'écume qui défilent vers le bas.
// Le même shader sert au disque d'écume au pied de la cascade (_Disc = 1 : l'écume s'écarte du centre).
Shader "LOOMA/Waterfall"
{
    Properties
    {
        _BaseColor ("Eau", Color) = (0.30, 0.80, 0.82, 0.55)
        _FoamColor ("Écume", Color) = (0.96, 1.0, 1.0, 1.0)
        _Speed ("Vitesse de chute", Float) = 1.6
        _Foam ("Quantité d'écume", Range(0, 1)) = 0.5
        _BottomFoam ("Écume en bas", Range(0, 1)) = 0.7
        _Disc ("Disque d'écume (0/1)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Waterfall"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FoamColor;
                float _Speed;
                half _Foam;
                half _BottomFoam;
                float _Disc;
            CBUFFER_END
            float _LoomaImmersion; // 1 = vue immersive : cascade vue de près, en filets clairs (0 ailleurs, rien ne change)

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                // léger frémissement de la nappe d'eau (pas sur le disque)
                p += v.normalOS * (sin(_Time.y * 7.0 + v.uv.y * 18.0 + v.uv.x * 5.0) * 0.012) * (1.0 - _Disc);
                VertexPositionInputs pos = GetVertexPositionInputs(p);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 q, q2;
                float along, edge;
                if (_Disc > 0.5)
                {
                    float2 p = i.uv * 2.0 - 1.0;
                    float r = length(p);
                    float2 d = p / max(r, 1e-3);
                    q = p * 5.0 - d * t * 0.6;
                    q2 = p * 11.0 - d * t * 1.1 + 7.0;
                    along = r;                                   // 0 au centre, 1 au bord
                    edge = 1.0 - smoothstep(0.55, 1.0, r);       // s'efface vers le bord
                }
                else
                {
                    q = float2(i.uv.x * 6.0, i.uv.y * 5.0 - t);
                    q2 = float2(i.uv.x * 14.0 + 3.0, i.uv.y * 12.0 - t * 1.7);
                    along = i.uv.y;                              // 0 en haut, 1 en bas
                    float across = abs(i.uv.x * 2.0 - 1.0);
                    edge = (1.0 - smoothstep(0.78, 1.0, across)) * smoothstep(0.0, 0.06, along);
                }

                float streak = Noise(q) * 0.6 + Noise(q2) * 0.4;
                if (_Disc < 0.5 && _LoomaImmersion > 0.0)
                {
                    // filets : du bruit très étiré vers le bas, qui s'écarte et s'effiloche en tombant
                    float x = i.uv.x + (Noise(float2(i.uv.x * 5.0, i.uv.y * 2.0 - t * 0.5)) - 0.5) * 0.10 * i.uv.y;
                    float threads = Noise(float2(x * 26.0, i.uv.y * 1.6 - t)) * 0.6 + Noise(float2(x * 58.0 + 9.0, i.uv.y * 3.0 - t * 1.5)) * 0.4;
                    streak = lerp(streak, threads + 0.12, _LoomaImmersion);
                    float ragged = Noise(float2(i.uv.x * 14.0, i.uv.y * 5.0 - t)) * 0.30;
                    float side = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                    edge *= lerp(1.0, smoothstep(ragged * 0.6, ragged + 0.16, side), _LoomaImmersion);
                }
                float foam = smoothstep(0.62 - _Foam * 0.35, 0.86, streak);
                if (_Disc > 0.5) foam = saturate(foam + (1.0 - smoothstep(0.0, 0.55, along)) * 0.55 * _BottomFoam);
                else foam = saturate(foam + smoothstep(0.6, 1.0, along) * _BottomFoam + smoothstep(0.0, 0.12, 0.12 - along) * 0.35);

                Light main = GetMainLight();
                float3 n = normalize(i.normalWS);
                half lit = 0.72 + 0.28 * saturate(abs(dot(n, main.direction)));
                half3 body = _Disc > 0.5 ? _BaseColor.rgb : lerp(_BaseColor.rgb, half3(0.58, 0.76, 0.80), _LoomaImmersion * 0.8);
                half3 col = lerp(body, _FoamColor.rgb, foam) * lerp(half3(1, 1, 1), main.color, 0.35) * lit;
                // reflet du ciel sur la nappe
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                half fres = pow(1.0 - saturate(abs(dot(n, view))), 3.0);
                col += fres * 0.18;

                half a = lerp(_BaseColor.a, _FoamColor.a * 0.95, foam) * edge;
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
