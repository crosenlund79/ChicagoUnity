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
#endif
