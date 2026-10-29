// Post-processing for the camera (PostFX.cs): soft bloom, filmic (ACES) tone mapping,
// a little colour grading and a vignette. Works on the HDR, linear-space camera image.
Shader "Hidden/FlickCity/Post"
{
    Properties
    {
        _MainTex ("", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    half _Threshold, _Knee, _BloomIntensity, _Exposure, _Contrast, _Saturation, _Vignette;
    half3 _Tint;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert (appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    half3 Box4(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb
              + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25h;
    }

    // keep only the bright parts, with a soft knee
    half4 fragPrefilter (v2f i) : SV_Target
    {
        half3 c = Box4(i.uv, 1);
        half br = max(c.r, max(c.g, c.b));
        half soft = clamp(br - _Threshold + _Knee, 0, 2 * _Knee);
        soft = soft * soft / (4 * _Knee + 1e-4h);
        half k = max(soft, br - _Threshold) / max(br, 1e-4h);
        return half4(c * k, 1);
    }

    half4 fragDown (v2f i) : SV_Target { return half4(Box4(i.uv, 1), 1); }
    half4 fragUp (v2f i) : SV_Target { return half4(Box4(i.uv, 0.5), 1); }

    // Narkowicz's fit of the ACES filmic curve
    half3 Aces(half3 x)
    {
        return saturate(x * (2.51h * x + 0.03h) / (x * (2.43h * x + 0.59h) + 0.14h));
    }

    half4 fragFinal (v2f i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_BloomTex, i.uv).rgb * _BloomIntensity;
        c = Aces(c * _Exposure);
        half l = dot(c, half3(0.2126h, 0.7152h, 0.0722h));
        c = lerp(l.xxx, c, _Saturation);
        c = saturate((c - 0.18h) * _Contrast + 0.18h);
        c *= _Tint;
        float2 d = i.uv - 0.5;
        c *= saturate(1 - dot(d, d) * _Vignette);
        // a little noise (in roughly perceptual space) hides banding in the sky
        float n = frac(sin(dot(i.uv * _ScreenParams.xy, float2(12.9898, 78.233))) * 43758.5453);
        c = sqrt(c) + (n - 0.5) / 255.0;
        return half4(c * c, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 prefilter
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPrefilter
            ENDCG
        }
        Pass // 1 downsample
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDown
            ENDCG
        }
        Pass // 2 upsample, added onto the bigger level
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUp
            ENDCG
        }
        Pass // 3 tone map, grade and vignette
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFinal
            ENDCG
        }
    }
    Fallback Off
}
