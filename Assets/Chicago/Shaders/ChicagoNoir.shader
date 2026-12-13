Shader "Hidden/Chicago/Noir"
{
    // The finished picture: selective-colour noir, then the rain, the vignette and lightning.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Chicago.hlsl"
            TEXTURE2D(_ChMask); SAMPLER(sampler_ChMask);
            float4 _ChNoir;   // saturation left in the dark, strength, how much bright things keep, brightness
            float4 _ChRain;   // strength, downpour, slant, flash
            float4 _ChScreen; // logical size, splash cell, splash time
            float4 _ChNear, _ChFar; // anchors: near xy, middle zw; far xy, splash zw
            float _ChVignette;

            float3 Noir(float3 c, float2 uv)
            {
                float3 m = SAMPLE_TEXTURE2D_LOD(_ChMask, sampler_ChMask, uv, 0).rgb;
                float lum = dot(c, float3(0.299, 0.587, 0.114));
                float lit = saturate(m.r * 1.6);
                float sat = lerp(_ChNoir.x, 1.0, lit * lit * (3.0 - 2.0 * lit));
                sat = max(sat, saturate(m.b));
                sat = max(sat, smoothstep(0.42, 0.78, max(c.r, max(c.g, c.b))) * _ChNoir.z);
                float blood = saturate(m.g);
                sat = max(sat, blood);
                float3 grey = lum * lerp(float3(0.93, 0.98, 1.08), 1.0, sat);
                float3 graded = lerp(grey, c, sat);
                graded = lerp(graded, graded * float3(1.45, 0.88, 0.88), blood * (1.0 - _ChNoir.x) * 0.8);
                return lerp(c, graded, _ChNoir.y);
            }

            float Hash(float2 k, uint salt)
            {
                uint2 q = uint2(k - 1024.0 * floor(k / 1024.0)) + uint2(salt * 7919u, salt * 104729u);
                uint h = (q.x * 1597334677u) ^ (q.y * 3812015801u);
                h ^= h >> 16; h *= 2146121005u; h ^= h >> 15; h *= 2221713035u; h ^= h >> 16;
                return float(h) * (1.0 / 4294967296.0);
            }

            // one depth of falling drops, its pattern carried along by the anchor
            float Drops(float2 p, float2 anchor, float depth, uint layer, float density)
            {
                const float2 cell = float2(12, 110);
                float2 q = p / depth + anchor;
                float col = floor(q.x / cell.x);
                q.y += Hash(float2(col, 3), layer + 1) * cell.y;
                float2 id = float2(col, floor(q.y / cell.y));
                float2 f = q / cell - id;
                if (Hash(id, layer + 11) > density) return 0;
                float x0 = 0.2 + 0.6 * Hash(id, layer + 21);
                float len = (0.46 + 0.24 * _ChRain.y) * (0.75 + 0.5 * Hash(id, layer + 31));
                float t = (f.y - (1.0 - len) * Hash(id, layer + 41)) / len;
                if (t < 0 || t > 1) return 0;
                float w = 0.55 + 0.6 * depth;
                float streak = 1.0 - smoothstep(w, w + 0.9, abs(f.x - x0) * cell.x * depth);
                return streak * (0.3 + 0.7 * t) * smoothstep(0.0, 0.12, t) * smoothstep(1.0, 0.93, t) * (0.55 + 0.45 * Hash(id, layer + 51));
            }

            float3 Rain(float3 under, float2 uv)
            {
                float r = _ChRain.x, heavy = _ChRain.y;
                float2 world = _ChView.xy + uv / _ChView.zw;
                if (ChInHole(world)) return under;
                float2 px = float2(uv.x, 1.0 - uv.y) * _ChScreen.xy;
                float a = 0;
                if (r > 0.001)
                {
                    float2 p = float2(px.x - (px.y - 0.5 * _ChScreen.y) * _ChRain.z, px.y);
                    float d = r * (0.5 + 0.22 * heavy);
                    a = Drops(p, _ChNear.xy, 1.0, 0, d * 0.8) * 0.9 + Drops(p, _ChNear.zw, 0.72, 1, d) * 0.66
                      + Drops(p, _ChFar.xy, 0.5, 2, min(d * 1.1, 0.95)) * 0.45;
                    float2 s = (px - 0.5 * _ChScreen.xy) / _ChScreen.z + _ChFar.zw;
                    float2 sid = floor(s);
                    if (Hash(sid, 61) < r * (0.5 + 0.3 * heavy))
                    {
                        float ph = frac(_ChScreen.w + Hash(sid, 71));
                        float2 sc = frac(s) - (0.25 + float2(Hash(sid, 81), Hash(sid, 91)) * 0.5);
                        a += smoothstep(0.035, 0.0, abs(length(sc) - ph * 0.22)) * (1.0 - ph) * 0.3;
                    }
                }
                float lum = dot(under, float3(0.3, 0.59, 0.11));
                float3 col = lerp(float3(0.62, 0.68, 0.8), min(under * 1.6 + 0.3, 1.0), 0.55);
                float alpha = clamp(a * r * (0.62 - 0.12 * heavy + 1.3 * lum), 0.0, 0.58) + (0.04 + 0.025 * heavy) * r;
                float4 o = lerp(float4(col, alpha), float4(0.82, 0.86, 1.0, 0.5), _ChRain.w * 0.55);
                return lerp(under, o.rgb, o.a);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float3 c = saturate(SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb);
                c = Noir(c, uv);
                if (_ChRain.x + _ChRain.w > 0.001) c = Rain(c, uv);
                float v = saturate((length(uv - 0.5) / 0.55 - 0.55) / 0.45) * 0.62 * _ChVignette;
                c = lerp(c, float3(0.02, 0.02, 0.06), v);
                return float4(c * _ChNoir.w, 1);
            }
            ENDHLSL
        }
    }
}
