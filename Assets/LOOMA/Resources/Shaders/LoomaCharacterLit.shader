// LOOMA — personnages 3D de l'interface (écran « Choisis ton personnage », fiche de mission).
// Version navigateur : remplace le shader URP Lit des FBX importés, dont les variantes sont élaguées au build WebGL
// (silhouette rose). Aucun mot-clé : une seule variante, toujours présente (le shader est dans Resources).
// Couleur = _BaseMap x _BaseColor ; lumière principale en half-lambert + ambiance du ciel + léger contre-jour.
Shader "LOOMA/CharacterLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _RimColor ("Rim Color", Color) = (0.55,1,0.92,1)
        _RimStrength ("Rim Strength", Range(0,1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half _RimStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = normalize(i.normalWS);
                Light l = GetMainLight();
                half wrap = saturate(dot(n, l.direction) * 0.5h + 0.5h);
                half3 diffuse = l.color * (wrap * wrap);
                half3 ambient = max(SampleSH(n), half3(0.35h, 0.37h, 0.4h));
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half rim = pow(1.0h - saturate(dot(n, v)), 3.0h) * _RimStrength;
                half3 col = albedo.rgb * (diffuse + ambient) + _RimColor.rgb * rim;
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
