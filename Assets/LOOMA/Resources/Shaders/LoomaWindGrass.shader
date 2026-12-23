// LOOMA — hautes herbes de la vue immersive. De grandes rafales traversent le champ : on voit le vent passer.
// uv0.x = souplesse (0 au pied, 1 au bout), uv0.y = hasard du brin, uv1 = pied du brin (monde).
Shader "LOOMA/WindGrass"
{
    Properties
    {
        _Grow ("Pousse (0 = cachée, 1 = haute)", Range(0,1)) = 1
        _Bend ("Force du vent", Float) = 1
        _GustColor ("Éclat des rafales", Color) = (1, 0.92, 0.66, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GustColor;
                float _Grow;
                float _Bend;
            CBUFFER_END

            float4 _LoomaWind;          // xy = direction, z = vitesse, w = rafale
            float4 _LoomaTouch;         // xyz = doigt, w = force
            half4 _LoomaSkyAmbient;
            half4 _LoomaGroundAmbient;

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 root : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4  color      : COLOR;      // a = éclat de la rafale
                half2  data       : TEXCOORD1;  // x = souplesse, y = brume
            };

            float Hash(float2 q) { return frac(sin(dot(q, float2(127.1, 311.7))) * 43758.5453); }
            float VNoise(float2 q)
            {
                float2 i = floor(q), f = frac(q);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 root = v.root;
                float2 wd = _LoomaWind.xy;
                float t = _Time.y;
                // rafales : larges bandes qui avancent dans le sens du vent, plus un frisson propre à chaque brin
                float2 across = float2(-wd.y, wd.x);
                float2 q = float2(dot(root.xz, wd) * 0.16 - t * 0.62, dot(root.xz, across) * 0.07);
                float gust = VNoise(q) * 0.7 + VNoise(q * 2.3 + 5.1) * 0.3;
                gust = smoothstep(0.35, 0.85, gust);
                float flutter = sin(t * (3.0 + v.uv.y * 2.5) + v.uv.y * 40.0) * 0.07 * (0.4 + gust);

                float cam = distance(root, _WorldSpaceCameraPos);
                float grow = _Grow * saturate((cam - 0.9) / 1.4);   // rien ne bouche l'objectif
                float3 p = root + (v.positionOS.xyz - root) * grow;
                float h = max(v.positionOS.y - root.y, 0.0) * grow;
                float bend = (0.16 + gust * 0.75 + flutter + _LoomaWind.w * 0.2) * _Bend * v.uv.x;
                p.xz += wd * bend * h;
                p.y -= bend * bend * 0.32 * h;

                float2 away = root.xz - _LoomaTouch.xz;
                float fall = saturate(1.0 - length(away) / 1.6) * _LoomaTouch.w * v.uv.x;
                p.xz += normalize(away + 1e-3) * fall * 0.4;

                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.color = half4(v.color.rgb, gust * v.uv.x);
                o.data = half2(v.uv.x, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = L.shadowAttenuation;
                half3 V = normalize(i.positionWS - _WorldSpaceCameraPos);
                // brins à contre-jour : la lumière traverse les pointes
                half through = pow(saturate(dot(V, L.direction)), 3.0) * i.data.x;
                half3 albedo = lerp(i.color.rgb, i.color.rgb * _GustColor.rgb * 1.55, i.color.a * 0.7);
                half3 amb = lerp(_LoomaGroundAmbient.rgb, _LoomaSkyAmbient.rgb, 0.4 + 0.6 * i.data.x);
                half3 col = albedo * (L.color * lerp(0.25, 1.0, shadow) * (0.30 + 0.45 * i.data.x + through * 1.1) + amb * (0.45 + 0.55 * i.data.x));
                return half4(MixFog(col, i.data.y), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
