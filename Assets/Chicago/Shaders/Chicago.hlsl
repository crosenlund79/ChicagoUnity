#ifndef CHICAGO_INCLUDED
#define CHICAGO_INCLUDED
// Shared by every world shader. Godot's 2D lighting: colour * (night tint + sum of lights), done in gamma space.
// The light field and the view's rectangle are set each frame by Chicago.LightField.

TEXTURE2D(_ChLight); SAMPLER(sampler_ChLight);
float4 _ChView;    // world rect on screen: x, y (bottom left), 1/width, 1/height
float4 _ChEye;     // camera centre (world), eye height, lamp factor (1 at night, 0 by day)
float4 _ChRoof;    // light on the roofs (tint + moon); a: daylight
float4 _ChHole;    // building whose room is open (world rect xMin, yMin, xMax, yMax): no fog or rain inside

float4 _ChUnder;   // Danny under something overhead: world x, y, radius, how much of it goes (0 when he is in the open)

float4 _ChOpen[4]; // buildings with their roof off: x: which one (from 1), y: how far off

// What is left of a building's roof and walls while somebody is inside it.
float ChRoofOn(float building)
{
    float on = 1.0;
    for (int k = 0; k < 4; k++) if (abs(_ChOpen[k].x - building) < 0.5) on -= _ChOpen[k].y;
    return saturate(on);
}

// A point raised h above the street as the straight-down camera sees it.
float2 ChProject(float2 p, float h)
{
    float H = _ChEye.z;
    return _ChEye.xy + (p - _ChEye.xy) * (H / (H - min(h, H * 0.8)));
}

float3 ChStreetLight(float2 world)
{
    return SAMPLE_TEXTURE2D_LOD(_ChLight, sampler_ChLight, (world - _ChView.xy) * _ChView.zw, 0).rgb;
}

// A building's windows light at their own moment of dusk.
float ChWindows(float moment)
{
    float at = lerp(0.2, 0.85, moment);
    return 1.0 - smoothstep(at - 0.12, at + 0.12, _ChRoof.a);
}

bool ChInHole(float2 w)
{
    return w.x > _ChHole.x && w.x < _ChHole.z && w.y > _ChHole.y && w.y < _ChHole.w;
}

// U008.5, the visual lab's pixel art: square, even pixels at any zoom and turn. Each texel is flat; only the one screen
// pixel across a seam between two texels blends (the texture is filtered bilinear for that).
float2 ChPixelUv(float2 t, float4 texel)
{
    float2 seam = floor(t + 0.5), wide = max(fwidth(t), 1e-4);
    return (seam + clamp((t - seam) / wide, -0.5, 0.5)) * texel.xy;
}

// The middle of the art pixel this screen pixel is in, in the world: turned and scaled as the picture is.
float2 ChPixelCentre(float2 w, float2 t)
{
    float2 tx = ddx(t), ty = ddy(t), wx = ddx(w), wy = ddy(w);
    float det = tx.x * ty.y - ty.x * tx.y;
    if (abs(det) < 1e-8) return w;
    float2 d = floor(t) + 0.5 - t;
    float2 s = float2(ty.y * d.x - ty.x * d.y, tx.x * d.y - tx.y * d.x) / det;
    return w + wx * s.x + wy * s.y;
}

// Pixel art takes the light a whole art pixel at a time, in a few steps.
float3 ChPixelLight(float3 light)
{
    float lum = max(1e-3, dot(light, float3(0.3, 0.59, 0.11)));
    return light * ((floor(lum * 9.0 + 0.5) / 9.0) / lum);
}
#endif
