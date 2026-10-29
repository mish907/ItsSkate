// The city's surfaces: Standard lighting plus world-space (triplanar) detail, so boxes of any size
// get concrete grain, sidewalk joints, asphalt aggregate, bricks, planks or window frames
// without UVs. The detail texture is made in code (Palette.cs):
// R = tone, G = big blotches, B = gloss variation, A = joints (top faces only).
Shader "FlickCity/World"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.1
        _Metallic ("Metallic", Range(0,1)) = 0
        _DetailTex ("Detail (R tone, G blotches, B gloss, A joints)", 2D) = "gray" {}
        _DetailScale ("Detail tiles per metre", Float) = 1
        _DetailStrength ("Tone variation", Range(0,1)) = 0
        _MacroStrength ("Blotches", Range(0,1)) = 0
        _GlossVariation ("Gloss variation", Range(0,1)) = 0
        _JointStrength ("Joints", Range(0,1)) = 0
        _Grime ("Grime at the foot of walls", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _DetailTex;
        fixed4 _Color;
        half _Glossiness, _Metallic, _DetailStrength, _MacroStrength, _GlossVariation, _JointStrength, _Grime;
        float _DetailScale;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.worldNormal);
            float3 w = n * n;
            w *= w;
            w /= w.x + w.y + w.z;

            float3 p = IN.worldPos * _DetailScale;
            half4 dx = tex2D(_DetailTex, p.zy);
            half4 dy = tex2D(_DetailTex, p.xz);
            half4 dz = tex2D(_DetailTex, p.xy);
            half4 d = dx * w.x + dy * w.y + dz * w.z;
            // big blotches every ~25 m break up the tiling
            half macro = tex2D(_DetailTex, IN.worldPos.xz * 0.043).g;

            half tone = 1 + (d.r - 0.5h) * 2 * _DetailStrength;
            tone *= 1 + (macro - 0.5h) * 2 * _MacroStrength;
            tone *= 1 - dy.a * w.y * _JointStrength;
            // walls get dirtier toward the street
            tone *= 1 - _Grime * 0.35h * saturate(1 - (IN.worldPos.y - 0.15) / 1.2) * (1 - w.y);

            o.Albedo = _Color.rgb * tone;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(_Glossiness * (1 + (d.b - 0.5h) * 2 * _GlossVariation) * (1 - dy.a * w.y * _JointStrength));
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
