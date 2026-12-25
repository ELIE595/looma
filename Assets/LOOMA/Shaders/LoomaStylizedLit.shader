// LOOMA — shader stylisé (sol, rochers, végétation, animaux, assets texturés).
// Couleur = texture _BaseMap x couleur de sommet x _BaseColor. Alpha de sommet = poids du vent.
// Éclairage doux « half-lambert », ombres URP, ambiance ciel/sol, caustiques sous l'eau.
// Découpe alpha optionnelle (_AlphaClip / _Cutoff) pour les cartes de feuilles. SRP Batcher et GPU instancing.
Shader "LOOMA/StylizedLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _WindStrength ("Wind Strength", Float) = 0
        _CausticStrength ("Caustic Strength", Float) = 0
        _WaterLevel ("Water Level", Float) = 0
        _Detail ("Close-up Grain", Range(0,1)) = 0
        _Pebbles ("Pebbles", Range(0,1)) = 0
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
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "LoomaCommon.hlsl"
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

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1137)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 17.0); }

            float VNoise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + float2(1, 1)), f.x), f.y);
            }

            // Matière vue de près : taches, grain, et galets semés dans le sable. Sans texture ; s'efface avec la distance.
            half3 CloseUp(half3 albedo, float3 p, float3 n)
            {
                float3 a = abs(n);
                float2 q = a.y > 0.5 ? p.xz : a.x > a.z ? p.zy : p.xy;
                float closeBy = saturate(1.25 - distance(_WorldSpaceCameraPos, p) * 0.2);
                // chaque couche est tournée : la grille du bruit ne se voit pas, même collé à une roche
                float2 q1 = float2(q.x * 0.8 - q.y * 0.6, q.x * 0.6 + q.y * 0.8), q2 = float2(q.x * 0.36 + q.y * 0.93, q.y * 0.36 - q.x * 0.93);
                float grain = (VNoise(q * 2.6) - 0.5) * 0.45 + (VNoise(q1 * 7.3 + 7.0) - 0.5) * 0.35
                            + ((VNoise(q2 * 19.0) - 0.5) * 0.3 + (VNoise(q1 * 47.0 + 3.0) - 0.5) * 0.28 + (VNoise(q2 * 113.0) - 0.5) * 0.24) * closeBy;
                albedo *= 1.0 + grain * _Detail;
                if (_Pebbles > 0.0)
                {
                    float wobble = (VNoise(q * 16.0 + 3.0) - 0.5) * 0.45; // contours irréguliers
                    for (int k = 0; k < 2; k++)
                    {
                        float2 s = q * (k == 0 ? 8.5 : 3.1) + k * 19.0, c = floor(s);
                        float h = Hash(c + 3.0), r = 0.13 + 0.25 * Hash(c + 11.0);
                        float2 d = frac(s) - 0.5 - (float2(h, Hash(c + 29.0)) - 0.5) * (0.9 - 2.0 * r);
                        float t = h * 40.0, co = cos(t), si = sin(t);
                        d = float2(d.x * co - d.y * si, (d.x * si + d.y * co) * (1.0 + 0.7 * h));
                        float edge = length(d) / r + wobble;
                        float on = step(1.0 - 0.6 * _Pebbles, Hash(c + 41.0)) * (k == 0 ? closeBy : 1.0);
                        half3 stone = albedo * lerp(0.55, 1.45, Hash(c + 53.0)) * (1.12 - 0.3 * edge * edge + 0.25 * d.y / r);
                        albedo *= 1.0 - 0.22 * on * smoothstep(1.45, 0.95, edge); // ombre au pied
                        albedo = lerp(albedo, stone, on * smoothstep(1.0, 0.86, edge));
                    }
                }
                return albedo;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 base = LoomaAlbedo(i.uv, i.color.rgb);
                #if defined(_ALPHATEST_ON)
                    clip(base.a - _Cutoff);
                #endif
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half3 albedo = base.rgb;
                if (_Detail > 0.0) albedo = CloseUp(albedo, i.positionWS, n);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half shadow = light.shadowAttenuation * light.distanceAttenuation;
                half wrap = saturate(dot(n, light.direction) * 0.6 + 0.4);
                half3 direct = light.color * wrap * lerp(0.3, 1.0, shadow);
                half3 ambient = LoomaAmbient(n);

                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, V)), 3.0) * _Smoothness * shadow;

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
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "LoomaCommon.hlsl"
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
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "LoomaCommon.hlsl"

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
