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

/// What a cloth's sheen adds in one light. f: how much; along the threads (silk), at grazing angles (velvet), as a reflection (satin).
float3 Sheen(float3 n, float3 v, float3 l, float3 light, float3 albedo, float4 f)
{
    float3 h = normalize(l + v), up = abs(n.y) < 0.96 ? float3(0, 1, 0) : float3(0, 0, 1);
    float3 thread = normalize(up - n * dot(up, n));   // cloth hangs: its threads run down it
    float nh = saturate(dot(n, h)), nl = dot(n, l), across = dot(thread, h), band = sqrt(saturate(1 - across * across));
    float3 tint = lerp(albedo, 1, 0.45);
    float silk = pow(band, 22) * pow(nh, 5), satin = pow(band, 70) * pow(nh, 26) * 1.7 + pow(nh, 9) * 0.3, pile = pow(1 - saturate(abs(dot(n, v))), 2.4);
    return light * f.x * (tint * (f.y * silk * 0.5 + f.w * satin * 0.7) * smoothstep(0, 0.3, nl) + lerp(albedo, 1, 0.12) * f.z * pile * saturate((nl + 0.4) / 1.4));
}

float3 PaintedCloth(float3 colour, float3 n, float3 v, float3 w, float r, float m, float4 f)
{
    float3 albedo = pow(saturate(colour), 2.2);
    float nv = saturate(abs(dot(n, v)));
    // standing pile swallows the light that looks straight into it
    float3 o = pow(Painted(colour * (1 - 0.2 * saturate(f.x * f.z) * nv), n, v, w, r, m), 2.2);
    o += Sheen(n, v, normalize(_CharKeyDir.xyz + 1e-5), _CharKey.rgb, albedo, f) + Sheen(n, v, normalize(_CharFillDir.xyz + 1e-5), _CharFill.rgb, albedo, f);
    float3 to = _CharLampAt.xyz - w;
    float far = length(to);
    o += Sheen(n, v, to / max(far, 0.01), _CharLamp.rgb / (1 + far * far * _CharLampAt.w), albedo, f);
    o += _CharAmbient.rgb * f.x * f.z * pow(1 - nv, 2.4) * lerp(albedo, 1, 0.12);
    return pow(saturate(o), 1.0 / 2.2);
}

#endif
