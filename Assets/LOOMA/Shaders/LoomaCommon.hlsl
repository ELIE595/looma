#ifndef LOOMA_COMMON_INCLUDED
#define LOOMA_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Propriétés matériau (identiques dans toutes les passes pour le SRP Batcher)
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    float _WindStrength;
    float _CausticStrength;
    float _WaterLevel;
    float _Smoothness;
    float _Cull;
    half _Cutoff;
    half _AlphaClip;
    float _GroundTiling;   // LOOMA/Terrain : répétitions par mètre
    float _Detail;         // LOOMA/StylizedLit : grain de la matière vu de près (fonds de l'eau)
    float _Pebbles;        // LOOMA/StylizedLit : petits galets et éclats de coquille semés dans le sable
    half4 _GrassTint;      // LOOMA/Terrain : teinte de l'herbe (palette émeraude)
CBUFFER_END

// Texture couleur (blanche par défaut : les maillages procéduraux sans UV restent colorés par leurs sommets)
TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

// Couleur de base = texture x couleur de sommet (RGB) x _BaseColor. Alpha = alpha de la texture.
half4 LoomaAlbedo(float2 uv, half3 vertexRGB)
{
    half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
    return half4(t.rgb * vertexRGB * _BaseColor.rgb, t.a * _BaseColor.a);
}

// Découpe alpha (feuilles, fougères) quand le mot-clé _ALPHATEST_ON est actif sur le matériau.
void LoomaClip(float2 uv)
{
    #if defined(_ALPHATEST_ON)
        clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
    #endif
}

// Globales posées par le script LoomaLevel / LoomaGestures
float4 _LoomaTouch;        // xyz = point touché (monde), w = force 0..1
float4 _LoomaSwim;         // xyz = nageur (œil), w = 1 sous l'eau : les plantes s'écartent à son passage
float4 _LoomaWind;         // xy = direction, z = vitesse, w = rafale
half4 _LoomaSkyAmbient;
half4 _LoomaGroundAmbient;

// Vent + plantes qui s'écartent sous le doigt. weight = alpha de la couleur de sommet.
float3 LoomaDeform(float3 positionWS, float weight)
{
    float t = _Time.y * max(_LoomaWind.z, 0.1);
    float phase = dot(positionWS.xz, float2(0.37, 0.21));
    float sway = sin(t + phase) * 0.6 + sin(t * 2.3 + phase * 1.7) * 0.25;
    float amount = _WindStrength * weight * (sway + _LoomaWind.w);
    positionWS.xz += _LoomaWind.xy * amount;

    float3 d = positionWS - _LoomaTouch.xyz;
    float dist = length(d.xz);
    float fall = saturate(1.0 - dist / 1.6);
    fall *= fall;
    float2 pushDir = d.xz / max(dist, 0.001);
    float push = fall * _LoomaTouch.w * weight;
    positionWS.xz += pushDir * push * 0.45;
    positionWS.y -= push * 0.12;

    float3 s = positionWS - _LoomaSwim.xyz;
    float gone = length(s.xz);
    float part = saturate(1.0 - gone / 1.3) * saturate(2.0 - abs(s.y)) * _LoomaSwim.w * saturate(weight * 1.6);
    positionWS.xz += s.xz / max(gone, 0.001) * part * 1.1;
    return positionWS;
}

half3 LoomaAmbient(float3 n)
{
    return lerp(_LoomaGroundAmbient.rgb, _LoomaSkyAmbient.rgb, saturate(n.y * 0.5 + 0.5));
}

#endif
