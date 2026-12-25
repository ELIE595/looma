// LOOMA — cerisiers en fleurs : même éclairage, vent et ombres que LOOMA/StylizedLit, mais la texture de feuilles ne donne
// que sa découpe et ses clairs / foncés ; la couleur va du rose profond (_BaseColor) au blanc rosé (_GrassTint, champ
// du CBUFFER commun réutilisé pour rester compatible avec le SRP Batcher).
Shader "LOOMA/Blossom"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Rose profond", Color) = (0.86,0.42,0.56,1)
        _GrassTint ("Blanc rosé", Color) = (1,0.90,0.92,1)
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _WindStrength ("Wind Strength", Float) = 0
        _CausticStrength ("Caustic Strength", Float) = 0
        _WaterLevel ("Water Level", Float) = 0
        _Smoothness ("Rim Light", Range(0,1)) = 0.25
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #define _ALPHATEST_ON 1 // toujours découpé (une variante optionnelle, activée par le code, serait retirée des versions compilées)
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "../../Shaders/LoomaCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  color      : COLOR;
                half   fogFactor  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = LoomaDeform(posWS, v.color.a);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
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

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half tone = saturate(dot(tex.rgb, half3(0.3, 0.59, 0.11)) * 3.2);
                // taches plus claires à l'échelle du houppier, pour des masses de fleurs et non un aplat
                half mass = sin(i.positionWS.x * 1.7 + i.positionWS.y * 2.3) * sin(i.positionWS.z * 1.9 - i.positionWS.y * 1.3) * 0.18;
                half4 base = half4(lerp(_BaseColor.rgb, _GrassTint.rgb, saturate(tone + mass)), tex.a);
                #if defined(_ALPHATEST_ON)
                    clip(base.a - _Cutoff);
                #endif
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half3 albedo = base.rgb;

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half shadow = light.shadowAttenuation * light.distanceAttenuation;
                half wrap = saturate(dot(n, light.direction) * 0.6 + 0.4);
                half3 direct = light.color * wrap * lerp(0.3, 1.0, shadow);
                half3 ambient = LoomaAmbient(n);

                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, V)), 3.0) * _Smoothness * shadow;

                // pétales fins : la lumière du soleil passe au travers à contre-jour
                direct += light.color * pow(saturate(dot(-V, light.direction)), 3.0) * 0.45 * lerp(0.4, 1.0, shadow);
                half3 col = albedo * (direct + ambient) + rim * light.color * 0.3;

                float depth = _WaterLevel - i.positionWS.y;
                if (_CausticStrength > 0.0 && depth > 0.0)
                {
                    half under = saturate(depth / 1.5);
                    col = lerp(col, col * half3(0.55, 0.85, 0.85), under * 0.6);
                    col += Caustics(i.positionWS) * _CausticStrength * (1.0 - under * 0.6) * light.color * shadow;
                }

                col = MixFog(col, i.fogFactor);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #define _ALPHATEST_ON 1 // toujours découpé (une variante optionnelle, activée par le code, serait retirée des versions compilées)
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "../../Shaders/LoomaCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings shadowVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = LoomaDeform(TransformObjectToWorld(v.positionOS.xyz), v.color.a);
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
                o.positionCS = cs;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 shadowFrag(Varyings i) : SV_Target { LoomaClip(i.uv); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #define _ALPHATEST_ON 1 // toujours découpé (une variante optionnelle, activée par le code, serait retirée des versions compilées)
            #pragma multi_compile_instancing
            #include "../../Shaders/LoomaCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings depthVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(LoomaDeform(TransformObjectToWorld(v.positionOS.xyz), v.color.a));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 depthFrag(Varyings i) : SV_Target { LoomaClip(i.uv); return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
