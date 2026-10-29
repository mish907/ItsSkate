// The skater and the board's printed parts: Standard lighting, a texture (deck graphics, grip,
// fabric weave) and vertex colours (the body is one mesh with its clothes painted in).
// Vertex colour RGB is linear albedo, A scales smoothness.
Shader "FlickCity/Character"
{
    Properties
    {
        _Color ("Tint (linear)", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        float4 _Color;
        half _Glossiness, _Metallic;

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half4 t = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = t.rgb * IN.color.rgb * _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(_Glossiness * IN.color.a * t.a);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
