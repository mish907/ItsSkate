// The HUD's mini map (MiniMap.cs): a round window onto the top-down picture of the map taken when it loaded, turned
// so the way the camera looks is up, with an arrow for the skater in the middle. Drawn with Graphics.DrawTexture in
// the HUD's OnGUI. _MainTex is that picture; MiniMap.cs sets the rest every frame.
Shader "FlickCity/MiniMap"
{
    Properties
    {
        _MainTex ("Map from above", 2D) = "black" {}
        _Center ("Skater on the map (uv)", Vector) = (0.5, 0.5, 0, 0)
        _View ("x radius (uv), y z sin cos of the heading, w opacity", Vector) = (0.1, 0, 1, 0.9)
        _Arrow ("xy the skater's heading on the map (sin, cos), z size", Vector) = (0, 1, 0.13, 0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Center, _View, _Arrow;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            // inside the skater's arrow (pointing up the q frame's y), with a notch at the back: 1 inside, 0 out
            float ArrowMask(float2 q, float size, float aa)
            {
                float tip = size, back = -size * 0.75;
                float t = (tip - q.y) / (tip - back);                // 0 at the tip .. 1 at the back corners
                float edge = t * size * 0.8 - abs(q.x);              // distance in from the sides
                float notch = q.y - (back + abs(q.x) * 0.55 + size * 0.35);
                float d = min(min(edge, notch), tip - q.y);
                return smoothstep(-aa, aa, d);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;                       // -1 .. 1, up is where the camera looks
                float r = length(p);
                float aa = max(fwidth(r), 1e-4) * 1.5;
                float inside = 1.0 - smoothstep(1.0 - aa, 1.0, r);

                // turn the window round to the heading: screen up is (sin, cos) of it on the map
                float s = _View.y, c = _View.z;
                float2 w = float2(c * p.x + s * p.y, -s * p.x + c * p.y);
                float2 uv = _Center.xy + w * _View.x;
                half3 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                bool outside = uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0;
                col = outside ? half3(0.10, 0.11, 0.13) : col;
                col *= lerp(1.0, 0.72, smoothstep(0.55, 0.92, r));  // darker toward the rim

                // the rim
                float ring = smoothstep(0.91 - aa, 0.91, r);
                col = lerp(col, half3(0.05, 0.06, 0.08), ring);

                // the skater: a gold arrow with a dark outline
                float2 q = float2(_Arrow.y * p.x - _Arrow.x * p.y, _Arrow.x * p.x + _Arrow.y * p.y);
                float size = _Arrow.z;
                float outline = ArrowMask(q, size * 1.35, aa);
                float body = ArrowMask(q, size, aa);
                col = lerp(col, half3(0.04, 0.04, 0.05), outline);
                col = lerp(col, half3(1.0, 0.8, 0.22), body);

                return half4(col, inside * _View.w);
            }
            ENDHLSL
        }
    }
}
