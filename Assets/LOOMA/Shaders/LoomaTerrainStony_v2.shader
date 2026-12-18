// LOOMA — sol texturé : 5 textures scannées CC0 mélangées (herbe, terre forestière, mousse, galets, vase).
// Projection monde (XZ), poids des couches dans la couleur de sommet : R = terre, G = mousse, B = galets,
// A = vase ; herbe = le reste. Mélange par hauteur (luminance) pour des transitions naturelles,
// variation à grande échelle contre la répétition, caustiques sous l'eau. Même éclairage que LOOMA/StylizedLit.
Shader "LOOMA/TerrainStonyV2"
{
    Properties
    {
        _GrassMap ("Herbe", 2D) = "white" {}
        _SoilMap ("Terre forestière", 2D) = "white" {}
        _MossMap ("Mousse", 2D) = "white" {}
        _PebbleMap ("Galets", 2D) = "white" {}
        _MudMap ("Vase", 2D) = "white" {}
        _GroundTiling ("Répétitions par mètre", Float) = 0.4
        _GrassTint ("Teinte de l'herbe", Color) = (0.82, 1.0, 0.7, 1)
        _CausticStrength ("Caustic Strength", Float) = 0.55
        _WaterLevel ("Water Level", Float) = 0
        _Smoothness ("Rim Light", Range(0,1)) = 0.1
        // inutilisés, gardés pour le CBUFFER commun
        [HideInInspector] _BaseMap ("Base Map", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Base Color", Color) = (1,1,1,1)
        [HideInInspector] _WindStrength ("Wind", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
        [HideInInspector] _AlphaClip ("AlphaClip", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "LoomaCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            TEXTURE2D(_SoilMap);
            TEXTURE2D(_MossMap);
            TEXTURE2D(_PebbleMap);
            TEXTURE2D(_MudMap);
            half4 _LoomaStonyFogColor;
            half _LoomaStonyFogStrength;

            float StonyHash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float StonyNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(StonyHash(i), StonyHash(i + float2(1, 0)), f.x),
                            lerp(StonyHash(i + float2(0, 1)), StonyHash(i + 1), f.x), f.y);
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  weights    : COLOR;
                half   fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.weights = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Caustics(float3 p)
            {
                float t = _Time.y;
                float2 uv = p.xz * 1.7;
                float a = sin(uv.x + t * 0.9 + sin(uv.y * 1.3 + t * 0.7));
                float b = sin(uv.y * 1.1 - t * 0.8 + sin(uv.x * 1.7 - t * 0.6));
                float lines = saturate(1.0 - abs(a + b) * 1.4);
                return lines * lines * lines;
            }

            half Luma(half3 c) { return dot(c, half3(0.3, 0.59, 0.11)); }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionWS.xz * _GroundTiling;
                // rotation légère par couche : les motifs ne s'alignent pas
                float2 uv2 = float2(uv.x * 0.8 - uv.y * 0.6, uv.x * 0.6 + uv.y * 0.8) * 1.15;
                half3 grass = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, uv).rgb * _GrassTint.rgb;
                half3 soil = SAMPLE_TEXTURE2D(_SoilMap, sampler_GrassMap, uv2).rgb;
                half3 moss = SAMPLE_TEXTURE2D(_MossMap, sampler_GrassMap, uv * 1.3).rgb;
                half3 pebble = SAMPLE_TEXTURE2D(_PebbleMap, sampler_GrassMap, uv * 1.6).rgb;
                half3 mud = SAMPLE_TEXTURE2D(_MudMap, sampler_GrassMap, uv2 * 0.9).rgb;

                // Variations larges de mousse et de terre, indépendantes du pavage des textures.
                float macroPatch = StonyNoise(i.positionWS.xz * 0.32) * 0.7
                                 + StonyNoise(i.positionWS.xz * 0.87 + 17.1) * 0.3;
                grass *= lerp(half3(0.73, 0.88, 0.85), half3(1.12, 1.08, 0.88), macroPatch);

                half4 w = saturate(i.weights);
                half wg = saturate(1.0 - w.r - w.g - w.b - w.a);
                // mélange par hauteur : la couche la plus « haute » (claire) gagne aux transitions
                half hg = wg + Luma(grass) * 0.6, hs = w.r + Luma(soil) * 0.6, hm = w.g + Luma(moss) * 0.6;
                half hp = w.b + Luma(pebble) * 0.6, hd = w.a + Luma(mud) * 0.6;
                half top = max(max(max(hg, hs), max(hm, hp)), hd) - 0.22;
                half bg = max(hg - top, 0) * step(0.001, wg), bs = max(hs - top, 0) * step(0.001, w.r);
                half bm = max(hm - top, 0) * step(0.001, w.g), bp = max(hp - top, 0) * step(0.001, w.b);
                half bd = max(hd - top, 0) * step(0.001, w.a);
                half sum = max(bg + bs + bm + bp + bd, 1e-4);
                half3 albedo = (grass * bg + soil * bs + moss * bm + pebble * bp + mud * bd) / sum;

                // Une bande de terre humide relie les galets à la rive.
                half bank = (1.0 - smoothstep(0.035, 0.32, abs(i.positionWS.y - _WaterLevel)));
                albedo = lerp(albedo, lerp(soil, pebble, macroPatch) * half3(0.78, 0.83, 0.76), bank * 0.52);
                albedo *= lerp(0.88, 1.12, macroPatch);

                float3 n = normalize(i.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half shadow = light.shadowAttenuation * light.distanceAttenuation;
                half wrap = saturate(dot(n, light.direction) * 0.6 + 0.4);
                half3 direct = light.color * wrap * lerp(0.3, 1.0, shadow);
                half3 col = albedo * (direct + LoomaAmbient(n));

                float depth = _WaterLevel - i.positionWS.y;
                if (_CausticStrength > 0.0 && depth > 0.0)
                {
                    half under = saturate(depth / 1.5);
                    col = lerp(col, col * half3(0.55, 0.85, 0.85), under * 0.6);
                    col += Caustics(i.positionWS) * _CausticStrength * (1.0 - under * 0.6) * light.color * shadow;
                }
                col = MixFog(col, i.fogFactor);
                half air = smoothstep(9.0, 30.0, distance(_WorldSpaceCameraPos, i.positionWS))
                         * exp(-max(i.positionWS.y, 0.0) * 0.34) * _LoomaStonyFogStrength;
                col = lerp(col, _LoomaStonyFogColor.rgb, air);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "LoomaCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 shadowVert(Attributes v) : SV_POSITION
            {
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDir));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 shadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #include "LoomaCommon.hlsl"
            float4 depthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 depthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
