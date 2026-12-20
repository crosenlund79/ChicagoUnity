Shader "Chicago/Character"
{
    // A modular figure in the round: the Editor baker's painted light (ChicagoBake, pass 0: a wrapped key, a fill and an
    // ambient, worked out in linear and written as sRGB), from lights the scene sets (InspectionLight), and a street lamp.
    Properties
    {
        _BaseColor ("Colour", Color) = (.5, .5, .5, 1)
        _Surface ("Roughness, metal, weave's scale", Vector) = (.85, 0, 0, 0)
        _Weave ("Weave", 2D) = "grey" {}
        _Finish ("Sheen: how much; along the threads, at grazing angles, as a reflection", Vector) = (0, 0, 0, 0)
        _Grain ("Surface: height, and thread in alpha", 2D) = "grey" {}
        _GrainAt ("Surface: repeats in a metre, light and dark, height in metres, holes", Vector) = (0, 0, 0, 0)
        _Lift ("Nearer in depth only, in metres", Float) = 0
        _Src ("Blend from", Float) = 1
        _Dst ("Blend to", Float) = 0
        _ZWrite ("Writes depth", Float) = 1
        _Mask ("Colours written", Float) = 15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            // no LightMode: URP's 2D and its universal renderer both draw it
            Cull Off ZWrite [_ZWrite] ZTest LEqual Blend [_Src] [_Dst] ColorMask [_Mask]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Surface, _Weave_ST, _Finish, _Grain_ST, _GrainAt;
            float _Lift, _Src, _Dst, _ZWrite, _Mask;
            CBUFFER_END
            TEXTURE2D(_Weave); SAMPLER(sampler_Weave);
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            #include "ChicagoCharacterLight.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 o : TEXCOORD1; float3 on : TEXCOORD2; float3 w : TEXCOORD3; };

            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                if (_Lift > 0)
                {
                    float4 q = TransformWorldToHClip(o.w + normalize(_WorldSpaceCameraPos - o.w) * _Lift);
                    o.p.z = q.z / q.w * o.p.w;
                }
                o.n = TransformObjectToWorldNormal(i.n);
                o.o = i.p.xyz;
                o.on = i.n;
                return o;
            }

            float4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n);
                if (dot(n, v) < -0.2) n = -n;   // the inside of a skirt or a brim
                float3 c = _BaseColor.rgb;
                float alpha = _BaseColor.a;
                float3 w = abs(normalize(i.on)); w /= w.x + w.y + w.z;
                if (_Surface.z > 0)
                {
                    float3 p = i.o * _Surface.z;
                    float k = SAMPLE_TEXTURE2D(_Weave, sampler_Weave, p.zy).r * w.x + SAMPLE_TEXTURE2D(_Weave, sampler_Weave, p.xz).r * w.y
                        + SAMPLE_TEXTURE2D(_Weave, sampler_Weave, p.xy).r * w.z;
                    c = saturate(c * k * 2);
                }
                if (_GrainAt.x > 0)
                {
                    float3 p = i.o * _GrainAt.x;
                    float2 g = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p.zy).ra * w.x + SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p.xz).ra * w.y
                        + SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p.xy).ra * w.z;
                    c = saturate(c * (1 + (g.x - 0.5) * 2 * _GrainAt.y));
                    if (_GrainAt.w > 0) alpha *= g.y;
                    // the same surface as relief
                    float3 px = ddx(i.w), py = ddy(i.w), r1 = cross(py, n), r2 = cross(n, px);
                    float det = dot(px, r1), h = g.x * _GrainAt.z;
                    float3 bent = abs(det) * n - sign(det) * (ddx(h) * r1 + ddy(h) * r2);
                    if (dot(bent, bent) > 1e-20) n = normalize(bent);
                }
                // seen at a slant there is more cloth to look through
                alpha = 1 - pow(saturate(1 - alpha), 1 / max(abs(dot(n, v)), 0.3));
                float rough = max(_Surface.x, 0.05);
                if (_Finish.x <= 0) return float4(Painted(c, n, v, i.w, rough, _Surface.y), alpha);
                return float4(PaintedCloth(c, n, v, i.w, rough, _Surface.y, _Finish), alpha);
            }
            ENDHLSL
        }
    }
}
