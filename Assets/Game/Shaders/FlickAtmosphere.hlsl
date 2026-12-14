// The air between the camera and what it sees (aerial perspective), shared by the city's shaders and the sky so
// that far buildings melt into the horizon behind them. The haze is thicker low down and thins with height, so
// rooftops stand out from it a little; it takes the sky's horizon colour, brighter and warmer looking toward the
// sun (light scattered forward by the haze) and bluer looking away. Sky.cs sets the globals from the scene's sun.
// Only drawn while Unity's fog is on (its keywords): the mini map's top-down picture turns fog off for its render.
#ifndef FLICK_ATMOSPHERE_INCLUDED
#define FLICK_ATMOSPHERE_INCLUDED

float4 _FlickAtmoSun;    // xyz: toward the sun
float4 _FlickAtmoHaze;   // rgb: the haze looking across the sun (linear); the sky's horizon there
float4 _FlickAtmoGlow;   // rgb: added looking straight toward the sun, falling off round it (linear)
float4 _FlickAtmoFog;    // x: density at ground level (per m), y: thinning with height (per m), z: clear distance (m), w: all haze by here (m)

// The horizon haze seen looking along dir.
half3 FlickHazeColor(float3 dir)
{
    half s = saturate(dot(dir, _FlickAtmoSun.xyz));
    half s2 = s * s;
    return _FlickAtmoHaze.rgb + _FlickAtmoGlow.rgb * (s2 * s2 * 0.7h + s2 * s2 * s2 * s2 * 0.3h);
}

half3 FlickAtmosphere(half3 color, float3 positionWS)
{
#if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    float3 ray = positionWS - _WorldSpaceCameraPos.xyz;
    float dist = length(ray);
    float3 dir = ray / max(dist, 1e-3);
    // optical depth through air whose density falls off exponentially with height, from the camera to the point
    float k = _FlickAtmoFog.y;
    float kdy = k * ray.y;
    float along = abs(kdy) > 0.01 ? (1.0 - exp(-kdy)) / kdy : 1.0 - 0.5 * kdy;
    float depth = _FlickAtmoFog.x * exp(-k * max(_WorldSpaceCameraPos.y, 0.0)) * max(dist - _FlickAtmoFog.z, 0.0) * along;
    float haze = 1.0 - exp(-depth);
    // and whatever the air, everything has faded into the sky before the far clip
    haze = max(haze, smoothstep(_FlickAtmoFog.w * 0.72, _FlickAtmoFog.w, dist));
    return lerp(color, FlickHazeColor(dir), (half)haze);
#else
    return color;
#endif
}

#endif
