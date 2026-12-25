// LOOMA — montagnes lointaines de la vue immersive, en couches fondues dans la brume (perspective aérienne).
// Alpha de sommet = part de brume de la couche. Une mer de brume noie le pied des montagnes.
Shader "LOOMA/Vista"
{
    Properties
    {
        _SunColor ("Soleil", Color) = (1, 0.82, 0.58, 1)
        _FarColor ("Couleur des lointains", Color) = (0.68, 0.75, 0.88, 1)
        _MistHeight ("Hauteur de la mer de brume", Float) = 14
        _Light ("Lumière du moment (1 = plein jour)", Range(0,1)) = 1
        [NoScaleOffset] _RockMap ("Relief de roche (r = creux, gb = pente)", 2D) = "gray" {}
        _SunDir ("Direction vers le soleil", Vector) = (-0.6, 0.3, 0.7, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+50" }
        Pass
        {
            Name "Vista"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SunColor;
                half4 _FarColor;
                float4 _SunDir;
                float _MistHeight;
                half _Light;
            CBUFFER_END

            TEXTURE2D(_RockMap); SAMPLER(sampler_RockMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; float2 uv : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                // arêtes et ravines : la pente de la roche tourne la normale, les creux s'assombrissent
                half3 rock = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, i.uv).rgb;
                half3 around = normalize(half3(-i.positionWS.z, 0.0, i.positionWS.x));
                n = normalize(n - (around * (rock.g - 0.5) + half3(0.0, 1.0, 0.0) * (rock.b - 0.5)) * 3.2);
                half3 sun = normalize(_SunDir.xyz);
                half lit = saturate(dot(n, sun) * 0.6 + 0.4);
                half3 col = i.color.rgb * lerp(half3(0.38, 0.45, 0.62), half3(1.55, 1.30, 1.02), smoothstep(0.15, 0.95, lit)) * lerp(0.50, 1.35, rock.r);
                // à contre-jour, le soleil n'éclaire aucune face : le ciel, plus clair d'un côté, garde le relief lisible
                col *= lerp(0.62, 1.30, saturate(dot(n, around) * 0.45 + n.y * 0.35 + 0.40));

                col *= _Light;

                half3 V = normalize(i.positionWS - _WorldSpaceCameraPos);
                half toSun = pow(saturate(dot(V, sun)), 6.0);
                half3 haze = unity_FogColor.rgb + _SunColor.rgb * toSun * 0.16; // la brume s'allume du côté du soleil

                float drift = sin(i.positionWS.x * 0.021 + _Time.y * 0.05) * 3.0 + sin(i.positionWS.z * 0.034 - _Time.y * 0.04) * 2.0;
                half mist = exp(-max(i.positionWS.y + drift, 0.0) / max(_MistHeight, 0.1));
                // les sommets bleuissent avec la distance, les vallées se noient dans la brume dorée
                col = lerp(col, _FarColor.rgb + _SunColor.rgb * toSun * 0.12, i.color.a);
                col = lerp(col, haze, saturate(mist));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
