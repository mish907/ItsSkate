// The sky (URP skybox), like a clear afternoon: a deep blue overhead that pales toward a bright, milky horizon
// (more air to look through there), whiter and warmer round the sun where the haze scatters its light forward, and
// a layer of drifting fair-weather clouds. The clouds are lit from the sun's side: each point looks a little way
// toward the sun through the cloud, so thick middles and the far sides shade grey-blue and thin edges glow when
// the sun is behind them. The horizon is the same haze the city fades into (FlickAtmosphere.hlsl), so far
// buildings melt into it. The clouds' noise texture is made in code (Sky.cs): R = big puffy shapes, G = finer
// detail. Sky.cs also sets the colours, the haze and _SunDir from the scene's sun.
Shader "FlickCity/Sky"
{
    Properties
    {
        _ZenithColor ("Overhead", Color) = (0.50, 0.67, 0.91, 1)
        _HorizonColor ("Horizon haze (when Sky.cs hasn't set the haze)", Color) = (0.74, 0.82, 0.90, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.86, 1)
        _SunDir ("Toward the sun", Vector) = (0.4, 0.64, 0.6, 0)
        _CloudTex ("Cloud noise (R shapes, G detail)", 2D) = "black" {}
        _CloudCover ("Cloud cover", Range(0, 1)) = 0.4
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
            #include "FlickAtmosphere.hlsl"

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

            // the cloud sheet's density at uv: big shapes with finer detail eaten out of their edges
            half Cloud(float2 uv, half edge)
            {
                half shape = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, uv).r;
                half detail = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, uv * 3.7 + 0.31).g;
                half n = shape * 0.74h + detail * 0.26h;
                return saturate((n - edge) / 0.3h);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 sunDir = normalize(_SunDir.xyz);
                half sd = saturate(dot(d, sunDir));

                // the horizon is the city's haze (or the material's colour before Sky.cs has set it)
                bool hazeSet = _FlickAtmoHaze.a > 0.5;
                half3 horizon = hazeSet ? FlickHazeColor(d) : _HorizonColor.rgb;
                // Overhead the air is thin and deep blue; toward the horizon there's more of it to look through and
                // it whitens. Below the horizon it stays haze (the ground's own haze meets it there).
                float up = saturate(h);
                half3 sky = lerp(horizon, _ZenithColor.rgb, (half)(1.0 - (1.0 - up) * (1.0 - up)));
                // a bright, white glow round the sun (forward scattering), wider and fainter further out
                half sd2 = sd * sd, sd8 = sd2 * sd2 * sd2 * sd2;
                half sd64 = sd8 * sd8 * sd8 * sd8 * sd8 * sd8 * sd8 * sd8;
                sky += _SunColor.rgb * (sd8 * 0.10h + sd64 * 0.45h) * (1.0h - (half)up * 0.4h);

                // the cloud layer: a flat sheet overhead, seen in perspective, thinning out toward the horizon
                // (worked out everywhere, so the texture's mipmaps have their screen gradients; none below the horizon)
                {
                    float hc = max(h, 0.0);
                    float2 uv = d.xz / (hc + 0.15) * _CloudScale + _Time.y * _CloudSpeed * float2(1.0, 0.4);
                    half edge = 1.0h - _CloudCover;
                    half dens = Cloud(uv, edge);
                    // a little way toward the sun through the cloud: how much of it the light comes through
                    float2 toSun = normalize(sunDir.xz + 1e-4) * 0.035;
                    half towardSun = Cloud(uv + toSun, edge) * 0.6h + Cloud(uv + toSun * 2.2, edge) * 0.4h;
                    half lit = exp(-towardSun * 2.4h);
                    // sunlit white tops, grey-blue shaded bodies lit by the sky
                    half3 shade = lerp(horizon, _ZenithColor.rgb, 0.35h) * 0.9h + 0.06h;
                    half3 sunlit = lerp(half3(1.0h, 1.0h, 1.0h), _SunColor.rgb, 0.35h) * 1.12h;
                    half3 cloud = lerp(shade, sunlit, lit);
                    // thin edges with the sun behind them glow (silver linings)
                    cloud += _SunColor.rgb * (1.0h - dens) * sd8 * 1.4h;
                    half fade = smoothstep(0.0, 0.25, hc);
                    half cover = saturate(dens * 1.6h) * fade;
                    // far clouds sink into the horizon haze
                    cloud = lerp(horizon, cloud, (half)smoothstep(0.0, 0.35, hc));
                    sky = lerp(sky, cloud, cover * 0.95h);
                }

                // the sun's disc, bright enough to bloom
                sky += _SunColor.rgb * smoothstep(0.99955, 0.9998, dot(d, sunDir)) * 30.0;
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
