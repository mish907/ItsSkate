// Real people (URP): the Rocketbox avatars' painted textures (colour, normal map, specular read as smoothness),
// lit physically based. Skin (_Skin) lets light wrap round the terminator and turns shadow edges warm, like the
// code-built skater's; hair and eyelash cards (_ALPHATEST_ON) are cut out of the colour's alpha and drawn from
// both sides. Hair casts no shadow and no ambient occlusion (its strands would speckle the skin under it).
Shader "FlickCity/Human"
{
    Properties
    {
        _BaseMap ("Colour (A = coverage for hair)", 2D) = "white" {}
        _BumpMap ("Normal map", 2D) = "bump" {}
        _SpecMap ("Specular (read as smoothness)", 2D) = "black" {}
        _Smoothness ("Smoothness at full specular", Range(0, 1)) = 0.5
        _Skin ("Skin scattering", Range(0, 1)) = 0
        _Cutoff ("Alpha cut-off", Range(0, 1)) = 0.4
        _Cull ("Cull (0 off, 2 back)", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half _Smoothness, _Skin, _Cutoff, _Cull;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_SpecMap); SAMPLER(sampler_SpecMap);

        void ClipAlpha(float2 uv)
        {
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #if defined(_ALPHATEST_ON)
                    clip(base.a - _Cutoff);
                #endif
                // the back of a hair card faces the other way
                float side = IS_FRONT_VFACE(face, 1.0, -1.0);
                float3 N0 = normalize(i.normalWS) * side;
                float3 T = normalize(i.tangentWS.xyz);
                float3 B = cross(N0, T) * i.tangentWS.w;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), 1.0h);
                float3 N = normalize(T * nTS.x + B * nTS.y + N0 * nTS.z);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                half spec = SAMPLE_TEXTURE2D(_SpecMap, sampler_SpecMap, i.uv).r;
                half smooth = saturate(0.12h + spec * _Smoothness);
                BRDFData brdf;
                half alpha = 1;
                InitializeBRDFData(base.rgb, 0, half3(0, 0, 0), smooth, alpha, brdf);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord, i.positionWS, half4(1, 1, 1, 1));
                half aoDirect = 1, aoIndirect = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    aoDirect = ao.directAmbientOcclusion;
                    aoIndirect = ao.indirectAmbientOcclusion;
                #endif
                half3 L = light.direction;
                half nl = dot(N, L);
                half shadow = light.shadowAttenuation * light.distanceAttenuation;

                // skin: light wraps round the terminator and comes out red, shadow edges go warm, thin parts glow
                // when the sun is behind them
                half3 wrap = half3(0.36h, 0.16h, 0.1h) * _Skin;
                half3 d = saturate((nl + wrap) / (1 + wrap));
                half3 s3 = pow(half3(shadow, shadow, shadow), lerp(half3(1, 1, 1), half3(0.75h, 1.0h, 1.08h), _Skin));
                half back = pow(saturate(dot(V, -L)), 4) * 0.07h * saturate(1 - nl) * _Skin;
                half3 diffuse = brdf.diffuse * (d * s3 + back * half3(1.0h, 0.32h, 0.18h) * shadow);
                half3 specular = brdf.specular * DirectBRDFSpecular(brdf, N, L, V) * saturate(nl) * shadow;

                half3 color = (diffuse + specular) * light.color * aoDirect;
                color += GlobalIllumination(brdf, SampleSH(N), aoIndirect, i.positionWS, N, V);
                color = MixFog(color, i.fogFactor);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // hair and lashes cast no shadow: their strands would sprinkle noisy specks over the face
                #if defined(_ALPHATEST_ON)
                    clip(-1);
                #endif
                return 0;
            }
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _ALPHATEST_ON

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                ClipAlpha(i.uv);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _ALPHATEST_ON

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // nor ambient occlusion, for the same reason
                #if defined(_ALPHATEST_ON)
                    clip(-1);
                #endif
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
