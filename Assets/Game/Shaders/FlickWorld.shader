// The city's surfaces (URP): physically based lighting plus world-space (triplanar) detail, so boxes of any
// size get concrete grain, sidewalk joints, asphalt aggregate, bricks, planks or window frames without UVs,
// and the same pattern as a bump. The detail textures are made in code (Palette.cs):
// _DetailTex  R = tone, G = big blotches, B = gloss variation, A = joints (top faces only).
// _DetailBump RG = the pattern's slope as a tangent-space normal's xy (0.5 = flat).
Shader "FlickCity/World"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.1
        _Metallic ("Metallic", Range(0,1)) = 0
        _DetailTex ("Detail (R tone, G blotches, B gloss, A joints)", 2D) = "gray" {}
        _DetailBump ("Detail slope (RG)", 2D) = "gray" {}
        _DetailScale ("Detail tiles per metre", Float) = 1
        _DetailStrength ("Tone variation", Range(0,1)) = 0
        _MacroStrength ("Blotches", Range(0,1)) = 0
        _GlossVariation ("Gloss variation", Range(0,1)) = 0
        _JointStrength ("Joints", Range(0,1)) = 0
        _Grime ("Grime at the foot of walls", Range(0,1)) = 0
        _Bump ("Bump", Range(0,2)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Glossiness, _Metallic, _DetailStrength, _MacroStrength, _GlossVariation, _JointStrength, _Grime, _Bump;
            float _DetailScale;
        CBUFFER_END
        TEXTURE2D(_DetailTex); SAMPLER(sampler_DetailTex);
        TEXTURE2D(_DetailBump); SAMPLER(sampler_DetailBump);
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 w = n * n;
                w *= w;
                w /= w.x + w.y + w.z;

                float3 p = i.positionWS * _DetailScale;
                half4 dx = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, p.zy);
                half4 dy = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, p.xz);
                half4 dz = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, p.xy);
                half4 d = dx * w.x + dy * w.y + dz * w.z;
                // big blotches every ~25 m break up the tiling
                half macro = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, i.positionWS.xz * 0.043).g;

                half tone = 1 + (d.r - 0.5h) * 2 * _DetailStrength;
                tone *= 1 + (macro - 0.5h) * 2 * _MacroStrength;
                half joint = dy.a * w.y * _JointStrength;
                tone *= 1 - joint;
                // walls get dirtier toward the street
                half grime = _Grime * 0.35h * saturate(1 - (i.positionWS.y - 0.15) / 1.2) * (1 - w.y);
                tone *= 1 - grime;

                // the pattern's bump, blended per plane ("whiteout" blend: the slopes are added to the face's normal)
                half2 bx = (SAMPLE_TEXTURE2D(_DetailBump, sampler_DetailBump, p.zy).rg * 2 - 1) * _Bump;
                half2 by = (SAMPLE_TEXTURE2D(_DetailBump, sampler_DetailBump, p.xz).rg * 2 - 1) * _Bump;
                half2 bz = (SAMPLE_TEXTURE2D(_DetailBump, sampler_DetailBump, p.xy).rg * 2 - 1) * _Bump;
                float3 nb = float3(n.x, n.y + bx.y, n.z + bx.x) * w.x
                          + float3(by.x + n.x, n.y, by.y + n.z) * w.y
                          + float3(bz.x + n.x, bz.y + n.y, n.z) * w.z;
                nb = normalize(nb);

                SurfaceData s = (SurfaceData)0;
                s.albedo = _Color.rgb * tone;
                s.metallic = _Metallic;
                s.smoothness = saturate(_Glossiness * (1 + (d.b - 0.5h) * 2 * _GlossVariation) * (1 - joint));
                // joints and the dirt at the foot of walls catch less light from the sky
                s.occlusion = (1 - joint * 0.8h) * (1 - grime * 0.6h);
                s.alpha = 1;

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = nb;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fogFactor;
                input.bakedGI = SampleSH(nb);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                half4 c = UniversalFragmentPBR(input, s);
                c.rgb = MixFog(c.rgb, i.fogFactor);
                return half4(c.rgb, 1);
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
