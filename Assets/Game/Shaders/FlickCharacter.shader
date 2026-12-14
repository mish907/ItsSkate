// The skater and the board's printed parts (URP). Vertex colours are linear albedo with smoothness in A.
// The board's parts use _MainTex as a plain texture (deck graphic, grip, wheels). The body (_Body = 1) is one
// mesh that says what each part is made of in uv2.x (MeshKit.Kind), and each is lit its own way:
//   skin  light scatters under it: it wraps round the terminator, shadow edges turn warm, thin parts glow red
//         when the sun is behind them;
//   hair  strands, with Kajiya-Kay highlights running across them (a white one and a tinted one);
//   cloth the weave (cotton, denim twill or knit ribs) and big creases from _MainTex as tone and bump, and a
//         soft sheen at grazing angles from the fibres;
//   eyes, rubber and anything else: plain physically based lighting.
Shader "FlickCity/Character"
{
    Properties
    {
        _Color ("Tint (linear)", Color) = (1,1,1,1)
        _MainTex ("Albedo, or the body's fabrics (R cotton, G denim, B knit, A creases)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _Body ("Body: materials per vertex", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            half4 _Color;
            half _Glossiness, _Metallic, _Body;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FlickAtmosphere.hlsl"

            // MeshKit.Kind
            #define KIND_SKIN 1
            #define KIND_HAIR 2
            #define KIND_CLOTH 3
            #define KIND_DENIM 4
            #define KIND_KNIT 7

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 kind : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float kind : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                half4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.kind = v.kind.x * _Body;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.color = v.color;
                return o;
            }

            float Hash1(float x) { return frac(sin(x * 12.9898) * 43758.5453); }

            // Kajiya-Kay: bright where the half vector is square to the strand
            half StrandSpec(half3 t, half3 h, half power)
            {
                half th = dot(t, h);
                return pow(sqrt(saturate(1 - th * th)), power);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N0 = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                int kind = (int)(i.kind + 0.5);

                // a tangent frame from screen derivatives: the meshes are made in code and carry no tangents
                float3 dp1 = ddx(i.positionWS), dp2 = ddy(i.positionWS);
                float2 duv1 = ddx(i.uv), duv2 = ddy(i.uv);
                float3 dp2perp = cross(dp2, N0), dp1perp = cross(N0, dp1);
                float3 T = dp2perp * duv1.x + dp1perp * duv2.x;
                float3 B = dp2perp * duv1.y + dp1perp * duv2.y;
                float frame = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-24));
                T *= frame;
                B *= frame;

                // fabric: its weave and the big creases, as tone and as a bump (sampled for every pixel, so the
                // texture's mip selection never sits inside a branch)
                half4 mask = kind == KIND_CLOTH ? half4(1, 0, 0, 0) : kind == KIND_DENIM ? half4(0, 1, 0, 0)
                           : kind == KIND_KNIT ? half4(0, 0, 1, 0) : half4(0, 0, 0, 0);
                half fabric = mask.r + mask.g + mask.b;
                float2 wuv = i.uv * (kind == KIND_DENIM ? 2.5 : kind == KIND_KNIT ? 1.5 : 1.0);
                float e = _MainTex_TexelSize.x;
                half4 t0 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, wuv);
                half4 tu = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, wuv + float2(e, 0));
                half4 tv = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, wuv + float2(0, e));
                float2 cuv = i.uv * float2(0.22, 0.5);
                half c0 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, cuv).a;
                half cu = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, cuv + float2(e * 2, 0)).a;
                half cv = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, cuv + float2(0, e * 2)).a;
                half weave = dot(t0, mask);
                half2 slope = half2(dot(tu - t0, mask), dot(tv - t0, mask)) * 2.0h
                            + half2(cu - c0, cv - c0) * (1.6h * fabric);
                float3 N = normalize(N0 - (T * slope.x + B * slope.y));

                // hair strands across the head (fading out once they're thinner than a pixel)
                float su = i.uv.x * 110.0;
                float s0 = Hash1(floor(su)), s1 = Hash1(floor(su) + 1);
                float strand = lerp(s0, s1, smoothstep(0, 1, frac(su))) - 0.5;
                strand *= saturate(1.5 - fwidth(su));

                half3 albedo = i.color.rgb * _Color.rgb;
                half smooth = i.color.a;
                half metallic = 0;
                half occlusion = 1;
                if (_Body < 0.5)
                {
                    albedo *= t0.rgb;
                    smooth = saturate(_Glossiness * i.color.a * t0.a);
                    metallic = _Metallic;
                }
                else if (fabric > 0)
                {
                    albedo *= 1 + (weave - 0.5h) * 0.25h;
                    // indigo warp over white weft: the twill's raised lines show lighter
                    if (kind == KIND_DENIM) albedo = lerp(albedo, albedo * 0.55h + half3(0.1h, 0.11h, 0.13h), saturate((weave - 0.45h) * 1.6h));
                    // the folds of a crease catch a little less light
                    occlusion = 1 - (1 - c0) * 0.16h;
                }
                else if (kind == KIND_HAIR) albedo *= 1 + strand * 0.6;

                BRDFData brdf;
                half alpha = 1;
                InitializeBRDFData(albedo, metallic, half3(0, 0, 0), smooth, alpha, brdf);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord, i.positionWS, half4(1, 1, 1, 1));
                half aoDirect = 1, aoIndirect = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    aoDirect = ao.directAmbientOcclusion;
                    aoIndirect = ao.indirectAmbientOcclusion;
                #endif
                half3 L = light.direction;
                half3 H = SafeNormalize(L + V);
                half nl = dot(N, L);
                half shadow = light.shadowAttenuation * light.distanceAttenuation;
                half3 sun = light.color * aoDirect;

                half3 diffuse = brdf.diffuse * saturate(nl) * shadow;
                half3 specular = brdf.specular * DirectBRDFSpecular(brdf, N, L, V) * saturate(nl) * shadow;
                half3 sheen = 0;
                if (kind == KIND_SKIN)
                {
                    // light wraps round the terminator and comes out red; shadow edges go warm
                    half3 wrap = half3(0.36h, 0.16h, 0.1h);
                    half3 d = saturate((nl + wrap) / (1 + wrap));
                    half3 s3 = pow(half3(shadow, shadow, shadow), half3(0.55h, 1.0h, 1.15h));
                    // ears, nose and fingers glow when the sun is behind them
                    half back = pow(saturate(dot(V, -L)), 4) * 0.2h * saturate(1 - nl);
                    diffuse = brdf.diffuse * (d * s3 + back * half3(1.0h, 0.32h, 0.18h) * shadow);
                }
                else if (kind == KIND_HAIR)
                {
                    half3 t = normalize(B + N * strand * 0.5);
                    half spec1 = StrandSpec(normalize(t + N * 0.1h), H, 120);
                    half spec2 = StrandSpec(normalize(t - N * 0.15h), H, 22);
                    half lit = saturate(nl * 0.5h + 0.5h) * shadow;
                    diffuse = brdf.diffuse * saturate(nl * 0.7h + 0.3h) * shadow;
                    specular = (spec1 * 0.1h + spec2 * albedo * (0.6h + strand)) * lit;
                }
                else if (fabric > 0)
                {
                    // fibres scatter light at grazing angles
                    half rim = pow(1 - saturate(dot(N, V)), 4);
                    sheen = lerp(albedo, half3(1, 1, 1), 0.2h) * rim * (kind == KIND_KNIT ? 0.55h : 0.4h);
                    diffuse = brdf.diffuse * saturate(nl * 0.85h + 0.15h) * shadow;
                    specular *= 0.35h;
                }

                half3 color = (diffuse + specular + sheen * saturate(nl * 0.5h + 0.5h) * shadow) * sun * occlusion;
                half3 sky = SampleSH(N);
                color += GlobalIllumination(brdf, sky, aoIndirect * occlusion, i.positionWS, N, V);
                color += sheen * sky * aoIndirect * occlusion;
                color = FlickAtmosphere(color, i.positionWS);
                return half4(color, 1);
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

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    FallBack Off
}
