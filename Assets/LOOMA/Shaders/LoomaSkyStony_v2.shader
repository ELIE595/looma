Shader "LOOMA/SkyStonyV2"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.77, 0.86, 0.75, 1)
        _Zenith ("Zénith", Color) = (0.25, 0.57, 0.72, 1)
        _Cloud ("Nuages", Color) = (0.96, 0.91, 0.77, 1)
        _SunColor ("Soleil", Color) = (1, 0.82, 0.54, 1)
        _SunDirection ("Direction du soleil", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon, _Zenith, _Cloud, _SunColor;
                float4 _SunDirection;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.direction = v.positionOS.xyz;
                return o;
            }
            float hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float noise(float2 p)
            {
                float2 a = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(a), hash(a + float2(1, 0)), f.x),
                            lerp(hash(a + float2(0, 1)), hash(a + 1), f.x), f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                half3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(d.y), 0.65));
                float2 uv = d.xz / max(d.y + 0.22, 0.12) * 1.45;
                uv += float2(_Time.y * 0.009, _Time.y * 0.003);
                float cloud = noise(uv) * 0.68 + noise(uv * 2.07 + 8.2) * 0.32;
                cloud = smoothstep(0.57, 0.85, cloud) * smoothstep(0.03, 0.24, d.y);
                col = lerp(col, _Cloud.rgb, cloud * 0.38);
                half sun = saturate(dot(d, normalize(_SunDirection.xyz)));
                col += _SunColor.rgb * (pow(sun, 160) * 0.22 + pow(sun, 1800) * 1.3);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
