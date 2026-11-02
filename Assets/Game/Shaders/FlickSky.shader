// The sky (URP skybox): a bright blue overhead that pales into a hazy horizon matching the fog, the sun with a
// glow round it, and a layer of drifting fair-weather clouds, lit on the side toward the sun with grey bases.
// The clouds' noise texture is made in code (Sky.cs): R = big puffy shapes, G = finer detail. Sky.cs also sets
// the colours and _SunDir from the scene's sun.
Shader "FlickCity/Sky"
{
    Properties
    {
        _ZenithColor ("Overhead", Color) = (0.25, 0.50, 0.86, 1)
        _HorizonColor ("Horizon haze", Color) = (0.74, 0.82, 0.90, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.86, 1)
        _SunDir ("Toward the sun", Vector) = (0.4, 0.64, 0.6, 0)
        _CloudTex ("Cloud noise (R shapes, G detail)", 2D) = "black" {}
        _CloudCover ("Cloud cover", Range(0, 1)) = 0.42
        _CloudScale ("Cloud scale", Float) = 0.22
        _CloudSpeed ("Cloud drift", Float) = 0.004
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _HorizonColor, _SunColor;
                float4 _SunDir;
                half _CloudCover;
                float _CloudScale, _CloudSpeed;
            CBUFFER_END
            TEXTURE2D(_CloudTex); SAMPLER(sampler_CloudTex);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 sunDir = normalize(_SunDir.xyz);
                float sd = dot(d, sunDir);

                // blue overhead, pale haze low down; below the horizon it stays haze so it meets the fog
                float up = saturate(h);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, 0.5));
                half3 glow = _SunColor.rgb * (pow(saturate(sd), 8.0) * 0.25 + pow(saturate(sd), 90.0) * 0.6);
                sky += glow * (1.0 - up * 0.5);

                // the cloud layer: a flat sheet overhead, seen in perspective, thinning out toward the horizon
                if (h > 0.0)
                {
                    float2 uv = d.xz / (h + 0.15) * _CloudScale + _Time.y * _CloudSpeed * float2(1.0, 0.4);
                    half shape = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, uv).r;
                    half detail = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, uv * 3.7 + 0.31).g;
                    half n = shape * 0.72 + detail * 0.28;
                    half edge = 1.0 - _CloudCover;
                    half cover = smoothstep(edge, edge + 0.22, n) * smoothstep(0.02, 0.22, h);
                    // thick middles are bright, thin edges let the blue through; the side toward the sun shines
                    half thick = saturate((n - edge) * 3.0);
                    half3 cloud = lerp(half3(1.02, 1.02, 1.04), half3(0.70, 0.74, 0.82), thick * 0.55);
                    cloud += _SunColor.rgb * pow(saturate(sd), 4.0) * 0.35;
                    sky = lerp(sky, cloud, cover * 0.92);
                }

                // the sun's disc, bright enough to bloom
                sky += _SunColor.rgb * smoothstep(0.99955, 0.9998, sd) * 30.0;
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
