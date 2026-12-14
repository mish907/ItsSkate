// Wear on the ground (Grime.cs): oil stains, cracks, tyre marks, gum, scuffs, dust, sand and leaves, as flat cards
// lying just above the surface. Each is its own colour, lit like the ground (sun, shadow, sky) and blended over it by
// its alpha, so pale dust shows on dark asphalt and dark oil on pale concrete. They go into the haze like everything
// else, and fade out where they're only a few pixels across.
Shader "FlickCity/Decal"
{
    Properties
    {
        _BaseMap ("Wear (RGB = colour, A = coverage)", 2D) = "white" {}
        _Fade ("Fade from, to (m)", Vector) = (50, 90, 0, 0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" "IgnoreProjector"="True" }

        Pass
        {
            Name "Wear"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FlickAtmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Fade;
                half _Smoothness;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;   // rgb shades the colour, a is how strong this one is
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 tint : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = IN.uv;
                float d = distance(ws, GetCameraPositionWS());
                o.tint = half4(IN.color.rgb, IN.color.a * saturate((_Fade.y - d) / max(_Fade.y - _Fade.x, 1.0)));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half alpha = t.a * i.tint.a;
                if (alpha < 0.004h) discard;

                SurfaceData s = (SurfaceData)0;
                s.albedo = t.rgb * i.tint.rgb;
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.alpha = 1;

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = half3(0, 1, 0);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                half4 col = UniversalFragmentPBR(input, s);
                col.rgb = FlickAtmosphere(col.rgb, i.positionWS);
                return half4(col.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
