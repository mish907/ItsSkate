// The city's surfaces (URP): physically based lighting with photo-scanned materials (ambientCG, CC0) drawn in
// world space (triplanar), so boxes of any size get real asphalt, concrete, paving, brick, stone, wood and metal
// without UVs. Building facades are the exception: their meshes carry UVs (in facade tiles) and tangents, so the
// window grid lines up with the floors and corners (_Facade = 1).
// _MainTex  RGB albedo, A smoothness
// _NormTex  RG normal xy (0.5 = flat), B ambient occlusion, A height
// _Photo = 0 draws a plain colour (lines, lamps, glass, cars).
// _FlickMacro (global, set by Palette): tileable noise for big blotches and to hide the tiling.
// _Room: rooms behind glass (FlickInterior.hlsl). 1: a window box's pane, 2: the windows in a facade photo.
Shader "FlickCity/World"
{
    Properties
    {
        _Color ("Colour (plain surfaces)", Color) = (1,1,1,1)
        _Tint ("Photo tint (linear)", Vector) = (1,1,1,1)
        _PhotoMean ("Photo mean (linear), a: how much of its detail to keep", Vector) = (0.5,0.5,0.5,1)
        _Glossiness ("Smoothness (plain)", Range(0,1)) = 0.1
        _SmoothScale ("Smoothness scale (photo)", Range(0,2)) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _MainTex ("Colour (A smoothness)", 2D) = "white" {}
        _NormTex ("Normal xy, AO, height", 2D) = "gray" {}
        _Photo ("Photo surface", Float) = 0
        _Scale ("Tiles per metre", Float) = 1
        _NormalStrength ("Normal strength", Range(0,3)) = 1
        _AOStrength ("Ambient occlusion", Range(0,1)) = 1
        _MacroStrength ("Blotches", Range(0,1)) = 0
        _AntiTile ("Hide tiling on the ground", Range(0,1)) = 0
        _Grime ("Grime at the foot of walls", Range(0,1)) = 0
        _Facade ("Facade (mesh UVs)", Float) = 0
        _Room ("Rooms behind glass (1 pane, 2 facade)", Float) = 0
        _RoomKind ("Room kind (0 shop, 1 home, 2 office, 3 lobby)", Float) = 0
        _RoomPad ("Pane: room beyond it at the sides, below, above; depth. Facade: x the sills' height in a floor", Vector) = (1,1,0.6,4)
        _RoomCell ("Facade: columns, floors per tile; column, floor in m", Vector) = (6,6,3.4,3.4)
        _RoomGrid ("Facade: first column u, first floor v, columns per room; the glass's own colour kept", Vector) = (0,0,1,0.2)
        _RoomLight ("Room brightness through the glass", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _Tint, _PhotoMean;
            half _Glossiness, _SmoothScale, _Metallic, _Photo, _NormalStrength, _AOStrength, _MacroStrength, _AntiTile, _Grime, _Facade;
            half _Room, _RoomKind, _RoomLight;
            float4 _RoomPad, _RoomCell, _RoomGrid;
            float _Scale;
            float4 _MainTex_ST, _NormTex_ST;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_NormTex); SAMPLER(sampler_NormTex);
        TEXTURE2D(_FlickMacro); SAMPLER(sampler_FlickMacro);
        half _FlickRooms;   // global: 1 draws the rooms behind windows (high graphics), 0 leaves plain glass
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
            #include "FlickInterior.hlsl"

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
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // One plane of the triplanar projection, with explicit gradients so it can sit inside a branch.
            void SamplePlane(float2 uv, float2 dx, float2 dy, out half4 c, out half4 n)
            {
                c = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, dx, dy);
                n = SAMPLE_TEXTURE2D_GRAD(_NormTex, sampler_NormTex, uv, dx, dy);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                half macro = SAMPLE_TEXTURE2D(_FlickMacro, sampler_FlickMacro, i.positionWS.xz * 0.037).r;
                // which copy of the ground texture shows where (sampled out here: it needs its own gradients)
                half tileMix = SAMPLE_TEXTURE2D(_FlickMacro, sampler_FlickMacro, i.positionWS.xz * 0.11).g;

                half3 albedo = _Color.rgb;
                half smooth = _Glossiness;
                half ao = 1;
                half photoA = 0;
                float3 nb = n;

                if (_Photo > 0.5)
                {
                    half4 c, t;
                    if (_Facade > 0.5)
                    {
                        // facades: mesh UVs in facade tiles, tangent frame from the mesh
                        c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                        t = SAMPLE_TEXTURE2D(_NormTex, sampler_NormTex, i.uv);
                        half2 s = (t.rg * 2 - 1) * _NormalStrength;
                        float3 tw = normalize(i.tangentWS.xyz);
                        float3 bw = cross(n, tw) * i.tangentWS.w;
                        nb = normalize(n + tw * s.x + bw * s.y);
                    }
                    else
                    {
                        float3 w = n * n;
                        w *= w;
                        w /= w.x + w.y + w.z;
                        float3 p = i.positionWS * _Scale;
                        float3 pdx = ddx(p), pdy = ddy(p);
                        c = 0; t = 0;
                        half4 pc, pt;
                        float3 acc = 0;
                        [branch] if (w.x > 0.02)
                        {
                            SamplePlane(p.zy, pdx.zy, pdy.zy, pc, pt);
                            c += pc * w.x; t += pt * w.x;
                            half2 s = (pt.rg * 2 - 1) * _NormalStrength;
                            acc += float3(n.x, n.y + s.y, n.z + s.x) * w.x;
                        }
                        [branch] if (w.y > 0.02)
                        {
                            SamplePlane(p.xz, pdx.xz, pdy.xz, pc, pt);
                            // the ground: a second, larger and turned copy blended in by the noise hides the repeats
                            [branch] if (_AntiTile > 0.01)
                            {
                                const float2x2 r = float2x2(0.8, -0.6, 0.6, 0.8);
                                float2 uv2 = mul(r, p.xz) * 0.61 + 0.37;
                                half4 qc, qt;
                                SamplePlane(uv2, mul(r, pdx.xz) * 0.61, mul(r, pdy.xz) * 0.61, qc, qt);
                                half k = saturate((tileMix - 0.35h) * 3.3h) * _AntiTile;
                                pc = lerp(pc, qc, k);
                                pt = lerp(pt, qt, k);
                            }
                            c += pc * w.y; t += pt * w.y;
                            half2 s = (pt.rg * 2 - 1) * _NormalStrength;
                            acc += float3(n.x + s.x, n.y, n.z + s.y) * w.y;
                        }
                        [branch] if (w.z > 0.02)
                        {
                            SamplePlane(p.xy, pdx.xy, pdy.xy, pc, pt);
                            c += pc * w.z; t += pt * w.z;
                            half2 s = (pt.rg * 2 - 1) * _NormalStrength;
                            acc += float3(n.x + s.x, n.y + s.y, n.z) * w.z;
                        }
                        float wsum = (w.x > 0.02 ? w.x : 0) + (w.y > 0.02 ? w.y : 0) + (w.z > 0.02 ? w.z : 0);
                        c /= wsum;
                        t /= wsum;
                        nb = normalize(acc);
                    }
                    // (a busy photo, its speckle or stains, toned down toward its mean)
                    photoA = c.a;
                    albedo = lerp(_PhotoMean.rgb, c.rgb, _PhotoMean.a) * _Tint.rgb;
                    smooth = c.a * _SmoothScale;
                    ao = lerp(1, t.b, _AOStrength);
                }

                // big blotches every ~25 m break up the tiling
                half tone = 1 + (macro - 0.5h) * 2 * _MacroStrength;
                // facades: dirt washed down the wall from each windowsill
                [branch] if (_Facade > 0.5 && _RoomPad.x > 0.01)
                {
                    float cu = (i.uv.x - _RoomGrid.x) * _RoomCell.x;
                    float cv = (i.uv.y - _RoomGrid.y) * _RoomCell.y;
                    float fu = frac(cu), fv = frac(cv);
                    float4 sh = FlickHash4(float3(floor(fu * 11), floor(cu), floor(cv)));
                    half run = (half)saturate(fv / _RoomPad.x) * (fv < _RoomPad.x ? 1.0h : 0.0h);
                    half lane = (fu > 0.2 && fu < 0.86 && sh.x > 0.45) ? (half)(sh.x - 0.45) * 1.8h : 0.0h;
                    tone *= 1 - run * run * lane * 0.4h * (1 - smoothstep(0.86h, 0.94h, photoA));
                }
                // walls get dirtier toward the street
                half wall = 1 - saturate(abs(n.y) * 1.5);
                half grime = _Grime * 0.35h * saturate(1 - (i.positionWS.y - 0.15) / 1.4) * wall;
                tone *= 1 - grime;

                // a room behind the glass, seen through it
                half3 emission = 0;
                [branch] if (_Room > 0.5 && _FlickRooms > 0.5)
                {
                    float3 eye = i.positionWS - _WorldSpaceCameraPos.xyz;
                    float dist = length(eye);
                    float3 V = eye / max(dist, 1e-3);
                    float3 o, lo, hi, X;
                    float4 glass, r;
                    half m = 1;
                    if (_Room > 1.5)
                    {
                        // a window cell of the facade photo: the photo's glossy parts are its glass
                        m = smoothstep(0.86h, 0.94h, photoA);
                        float cu = (i.uv.x - _RoomGrid.x) * _RoomCell.x;
                        float cv = (i.uv.y - _RoomGrid.y) * _RoomCell.y;
                        float rx = floor(cu / _RoomGrid.z), ry = floor(cv);
                        float w = _RoomGrid.z * _RoomCell.z;
                        o = float3((cu - rx * _RoomGrid.z) * _RoomCell.z, frac(cv) * _RoomCell.w, 0);
                        lo = 0;
                        hi = float3(w, _RoomCell.w, _RoomPad.w);
                        glass = float4(0.2 * w, 0.2 * _RoomCell.w, 0.86 * w, 0.85 * _RoomCell.w);
                        X = normalize(i.tangentWS.xyz);
                        r = FlickHash4(float3(rx, ry, floor(dot(i.positionWS, n) * 1.7317 + 0.3141) + dot(n, float3(1, 2, 3)) * 17));
                    }
                    else
                    {
                        // a pane (a box's face): its size and axes from how its UVs change across the screen
                        float3 dpx = ddx(i.positionWS), dpy = ddy(i.positionWS);
                        float2 dux = ddx(i.uv), duy = ddy(i.uv);
                        float det = dux.x * duy.y - dux.y * duy.x;
                        det = abs(det) < 1e-12 ? 1e-12 : det;
                        float3 pu = (duy.y * dpx - dux.y * dpy) / det;
                        float3 pv = (dux.x * dpy - duy.x * dpx) / det;
                        float2 uv = i.uv;
                        if (abs(pu.y) > abs(pv.y)) { float3 k = pu; pu = pv; pv = k; uv = uv.yx; }
                        if (pv.y < 0) { pv = -pv; uv.y = 1 - uv.y; }
                        float W = length(pu), H = length(pv);
                        X = pu / max(W, 1e-4);
                        o = float3(uv.x * W, uv.y * H, 0);
                        lo = float3(-_RoomPad.x, -_RoomPad.y, 0);
                        hi = float3(W + _RoomPad.x, H + _RoomPad.z, _RoomPad.w);
                        glass = float4(0, 0, W, H);
                        // which pane this is, from its middle: on an odd grid, as panes often sit on round numbers
                        // and a pixel's estimate of the middle is a hair off
                        r = FlickHash4(floor((i.positionWS + pu * (0.5 - uv.x) + pv * (0.5 - uv.y)) * 1.7317 + 0.3141));
                    }
                    float3 dr = float3(dot(V, X), V.y, -dot(V, n));
                    [branch] if (m > 0.01)
                    {
                        half3 room = FlickRoom(o, dr, lo, hi, glass, r, _RoomKind, dist);
                        half nv = saturate(-dot(V, n));
                        half f = 0.04h + 0.96h * pow(1 - nv, 5);
                        emission = room * (1 - f) * m * _RoomLight;
                    }
                    albedo = lerp(albedo, albedo * (half)_RoomGrid.w, m);
                    smooth = lerp(smooth, 0.95h, m);
                    ao = lerp(ao, 1, m);
                }

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo * tone;
                s.emission = emission;
                s.metallic = _Metallic;
                s.smoothness = min(saturate(smooth), 0.9h);
                s.occlusion = ao * (1 - grime * 0.6h);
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

                half4 col = UniversalFragmentPBR(input, s);
                col.rgb = FlickAtmosphere(col.rgb, i.positionWS);
                return half4(col.rgb, 1);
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
