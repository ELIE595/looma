// LOOMA — ciel de la vue immersive : dégradé, halo du soleil bas, voile de nuages lents étirés par le vent.
// L'horizon a exactement la couleur de la brume (unity_FogColor) : le sol et les montagnes s'y fondent sans ligne.
Shader "LOOMA/Sky"
{
    Properties
    {
        _ZenithColor ("Zénith", Color) = (0.30, 0.56, 0.84, 1)
        _MidColor ("Mi-hauteur", Color) = (0.76, 0.83, 0.93, 1)
        _SunColor ("Soleil", Color) = (1, 0.82, 0.58, 1)
        _CloudColor ("Nuages", Color) = (1, 0.95, 0.92, 1)
        _FlatColor ("Fond de la vue de jeu", Color) = (0.95, 0.88, 0.90, 1)
        _Fade ("0 = fond uni, 1 = ciel", Range(0,1)) = 1
        _DiscColor ("Disque du soleil ou de la lune", Color) = (1.9, 1.55, 1.10, 1)
        _CloudAmount ("Nuages", Range(0,1)) = 0.75
        _Stars ("Étoiles", Range(0,1)) = 0
        _Aurora ("Aurore boréale", Range(0,1)) = 0
        _SunDir ("Direction vers le soleil", Vector) = (-0.6, 0.3, 0.7, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _MidColor, _SunColor, _CloudColor, _FlatColor, _DiscColor;
                float4 _SunDir;
                half _Fade, _CloudAmount, _Stars, _Aurora;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float2 q) { return frac(sin(dot(q, float2(127.1, 311.7))) * 43758.5453); }
            float VNoise(float2 q)
            {
                float2 i = floor(q), f = frac(q);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = saturate(d.y);
                half3 col = lerp(unity_FogColor.rgb, _MidColor.rgb, smoothstep(0.02, 0.22, h));
                col = lerp(col, _ZenithColor.rgb, smoothstep(0.12, 0.75, h));

                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                // halo ajouté sans jamais saturer (sinon il devient un grand disque blanc au bord net)
                half3 glow = _SunColor.rgb * (pow(s, 5.0) * 0.16 + pow(s, 60.0) * 0.30 + pow(s, 600.0) * 0.45);
                col = 1.0 - (1.0 - saturate(col)) * (1.0 - saturate(glow));

                // nuages : deux couches étirées dans le sens du vent, éclairées du côté du soleil
                float2 uv = d.xz / (h + 0.16);
                float t = _Time.y * 0.012;
                float n = VNoise(uv * float2(1.1, 2.6) + float2(t, t * 0.4)) * 0.55
                        + VNoise(uv * float2(2.7, 6.1) + float2(t * 1.7, 3.1)) * 0.30
                        + VNoise(uv * float2(6.3, 13.0) + float2(t * 2.4, 7.7)) * 0.15;
                half cloud = smoothstep(0.50, 0.80, n) * smoothstep(0.03, 0.20, h) * _CloudAmount;

                if (_Stars > 0.0)
                {
                    // une étoile au plus par case ; la grille se resserre vers le zénith sans se voir
                    float2 g = d.xz / (0.35 + h) * 34.0;
                    float2 cell = floor(g);
                    float rnd = Hash(cell);
                    float2 at = frac(g) - 0.5 - (float2(Hash(cell + 3.1), Hash(cell + 9.7)) - 0.5) * 0.7;
                    half star = step(0.86, rnd) * smoothstep(0.10, 0.02, length(at)) * (0.65 + 0.35 * sin(_Time.y * (1.0 + rnd * 2.0) + rnd * 90.0));
                    col += star * _Stars * smoothstep(0.08, 0.35, h) * (1.0 - cloud) * lerp(0.5, 1.2, Hash(cell + 21.0));
                }
                if (_Aurora > 0.0)
                {
                    // rideaux de lumière qui ondulent lentement
                    float2 a = d.xz / (h + 0.25);
                    float wave = VNoise(float2(a.x * 1.4 + _Time.y * 0.03, a.y * 0.5)) * 2.2 + a.y * 0.9;
                    half curtain = pow(saturate(1.0 - abs(frac(wave * 0.8) - 0.5) * 2.6), 2.0);
                    half rays = 0.6 + 0.4 * VNoise(float2(a.x * 16.0 + _Time.y * 0.2, a.y * 2.0));
                    col += lerp(half3(0.10, 0.75, 0.42), half3(0.38, 0.28, 0.78), smoothstep(0.25, 0.7, h)) * curtain * rays * _Aurora * 0.55 * smoothstep(0.06, 0.28, h) * smoothstep(0.95, 0.5, h);
                }
                col = lerp(col, lerp(_CloudColor.rgb, saturate(_CloudColor.rgb * half3(1.0, 0.98, 0.87) + _SunColor.rgb * 0.05), pow(s, 4.0)) * 0.96, cloud);

                col = lerp(col, _DiscColor.rgb, smoothstep(0.99925, 0.99965, s) * (1.0 - cloud * 0.6));
                return half4(lerp(_FlatColor.rgb, col, _Fade), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
