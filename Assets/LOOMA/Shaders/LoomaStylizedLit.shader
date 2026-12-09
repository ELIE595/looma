// LOOMA — shader stylisé (sol, rochers, végétation, animaux).
// Couleur = couleur de sommet x _BaseColor. Alpha de sommet = poids du vent.
// Éclairage doux « half-lambert », ombres URP, ambiance ciel/sol, caustiques sous l'eau.
Shader "LOOMA/StylizedLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "LoomaCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = LoomaDeform(posWS, v.color.a);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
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
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half3 albedo = i.color.rgb * _BaseColor.rgb;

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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "LoomaCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
            };

            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings shadowVert(Attributes v)
            {
                Varyings o;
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
                return o;
            }

            half4 shadowFrag(Varyings i) : SV_Target { return 0; }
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
            #include "LoomaCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
            };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings depthVert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformWorldToHClip(LoomaDeform(TransformObjectToWorld(v.positionOS.xyz), v.color.a));
                return o;
            }
            half4 depthFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
