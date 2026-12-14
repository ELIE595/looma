// LOOMA — eau turquoise transparente et réactive.
// La forme des vagues vient de la simulation CPU (LoomaWater.cs) qui déplace les sommets.
// Couleur de sommet : r = profondeur (0 bord, 1 profond), g = proximité de la rive (écume).
Shader "LOOMA/Water"
{
    Properties
    {
        _ShallowColor ("Shallow (alpha = opacité)", Color) = (0.34, 0.86, 0.79, 0.34)
        _DeepColor ("Deep (alpha = opacité)", Color) = (0.035, 0.32, 0.37, 0.82)
        _SkyColor ("Sky Reflection", Color) = (0.80, 0.94, 0.89, 1)
        _FoamColor ("Foam", Color) = (0.93, 0.98, 0.92, 1)
        _SpecPower ("Specular Power", Float) = 140
        _DetailScale ("Detail Scale", Float) = 2.2
        _DetailStrength ("Detail Strength", Float) = 0.1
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
                float _SpecPower;
                float _DetailScale;
                float _DetailStrength;
            CBUFFER_END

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
                half spec = pow(saturate(dot(n, H)), _SpecPower) * 2.5 * shadow;

                half3 col = baseCol.rgb * lerp(0.75, 1.05, saturate(dot(n, L.direction)));
                col *= lerp(0.72, 1.0, shadow);
                col = lerp(col, _SkyColor.rgb, fres * 0.6);
                col += spec * L.color;

                // Écume : bord de la rive + crêtes des vagues
                half foamNoise = sin(p.x * 7.1 + t * 1.1) * sin(p.z * 6.3 - t * 0.9) * 0.5 + 0.5;
                half shoreFoam = saturate(shore * (0.5 + 0.38 * foamNoise) - 0.58);
                half crest = saturate(height * 8.0 - 0.35);
                half foam = saturate(shoreFoam + crest);
                col = lerp(col, _FoamColor.rgb, foam * 0.8);

                half alpha = saturate(baseCol.a + fres * 0.35 + foam * 0.6 + spec);
                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
