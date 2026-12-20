Shader "Chicago/Character"
{
    // A modular figure in the round: the Editor baker's painted light (ChicagoBake, pass 0: a wrapped key, a fill and an
    // ambient, worked out in linear and written as sRGB), from lights the scene sets (InspectionLight), and a street lamp.
    Properties
    {
        _BaseColor ("Colour", Color) = (.5, .5, .5, 1)
        _Surface ("Roughness, metal, weave's scale", Vector) = (.85, 0, 0, 0)
        _Weave ("Weave", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            // no LightMode: URP's 2D and its universal renderer both draw it
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Surface, _Weave_ST;
            CBUFFER_END
            TEXTURE2D(_Weave); SAMPLER(sampler_Weave);
            #include "ChicagoCharacterLight.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 o : TEXCOORD1; float3 on : TEXCOORD2; float3 w : TEXCOORD3; };

            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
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
                if (_Surface.z > 0)
                {
                    float3 w = abs(normalize(i.on)); w /= w.x + w.y + w.z;
                    float3 p = i.o * _Surface.z;
                    float k = SAMPLE_TEXTURE2D(_Weave, sampler_Weave, p.zy).r * w.x + SAMPLE_TEXTURE2D(_Weave, sampler_Weave, p.xz).r * w.y
                        + SAMPLE_TEXTURE2D(_Weave, sampler_Weave, p.xy).r * w.z;
                    c = saturate(c * k * 2);
                }
                return float4(Painted(c, n, v, i.w, max(_Surface.x, 0.05), _Surface.y), 1);
            }
            ENDHLSL
        }
    }
}
