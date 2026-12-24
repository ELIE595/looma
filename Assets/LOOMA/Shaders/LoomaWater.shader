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
        [NoScaleOffset] _Around0 ("Paysage vu du bassin, face 0 (vue immersive)", 2D) = "black" {}
        [NoScaleOffset] _Around1 ("Paysage vu du bassin, face 1 (vue immersive)", 2D) = "black" {}
        [NoScaleOffset] _Around2 ("Paysage vu du bassin, face 2 (vue immersive)", 2D) = "black" {}
        [NoScaleOffset] _Around3 ("Paysage vu du bassin, face 3 (vue immersive)", 2D) = "black" {}
        _HasAround ("Photo du paysage prête (0/1)", Float) = 0
        _Pool ("Centre du bassin (x, z), rayon des arbres, hauteur de la photo", Vector) = (0, 0, 13, 0.4)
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
                half _HasAround;
                float _SpecPower;
                float _DetailScale;
                float _DetailStrength;
            CBUFFER_END

            TEXTURE2D(_Around0); TEXTURE2D(_Around1); TEXTURE2D(_Around2); TEXTURE2D(_Around3); SAMPLER(sampler_Around0);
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

                if (V.y < 0.0)
                {
                    // Vue d'en dessous : au-dessus de la tête, une fenêtre claire où entre le ciel ; plus loin, la surface
                    // devient un miroir qui renvoie la couleur de l'eau (réflexion totale). Les rides font danser le bord.
                    half2 slope = n.xz - normalize(i.normalWS).xz * 0.5;
                    half upward = saturate(-V.y + (slope.x + slope.y) * 0.55);
                    half window = smoothstep(0.56, 0.76, upward);
                    Light Lu = GetMainLight();
                    half sun = pow(saturate(dot(normalize(-V + float3(slope.x, 0.0, slope.y) * 0.5), normalize(float3(Lu.direction.x * 0.6, Lu.direction.y + 0.25, Lu.direction.z * 0.6)))), 48.0);
                    half web = saturate(1.0 - abs(sin(q.x * 1.6 + g.y * 0.9) + sin(q.y * 1.5 + g.x * 0.9)) * 1.5);
                    half3 inner = lerp(_DeepColor.rgb, _ShallowColor.rgb, 0.45) * (0.72 + web * web * 0.5);
                    half3 outer = lerp(_ShallowColor.rgb, _SkyColor.rgb, 0.7) * (0.95 + web * 0.12) + Lu.color * sun * 0.6;
                    half3 colU = MixFog(min(lerp(inner, outer, window), half3(1.0, 1.0, 1.0)), i.fogFactor);
                    return half4(colU, lerp(0.93, 0.66, window));
                }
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
                half spec = pow(saturate(dot(n, H)), _SpecPower * 4.0) * 0.1 * shadow; // à peine visible : plus fort, il dessinait des traînées blanches floues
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
                    float3 nm = normalize(float3(n.x * 0.2, n.y, n.z * 0.2));
                    float3 R = reflect(-V, nm);
                    half up = saturate(R.y);
                    half3 sky = lerp(_HorizonColor.rgb, _SkyColor.rgb, smoothstep(0.08, 0.55, up));
                    half3 flatR = normalize(float3(R.x, 0.0, R.z));
                    half3 flatL = normalize(float3(L.direction.x, 0.0, L.direction.z));
                    half path = pow(saturate(dot(flatR, flatL)), 40.0);
                    sky += L.color * path * 0.35;

                    // reflet du paysage : photo prise du milieu du bassin, relue là où le rayon touche le cercle des arbres
                    float flatLen = max(length(R.xz), 1e-3);
                    float2 dir = R.xz / flatLen;
                    float2 rel = p.xz - _Pool.xy;
                    float b = dot(rel, dir);
                    float far = sqrt(max(b * b - dot(rel, rel) + _Pool.z * _Pool.z, 0.0)) - b;
                    float2 at = rel + dir * far;
                    float2 axis = abs(at);
                    float along = max(axis.x, axis.y);
                    // face : 0 = +x, 1 = +z, 2 = -x, 3 = -z
                    bool sideways = axis.x >= axis.y;
                    float across = sideways ? (at.x > 0.0 ? -at.y : at.y) : (at.y > 0.0 ? at.x : -at.x);
                    float high = (far * R.y / flatLen - _Pool.w) / along;
                    float2 uv = float2(clamp(across / along * 0.5 + 0.5, 0.002, 0.998), clamp(high * 0.5 + 0.5, 0.01, 0.99));
                    half3 scene;
                    if (sideways) { if (at.x > 0.0) scene = SAMPLE_TEXTURE2D_LOD(_Around0, sampler_Around0, uv, 0).rgb; else scene = SAMPLE_TEXTURE2D_LOD(_Around2, sampler_Around0, uv, 0).rgb; }
                    else { if (at.y > 0.0) scene = SAMPLE_TEXTURE2D_LOD(_Around1, sampler_Around0, uv, 0).rgb; else scene = SAMPLE_TEXTURE2D_LOD(_Around3, sampler_Around0, uv, 0).rgb; }
                    sky = lerp(sky, scene, _HasAround * (1.0 - smoothstep(0.75, 0.98, high)));
                    mirror = _Mirror * saturate(0.05 + 1.05 * pow(1.0 - saturate(dot(nm, V)), 2.7)) * lerp(0.65, 1.0, shadow);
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
