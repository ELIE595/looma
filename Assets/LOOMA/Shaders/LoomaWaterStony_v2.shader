Shader "LOOMA/WaterStonyV2"
{
    Properties
    {
        _ShallowColor ("Eau peu profonde", Color) = (0.22, 0.78, 0.71, 0.24)
        _DeepColor ("Eau profonde", Color) = (0.025, 0.38, 0.43, 0.61)
        _SkyColor ("Reflet du ciel", Color) = (0.65, 0.84, 0.86, 1)
        _FoamColor ("Écume", Color) = (0.82, 0.94, 0.85, 1)
        _DetailScale ("Échelle des rides", Float) = 2.2
        _DetailStrength ("Amplitude des rides", Float) = 0.085
        _RefractionStrength ("Réfraction", Float) = 0.009
        _SunGlint ("Reflet solaire", Float) = 0.22
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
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
            #pragma multi_compile_fragment _ _LOOMA_STONY_REFRACTION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _SkyColor, _FoamColor;
                float _DetailScale, _DetailStrength, _RefractionStrength, _SunGlint;
            CBUFFER_END
            float _LoomaWaterLevel;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogFactor : TEXCOORD2;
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
                float2 q = p.xz * _DetailScale;
                float2 g = float2(1.0, 0.3) * cos(dot(q, float2(1.0, 0.3)) + t * 1.3);
                g += float2(-0.4, 1.0) * cos(dot(q, float2(-0.4, 1.0)) * 1.37 + t * 1.7) * 0.8;
                g += float2(0.7, -0.8) * cos(dot(q, float2(0.7, -0.8)) * 2.1 - t * 2.1) * 0.5;
                float3 n = normalize(normalize(i.normalWS) + float3(g.x, 0, g.y) * _DetailStrength);
                float3 view = normalize(_WorldSpaceCameraPos - p);
                if (dot(n, view) < 0) n = -n;
                half4 baseCol = lerp(_ShallowColor, _DeepColor, smoothstep(0, 1, i.color.r));
                half fresnel = pow(1 - saturate(dot(n, view)), 4);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half shadow = sun.shadowAttenuation;
                half3 col = baseCol.rgb * lerp(0.82, 1.06, saturate(dot(n, sun.direction)));
                col *= lerp(0.78, 1, shadow);
                col = lerp(col, _SkyColor.rgb, fresnel * 0.52);
                half glint = pow(saturate(dot(n, normalize(sun.direction + view))), 190) * _SunGlint * shadow;
                col += glint * sun.color;
                half breakup = sin(p.x * 6.7 + t) * sin(p.z * 5.9 - t * 0.8) * 0.5 + 0.5;
                half foam = saturate(i.color.g * (0.74 + 0.45 * breakup) - 0.46);
                foam += smoothstep(0.72, 0.98, i.color.g) * smoothstep(0.24, 0.64, breakup) * 0.40;
                foam += saturate((p.y - _LoomaWaterLevel) * 5 - 0.35) * 0.15;
                col = lerp(col, _FoamColor.rgb, saturate(foam) * 0.75);
                // Rides fines et discontinues, modulées par les vagues de la simulation.
                float2 rippleUV = p.xz * 3.1 + float2(t * 0.22, -t * 0.16);
                float wave = sin(rippleUV.x + sin(rippleUV.y * 1.31 + t * 0.7))
                           + sin(rippleUV.y * 1.13 - sin(rippleUV.x * 1.67 - t * 0.6));
                half lace = 1 - smoothstep(0.035, 0.16, abs(wave));
                lace *= smoothstep(0.12, 0.78, breakup) * (0.35 + 0.65 * i.color.g);
                col += half3(0.20, 0.43, 0.39) * lace * 0.24 * shadow;
                half alpha = saturate(baseCol.a + fresnel * 0.22 + foam * 0.44);
                #if defined(_LOOMA_STONY_REFRACTION)
                    float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                    float2 offset = n.xz * _RefractionStrength * (1 - fresnel);
                    half3 behind = SampleSceneColor(saturate(uv + offset));
                    col = lerp(behind * lerp(half3(0.87, 1.0, 0.98), half3(0.48, 0.86, 0.88), i.color.r), col, saturate(alpha + 0.12));
                    alpha = 1;
                #endif
                return half4(MixFog(col, i.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
