// LOOMA — eau turquoise transparente et réactive.
// La forme des vagues vient de la simulation CPU (LoomaWater.cs) qui déplace les sommets.
// Couleur de sommet : r = profondeur (0 bord, 1 profond), g = proximité de la rive (écume).
Shader "LOOMA/Water"
{
    Properties
    {
        _ShallowColor ("Shallow (alpha = opacité)", Color) = (0.40, 0.93, 0.86, 0.30)
        _DeepColor ("Deep (alpha = opacité)", Color) = (0.04, 0.46, 0.50, 0.80)
        _SkyColor ("Sky Reflection", Color) = (0.78, 0.94, 1.0, 1)
        _FoamColor ("Foam", Color) = (0.95, 1.0, 0.97, 1)
        _HorizonColor ("Reflet de l'horizon (vue immersive)", Color) = (0.88, 0.80, 0.74, 1)
        _Mirror ("Miroir (0 = vue de jeu, 1 = vue immersive)", Range(0,1)) = 0
        [NoScaleOffset] _Skyline ("Silhouette du paysage (vue immersive)", 2D) = "black" {}
        _Pool ("Centre du bassin (x, z), rayon des arbres", Vector) = (0, 0, 13, 0)
        _SpecPower ("Specular Power", Float) = 220
        _DetailScale ("Detail Scale", Float) = 2.2
        _DetailStrength ("Detail Strength", Float) = 0.12
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _SkyColor;
                half4 _FoamColor;
                half4 _HorizonColor;
                float4 _Pool;
                half _Mirror;
                float _SpecPower;
                float _DetailScale;
                float _DetailStrength;
            CBUFFER_END

            TEXTURE2D(_Skyline); SAMPLER(sampler_Skyline);
            float _LoomaWaterLevel;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  color      : COLOR;
                half   fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float t = _Time.y;

                // Petites rides permanentes (dérivées analytiques d'une somme de sinus)
                float2 q = p.xz * _DetailScale;
                float2 g = float2(1.0, 0.3) * cos(dot(q, float2(1.0, 0.3)) + t * 1.3);
                g += float2(-0.4, 1.0) * cos(dot(q, float2(-0.4, 1.0)) * 1.37 + t * 1.7) * 0.8;
                g += float2(0.7, -0.8) * cos(dot(q, float2(0.7, -0.8)) * 2.1 - t * 2.1) * 0.5;
                float3 n = normalize(normalize(i.normalWS) + float3(g.x, 0.0, g.y) * _DetailStrength);

                float3 V = normalize(_WorldSpaceCameraPos - p);
                if (dot(n, V) < 0.0) n = -n;

                half depth01 = i.color.r;
                half shore = i.color.g;
                float height = p.y - _LoomaWaterLevel;

                half4 baseCol = lerp(_ShallowColor, _DeepColor, smoothstep(0.0, 1.0, depth01));
                half fres = pow(1.0 - saturate(dot(n, V)), 4.0);

                Light L = GetMainLight(TransformWorldToShadowCoord(p));
                half shadow = L.shadowAttenuation;
                float3 H = normalize(L.direction + V);
                // Reflet du soleil : très serré (les rides lentes faisaient de grandes plaques blanches dans toute la
                // zone de reflet), plus de petites étincelles réparties en points, jamais au-dessus du seuil de lueur.
                half spec = pow(saturate(dot(n, H)), _SpecPower * 4.0) * 0.7 * shadow;
                float2 gq = p.xz * 9.0;
                float2 gc = floor(gq);
                half spark = step(0.86, frac(sin(dot(gc, float2(12.9898, 78.233))) * 43758.5453));
                half twinkle = saturate(sin(t * 3.0 + dot(gc, float2(1.7, 2.3))) * 1.5 - 0.5);
                half inDot = 1.0 - smoothstep(0.08, 0.22, length(frac(gq) - 0.5));
                half glint = spark * twinkle * inDot * pow(saturate(dot(n, H)), 60.0) * 0.6 * shadow;
                half3 col = baseCol.rgb * lerp(0.75, 1.05, saturate(dot(n, L.direction)));
                col *= lerp(0.72, 1.0, shadow);
                col = lerp(col, _SkyColor.rgb, fres * 0.6);
                col += min(spec + glint, 0.6) * L.color;
                half mirror = 0.0;
                if (_Mirror > 0.0)
                {
                    // caméra basse : l'eau renvoie le ciel (horizon doré, puis bleu) et une traînée de soleil
                    float3 nm = normalize(float3(n.x * 0.35, n.y, n.z * 0.35));
                    float3 R = reflect(-V, nm);
                    half up = saturate(R.y);
                    half3 sky = lerp(_HorizonColor.rgb, _SkyColor.rgb, smoothstep(0.08, 0.55, up));
                    half3 flatR = normalize(float3(R.x, 0.0, R.z));
                    half3 flatL = normalize(float3(L.direction.x, 0.0, L.direction.z));
                    half path = pow(saturate(dot(flatR, flatL)), 40.0);
                    sky += L.color * path * 0.35;

                    // reflet du paysage : montagnes (à l'infini), puis cerisiers et berge (rangés sur un cercle autour du bassin)
                    float flatLen = max(length(R.xz), 1e-3);
                    float2 dir = R.xz / flatLen;
                    float slope = R.y / flatLen;
                    half peaks = SAMPLE_TEXTURE2D_LOD(_Skyline, sampler_Skyline, float2(atan2(dir.y, dir.x) * 0.1591549, 0.5), 0).r * 0.6;
                    half3 rock = lerp(_HorizonColor.rgb, half3(0.42, 0.52, 0.68), smoothstep(0.0, 0.10, slope));
                    sky = lerp(sky, rock, smoothstep(-0.02, 0.02, peaks - slope) * 0.85);
                    float2 rel = p.xz - _Pool.xy;
                    float b = dot(rel, dir);
                    float far = sqrt(max(b * b - dot(rel, rel) + _Pool.z * _Pool.z, 0.0)) - b;
                    float2 at = rel + dir * far;
                    half crown = SAMPLE_TEXTURE2D_LOD(_Skyline, sampler_Skyline, float2(atan2(at.y, at.x) * 0.1591549, 0.5), 0).g * 12.0;
                    float hgt = far * slope;
                    half inCrown = smoothstep(-0.5, 0.5, crown - hgt) * smoothstep(0.28, 0.42, hgt / max(crown, 0.5)) * step(0.5, crown);
                    sky = lerp(sky, half3(0.92, 0.52, 0.64), inCrown * 0.8);
                    sky = lerp(sky, half3(0.20, 0.32, 0.15), (1.0 - smoothstep(0.7, 1.5, hgt)) * 0.75);
                    mirror = _Mirror * saturate(0.05 + 1.05 * pow(1.0 - saturate(dot(nm, V)), 3.4)) * lerp(0.65, 1.0, shadow);
                    col = lerp(col, sky, mirror);
                }

                // Écume : bord de la rive + crêtes des vagues
                // Écume en dentelle : une bande fine contre la rive, découpée par un motif qui bouge doucement
                half band = saturate((shore - 0.45) * 2.0);
                half lace = saturate(sin(p.x * 13.0 + t * 0.8 + sin(p.z * 9.0)) * sin(p.z * 11.0 - t * 0.7 + sin(p.x * 7.0)) * 1.6 + 0.25);
                half shoreFoam = band * lace * 0.85;
                half crest = saturate(height * 6.0 - 0.45);
                half foam = saturate(shoreFoam + crest);
                col = lerp(col, _FoamColor.rgb, foam * 0.75);

                half alpha = saturate(baseCol.a + fres * 0.35 + foam * 0.55 + (spec + glint) * 0.3 + mirror * 0.6);
                // bord de l'eau fondu : la ligne d'eau n'est plus un trait net
                alpha *= 1.0 - smoothstep(0.75, 1.0, shore) * 0.7;
                // l'eau ne dépasse jamais le seuil de lueur (pas de halo blanc avec le bloom)
                col = min(col, half3(0.97, 0.97, 0.97));
                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
