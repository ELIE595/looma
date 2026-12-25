// LOOMA — animaux sculptés : matière dessinée sans texture (poil, plume, écaille, peau humide, œil vivant)
// et mouvement dans le sommet (foulée, nage, battement, cou qui se penche). Voir LoomaCreatureLook.hlsl.
// Même lumière que LOOMA/StylizedLit : half-lambert, ombres URP, ambiance ciel/sol, caustiques sous l'eau.
Shader "LOOMA/Creature"
{
    Properties
    {
        _BaseMap ("Base Map (non utilisée)", 2D) = "white" {}
        _BaseColor ("Teinte, alpha = transparence", Color) = (1,1,1,1)
        _CausticStrength ("Caustic Strength", Float) = 0.25
        _WaterLevel ("Water Level", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "../../Shaders/LoomaCommon.hlsl"
        #include "LoomaCreatureLook.hlsl"

        // par animal : phase de la foulée, ampleur, phase de nage ou de souffle, vol / battement / cou
        UNITY_INSTANCING_BUFFER_START(LoomaAnimProps)
            UNITY_DEFINE_INSTANCED_PROP(float4, _LoomaAnim)
        UNITY_INSTANCING_BUFFER_END(LoomaAnimProps)
        #define LOOMA_ANIM UNITY_ACCESS_INSTANCED_PROP(LoomaAnimProps, _LoomaAnim)

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float4 color      : COLOR;
            float4 uv0        : TEXCOORD0;
            float4 uv1        : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            Blend [_SrcBlend] [_DstBlend]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 shapeP     : TEXCOORD2; // position au repos, à l'échelle 1 : la matière reste collée à la peau
                float3 shapeN     : TEXCOORD3;
                float4 color      : COLOR;
                float4 uv0        : TEXCOORD4;
                float4 uv1        : TEXCOORD5;
                half   fogFactor  : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 n = v.normalOS;
                float3 p = CreatureMove(v.positionOS.xyz, v.uv0, v.uv1, LOOMA_ANIM, n);
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(n);
                o.shapeP = v.positionOS.xyz * v.uv0.y;
                o.shapeN = v.normalOS;
                o.color = v.color;
                o.uv0 = v.uv0;
                o.uv1 = v.uv1;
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

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                CLook k = CreatureLook(i.shapeP, normalize(i.shapeN), length(fwidth(i.shapeP)) * 0.7, i.color, i.uv0, i.uv1, float3(0.0, 1.0, 0.0));
                float3 albedo = k.albedo * _BaseColor.rgb;

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float shadow = light.shadowAttenuation * light.distanceAttenuation;
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 H = normalize(light.direction + V);
                float wrap = saturate(dot(n, light.direction) * 0.6 + 0.4);
                float3 direct = light.color * wrap * lerp(0.3, 1.0, shadow);
                float facing = saturate(dot(n, V));

                float3 col = albedo * (direct + LoomaAmbient(n));
                float edge = pow(1.0 - facing, 2.5);
                col += (albedo * 0.8 + 0.06) * edge * k.fuzz * 0.55 * direct; // duvet éclairé sur le contour
                float gloss = pow(saturate(dot(n, H)), lerp(18.0, 70.0, saturate(k.gloss))) * k.gloss * 0.5;
                col += lerp(float3(1.0, 1.0, 1.0), saturate(albedo * 3.0), k.shine) * gloss * light.color * lerp(0.25, 1.0, shadow);
                if (i.uv0.x > 6.5 && i.uv0.x < 7.5) // reflet de l'œil : toujours présent, l'animal paraît vivant même à l'ombre
                    col += smoothstep(0.955, 0.975, dot(n, normalize(V + UNITY_MATRIX_V[0].xyz * -0.35 + float3(0.0, 0.75, 0.0))));

                float depth = _WaterLevel - i.positionWS.y;
                if (depth > 0.0)
                {
                    float under = saturate(depth / 1.5);
                    col = lerp(col, col * float3(0.55, 0.85, 0.85), under * 0.6);
                    col += Caustics(i.positionWS) * _CausticStrength * (1.0 - under * 0.6) * light.color * shadow * (0.35 + albedo);
                }
                col = lerp(col, albedo * 1.2, k.glow);
                col = MixFog(col, i.fogFactor);
                return half4(col, saturate(_BaseColor.a + (1.0 - _BaseColor.a) * edge));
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 shadowVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 n = v.normalOS;
                float3 posWS = TransformObjectToWorld(CreatureMove(v.positionOS.xyz, v.uv0, v.uv1, LOOMA_ANIM, n));
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, TransformObjectToWorldNormal(n), lightDir));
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_instancing

            float4 depthVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 n = v.normalOS;
                return TransformObjectToHClip(CreatureMove(v.positionOS.xyz, v.uv0, v.uv1, LOOMA_ANIM, n));
            }

            half4 depthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
