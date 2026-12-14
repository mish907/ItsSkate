// Rooms behind the city's windows ("interior mapping"): the ray from the eye through a pane goes on into a box
// room behind the wall, and whatever it meets first (the far wall, a side wall, the floor, the ceiling, or the
// furniture standing in the room) is drawn there, so each window shows a room with depth that shifts as you pass.
// Nothing is modelled: the room is worked out per pixel. FlickWorld.shader uses it for window boxes (_Room = 1, the
// pane's size and axes from its UVs) and for the windows in the facade photos (_Room = 2, one room per window cell).
#ifndef FLICK_INTERIOR_INCLUDED
#define FLICK_INTERIOR_INCLUDED

// four random numbers from a point (Dave Hoskins' hash without sine)
float4 FlickHash4(float3 p)
{
    float4 q = frac(p.xyzx * float4(0.1031, 0.1030, 0.0973, 0.1099));
    q += dot(q, q.wzxy + 33.33);
    return frac((q.xxyz + q.yzzw) * q.zywx);
}

half3 FlickHue(half h)
{
    return saturate(abs(frac(h + half3(0, 0.6667h, 0.3333h)) * 6 - 3) - 1);
}

// How a room looks from inside, by kind: 0 a shop, 1 a home, 2 an office, 3 a lobby.
// o: where the ray meets the glass, d: its direction (room space: x along the wall, y up, z into the room, d.z > 0).
// lo, hi: the room's corners (lo.z = 0 is the glass, hi.z the far wall). glass: the pane (x0, y0, x1, y1).
// r: four random numbers for this room. dist: how far away it is (detail fades out with distance).
// Returns the light leaving the room through the glass (linear).
half3 FlickRoom(float3 o, float3 d, float3 lo, float3 hi, float4 glass, float4 r, half kind, float dist)
{
    d.x = abs(d.x) < 1e-4 ? 1e-4 : d.x;
    d.y = abs(d.y) < 1e-4 ? 1e-4 : d.y;
    d.z = max(d.z, 1e-3);
    float3 far = float3(d.x > 0 ? hi.x : lo.x, d.y > 0 ? hi.y : lo.y, hi.z);
    float3 tw = (far - o) / d;
    float t = min(min(tw.x, tw.y), tw.z);
    float3 h = o + d * t;
    float3 size = hi - lo;
    float fy = h.y - lo.y;

    bool shop = kind < 0.5h, home = kind > 0.5h && kind < 1.5h, office = kind > 1.5h && kind < 2.5h, lobby = kind > 2.5h;
    bool cafe = shop && r.w < 0.3;
    bool clothes = shop && r.w >= 0.3 && r.w < 0.55;

    // the room's colours and how bright it's lit
    half3 wall, floorC, furn;
    half3 ceilC = half3(0.8h, 0.79h, 0.76h);
    half3 lamp = half3(1.0h, 0.9h, 0.75h);
    half light;
    if (shop)
    {
        // mostly white, now and then mint, cream, pale blue or peach
        half3 tint = r.z < 0.25 ? half3(0.74h, 0.84h, 0.77h) : r.z < 0.5 ? half3(0.9h, 0.85h, 0.68h) : r.z < 0.75 ? half3(0.74h, 0.8h, 0.88h) : half3(0.92h, 0.78h, 0.68h);
        wall = r.x < 0.75 ? half3(0.86h, 0.85h, 0.82h) - (half)r.z * 0.12h : tint;
        floorC = cafe ? half3(0.36h, 0.24h, 0.15h) : half3(0.55h, 0.54h, 0.52h);
        furn = r.y < 0.5 ? half3(0.85h, 0.84h, 0.8h) : half3(0.22h, 0.2h, 0.2h);
        light = 0.8h;
        lamp = half3(1.0h, 0.96h, 0.9h);
    }
    else if (home)
    {
        wall = half3(0.6h, 0.55h, 0.47h) + half3(r.x, r.y, r.z) * 0.22h;
        floorC = half3(0.34h, 0.21h, 0.12h) * (0.7h + 0.6h * (half)r.w);
        furn = lerp(FlickHue((half)frac(r.z * 7.3)), 0.35h, 0.6h);
        light = r.y < 0.3 ? 0.28h : 0.6h;
    }
    else if (office)
    {
        wall = half3(0.74h, 0.74h, 0.72h);
        floorC = half3(0.2h, 0.22h, 0.25h);
        furn = half3(0.34h, 0.37h, 0.42h);
        light = r.y < 0.35 ? 0.25h : 0.65h;
        lamp = half3(0.95h, 0.98h, 1.0h);
    }
    else
    {
        wall = half3(0.62h, 0.58h, 0.52h);
        floorC = half3(0.58h, 0.56h, 0.53h);
        furn = half3(0.42h, 0.3h, 0.2h);
        light = 0.8h;
    }

    half3 col;
    half shade, edge;
    half3 glow = 0;
    if (t == tw.z)
    {
        // the far wall: shelves in a shop, a doorway and a picture at home, lifts in a lobby
        col = wall;
        shade = lerp(0.72h, 1.0h, (half)saturate(fy / size.y));
        edge = (half)min(min(h.x - lo.x, hi.x - h.x), min(fy, hi.y - h.y));
        float door = lo.x + 0.4 + (size.x - 1.7) * r.z;
        if ((home || office) && h.x > door && h.x < door + 0.9 && fy < 2.05) col = wall * 0.3h;
        if (home && r.x > 0.4 && fy > 1.2 && fy < 1.75 && abs(h.x - (door > lo.x + size.x * 0.5 ? lo.x + size.x * 0.3 : hi.x - size.x * 0.3)) < 0.35)
            col = lerp(FlickHue((half)r.w), 0.4h, 0.5h);
        if (lobby && fy < 2.3 && frac((h.x - lo.x) / 2.4) > 0.3 && frac((h.x - lo.x) / 2.4) < 0.75) col = half3(0.55h, 0.56h, 0.58h);
    }
    else if (t == tw.x)
    {
        col = wall * 0.86h;
        shade = lerp(0.62h, 0.95h, (half)saturate(fy / size.y)) * lerp(1.0h, 0.8h, (half)saturate(h.z / size.z));
        edge = (half)min(min(fy, hi.y - h.y), hi.z - h.z);
    }
    else if (d.y < 0)
    {
        // the floor: tiles, boards or carpet
        col = floorC;
        shade = lerp(0.85h, 0.62h, (half)saturate(h.z / size.z));
        edge = (half)min(min(h.x - lo.x, hi.x - h.x), hi.z - h.z);
        if (home || cafe)
        {
            float plank = floor(h.x / 0.14);
            col *= 0.82h + 0.36h * (half)FlickHash4(float3(plank, floor(h.z / 1.3 + plank * 0.37), 5)).x;
        }
        else if (!office)
        {
            float2 g = frac(h.xz / (lobby ? 1.0 : 0.6));
            col *= (g.x < 0.03 || g.y < 0.03) ? 0.8h : 1.0h;
        }
    }
    else
    {
        // the ceiling and its lights
        col = ceilC;
        shade = 0.78h;
        edge = (half)min(min(h.x - lo.x, hi.x - h.x), hi.z - h.z);
        if (home)
        {
            float2 c = float2(lo.x + size.x * 0.5, size.z * 0.5);
            float l = length(h.xz - c);
            glow = lamp * (l < 0.16 ? 2.5h : 0.0h);
            shade += (half)(0.5 * saturate(1 - l / 1.6));
        }
        else
        {
            float pitch = office ? 1.8 : 1.2;
            float2 g = abs(frac((h.xz - lo.xz) / pitch) - 0.5);
            glow = lamp * ((g.x < 0.24 && g.y < (office ? 0.1 : 0.14)) ? (office ? 1.0h : 1.5h) : 0.0h);
        }
    }

    // shelves of goods along a shop's walls, or clothes on rails
    float along = t == tw.z ? h.x : h.z;
    if (shop && !cafe && !clothes && t != tw.y && fy > 0.15 && fy < 2.1)
    {
        float row = floor((fy - 0.15) / 0.48);
        float ry = frac((fy - 0.15) / 0.48);
        float4 ir = FlickHash4(float3(floor(along / 0.22 + row * 0.37), row, r.x * 97));
        half3 goods = lerp(FlickHue((half)ir.x), half3(0.7h, 0.68h, 0.64h), 0.65h) * (0.45h + 0.45h * (half)ir.y);
        col = ry < 0.08 ? half3(0.3h, 0.3h, 0.31h) : (ry < 0.08 + 0.8 * (0.5 + 0.5 * ir.z) ? goods : col * 0.4h);
    }
    if (clothes && t != tw.y && fy > 0.75 && fy < 1.75)
    {
        float4 ir = FlickHash4(float3(floor(along / 0.11), 1, r.x * 53));
        half3 cloth = lerp(FlickHue((half)frac(r.z + ir.x * 0.3)), half3(0.45h, 0.45h, 0.45h), 0.65h) * (0.3h + 0.45h * (half)ir.y);
        col = fy > 1.7 ? half3(0.6h, 0.6h, 0.62h) : (fy > 1.7 - 0.75 * (0.85 + 0.15 * ir.z) ? cloth : col);
    }

    // something standing in the room, seen against what's behind: a counter, tables, a sofa, desk partitions
    float zc = hi.z * (home ? 0.62 : office ? 0.42 : 0.55);
    float tc = (zc - o.z) / d.z;
    if (tc < t)
    {
        float3 p = o + d * tc;
        float fh = p.y - lo.y;
        float u = (p.x - lo.x) / size.x;
        bool hit;
        if (cafe)
        {
            float k = frac((p.x - lo.x) / 1.6);
            hit = fh < 0.76 && ((k > 0.18 && k < 0.82 && fh > 0.7) || abs(k - 0.5) < 0.04 || ((k < 0.12 || k > 0.88) && fh < 0.9 && fh > 0.45));
        }
        else if (shop) hit = fh < 1.0 && u > 0.55 + 0.1 * r.z && u < 0.92;
        else if (home) hit = fh < 0.82 && u > 0.12 + 0.3 * r.x && u < 0.5 + 0.3 * r.x && r.w > 0.25;
        else if (office) hit = fh < 1.2 && frac((p.x - lo.x) / 3.2) < 0.82;
        else hit = fh < 1.1 && u > 0.32 && u < 0.68;
        if (hit)
        {
            col = cafe ? floorC * 0.8h : furn;
            shade = lerp(0.55h, 0.95h, (half)saturate(fh / 1.2));
            edge = 1;
            glow = 0;
            t = tc;
        }
    }

    // dark into the corners, and the light falling off away from the window
    shade *= lerp(0.55h, 1.0h, smoothstep(0.0h, 0.55h, edge));
    half3 lit = col * shade * light + glow * light;

    // what hangs in the window: curtains or nets at home, blinds in an office
    float gx = (o.x - glass.x) / max(glass.z - glass.x, 1e-3);
    float gy = (o.y - glass.y) / max(glass.w - glass.y, 1e-3);
    if (home && r.w < 0.6 && (gx < 0.2 || gx > 0.8))
    {
        half3 cloth = lerp(FlickHue((half)frac(r.x * 3.1)), 0.75h, 0.6h);
        lit = cloth * (0.3h + 0.1h * (half)sin(o.x * 45)) * (light + 0.25h);
    }
    else if (home && r.z < 0.25)
        lit = lerp(lit, half3(0.42h, 0.42h, 0.4h), 0.65h);
    if (office && r.x < 0.45 && gy > 1 - (0.2 + 0.6 * r.z))
        lit = half3(0.5h, 0.5h, 0.47h) * (frac(o.y * 24) < 0.2 ? 0.7h : 1.0h);

    // far away the detail flickers: settle toward the room's average
    half fade = (half)saturate((dist - 45) / 90);
    return lerp(lit, wall * light * 0.62h, fade);
}

#endif
