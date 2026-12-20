// The light on a figure and on the floor it stands on.
#ifndef CHICAGO_CHARACTER_LIGHT
#define CHICAGO_CHARACTER_LIGHT

// set for the whole scene; colours are linear
float4 _CharKeyDir, _CharKey, _CharFillDir, _CharFill, _CharAmbient, _CharLampAt, _CharLamp;

float3 Lit(float3 n, float3 v, float3 l, float3 light, float3 albedo, float r, float m)
{
    float nl = dot(n, l), k = (1 + r) * (1 + r);
    float3 diffuse = albedo * (1 - m) * max(0, (nl + r) / k);
    float3 h = normalize(l + v);
    float a = r * r, nh = saturate(dot(n, h)), nv = abs(dot(n, v)) + 1e-4, cl = saturate(nl), d = nh * nh * (a * a - 1) + 1;
    float ggx = a * a / max(1e-4, d * d), vis = 0.5 / max(1e-4, lerp(2 * cl * nv, cl + nv, a));
    float3 f0 = lerp(0.04, albedo, m), f = f0 + (1 - f0) * pow(1 - saturate(dot(l, h)), 5);
    return (diffuse + min(4, ggx * vis) * f * cl) * light;
}

/// A colour (sRGB) in all the lights at a point (w), seen from v: sRGB again.
float3 Painted(float3 colour, float3 n, float3 v, float3 w, float r, float m)
{
    float3 albedo = pow(saturate(colour), 2.2);
    float3 o = Lit(n, v, normalize(_CharKeyDir.xyz + 1e-5), _CharKey.rgb, albedo, r, m)
             + Lit(n, v, normalize(_CharFillDir.xyz + 1e-5), _CharFill.rgb, albedo, r, m)
             + _CharAmbient.rgb * lerp(0.75, 1, n.y * 0.5 + 0.5) * lerp(albedo, albedo * 0.6, m);
    float3 to = _CharLampAt.xyz - w;
    float far = length(to);
    o += Lit(n, v, to / max(far, 0.01), _CharLamp.rgb / (1 + far * far * _CharLampAt.w), albedo, r, m);
    return pow(saturate(o), 1.0 / 2.2);
}

#endif
