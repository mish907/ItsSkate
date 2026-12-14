// The real people's lit pass (FlickHuman.shader), shared by the forward pass and hair's soft-edge pass (HAIR_EDGES).
#ifndef FLICK_HUMAN_LIT
#define FLICK_HUMAN_LIT

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "FlickAtmosphere.hlsl"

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
    #if defined(HAIR_EDGES)
        // only hair, and only the wisps the forward pass left out
        #if !defined(_ALPHATEST_ON)
            clip(-1);
        #endif
        clip(base.a - 0.04h);
        clip(_Cutoff - base.a);
    #elif defined(_ALPHATEST_ON)
        clip(base.a - _Cutoff);
    #endif
    // the back of a hair card faces the other way
    float side = IS_FRONT_VFACE(face, 1.0, -1.0);
    float3 N0 = normalize(i.normalWS) * side;
    float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
    float3 N;
    #if defined(_ALPHATEST_ON)
        // Hair is lit as one soft mass round the head rather than card by card (each card facing its own way lit it in
        // stripes, and the sky glanced off them blue): the normal points out from the middle of the hair.
        float3 out_ = i.positionWS - _HeadPos.xyz;
        N = dot(out_, out_) > 1e-6 && _HeadPos.w > 0.5 ? normalize(lerp(N0, normalize(out_), 0.8)) : N0;
    #else
        float3 T = normalize(i.tangentWS.xyz);
        float3 B = cross(N0, T) * i.tangentWS.w;
        half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), 1.0h);
        N = normalize(T * nTS.x + B * nTS.y + N0 * nTS.z);
    #endif

    half spec = SAMPLE_TEXTURE2D(_SpecMap, sampler_SpecMap, i.uv).r;
    half smooth = saturate(0.12h + spec * _Smoothness);
    BRDFData brdf;
    half alpha = 1;
    InitializeBRDFData(base.rgb, 0, half3(0, 0, 0), smooth, alpha, brdf);

    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    Light light = GetMainLight(shadowCoord, i.positionWS, half4(1, 1, 1, 1));
    half aoDirect = 1, aoIndirect = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION) && !defined(HAIR_EDGES)
        AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
        // (only partly: at a face's size the screen-space occlusion is coarse, and its noise speckled the skin)
        aoDirect = lerp(1, ao.directAmbientOcclusion, 0.3h);
        aoIndirect = lerp(1, ao.indirectAmbientOcclusion, 0.35h);
    #endif
    half3 L = light.direction;
    half nl = dot(N, L);
    half shadow = light.shadowAttenuation * light.distanceAttenuation;

    // skin: light wraps round the terminator a little warmer, shadow edges go a little warm, thin parts glow when the
    // sun is behind them (gentler than before: strong, it turned the edges of the face orange); hair wraps too, softly
    half3 wrap = half3(0.24h, 0.13h, 0.1h) * _Skin;
    #if defined(_ALPHATEST_ON)
        wrap = half3(0.3h, 0.3h, 0.3h);
    #endif
    half3 d = saturate((nl + wrap) / (1 + wrap));
    half3 s3 = pow(half3(shadow, shadow, shadow), lerp(half3(1, 1, 1), half3(0.85h, 1.0h, 1.04h), _Skin));
    half back = pow(abs(saturate(dot(V, -L))), 4) * 0.05h * saturate(1 - nl) * _Skin;
    half3 diffuse = brdf.diffuse * (d * s3 + back * half3(1.0h, 0.4h, 0.25h) * shadow);
    half3 specular = brdf.specular * DirectBRDFSpecular(brdf, N, L, V) * saturate(nl) * shadow;
    #if defined(_ALPHATEST_ON)
        specular *= 0.3h;
    #endif
    half3 color = (diffuse + specular) * light.color * aoDirect;

    // Light all round: the sky and ground's ambient, with more of it on the shadow side than the world gets (_Fill: a
    // face turned from the sun on a bright street is lit by the pavement, not black), and a soft rim of sky light
    // round the edge so the rider stands out from the street behind
    half3 sh = SampleSH(N);
    half away = saturate(0.5h - 0.5h * nl);
    half3 ambient = sh * (1 + (_Fill - 1) * away);
    half rim = pow(abs(1 - saturate(dot(N, V))), 3) * _Rim * (0.4h + 0.6h * away);
    #if defined(_ALPHATEST_ON)
        // no glossy sky reflections off hair cards
        color += brdf.diffuse * ambient * aoIndirect + rim * sh * brdf.diffuse * 2;
    #else
        color += GlobalIllumination(brdf, ambient, aoIndirect, i.positionWS, N, V) + rim * sh * (brdf.diffuse * 2 + 0.04h);
    #endif
    color = FlickAtmosphere(color, i.positionWS);
    #if defined(HAIR_EDGES)
        return half4(color, saturate(base.a / _Cutoff));
    #else
        return half4(color, 1);
    #endif
}

#endif
