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
                half4 _ZenithColor, _MidColor, _SunColor, _CloudColor, _FlatColor;
                float4 _SunDir;
                half _Fade;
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
                half cloud = smoothstep(0.50, 0.80, n) * smoothstep(0.03, 0.20, h) * 0.75;
                col = lerp(col, lerp(_CloudColor.rgb, half3(1.0, 0.93, 0.80), pow(s, 4.0)) * 0.96, cloud);

                col = lerp(col, half3(1.9, 1.55, 1.10), smoothstep(0.99925, 0.99965, s) * (1.0 - cloud * 0.6));
                return half4(lerp(_FlatColor.rgb, col, _Fade), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
