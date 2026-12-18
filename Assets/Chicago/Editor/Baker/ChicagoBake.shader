Shader "Hidden/ChicagoBake"
{
    // Editor only (copied from the visual lab's LabBake): draws the figure rig for the people's sheets (PixelBaker). Pass 0 is
    // the painted look (the Godot baker's light: wrapped Lambert key, fill and ambient, worked out in linear and written as
    // sRGB). Pass 1 writes what the pixel-art step needs: material number, light (key only) and height above the ground.
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _C;        // colour, sRGB
        float4 _M;        // roughness, metal, pattern scale (0: none), material number / 255
        float4 _ToEye;    // towards the camera
        sampler2D _Weave;
        struct A { float4 p : POSITION; float3 n : NORMAL; };
        struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 o : TEXCOORD1; float3 on : TEXCOORD2; float h : TEXCOORD3; };
        V vert(A i)
        {
            V o;
            float4 w = mul(unity_ObjectToWorld, float4(i.p.xyz, 1));
            o.p = mul(UNITY_MATRIX_VP, w);
            o.n = mul(i.n, (float3x3)unity_WorldToObject);
            o.o = i.p.xyz; o.on = i.n; o.h = w.y;
            return o;
        }
        #define KEY normalize(float3(-0.55, 1.35, -0.835))
        #define FILL normalize(float3(0.8, 0.6, 0.9))
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float3 ToLinear(float3 c) { return pow(saturate(c), 2.2); }
            float3 ToSrgb(float3 c) { return pow(saturate(c), 1.0 / 2.2); }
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
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = _ToEye.xyz, c = _C.rgb;
                if (_M.z > 0)
                {
                    float3 w = abs(normalize(i.on)); w /= w.x + w.y + w.z;
                    float3 p = i.o * _M.z;
                    float k = tex2D(_Weave, p.zy).r * w.x + tex2D(_Weave, p.xz).r * w.y + tex2D(_Weave, p.xy).r * w.z;
                    c = saturate(c * k * 2);
                }
                float3 albedo = ToLinear(c);
                float r = _M.x, m = _M.y;
                float3 o = Lit(n, v, KEY, ToLinear(float3(1, 0.95, 0.86)) * 1.4, albedo, r, m)
                         + Lit(n, v, FILL, ToLinear(float3(0.7, 0.78, 1)) * 0.3, albedo, r, m)
                         + ToLinear(float3(0.62, 0.64, 0.72)) * 0.6 * lerp(albedo, albedo * 0.6, m);
                return float4(ToSrgb(o), 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                return float4(_M.w, dot(n, KEY) * 0.5 + 0.5, saturate(i.h / 2.0), 1);
            }
            ENDCG
        }
    }
}
