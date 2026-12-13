Shader "Hidden/Chicago/Light"
{
    // Adds one soft light (or a car's twin beams) to the light field or to the noir mask.
    // Positions are 0..1 across the view. uv.xy: -1..1 across the light; uv.z: 0 round, 1 beams.
    Properties { _Beam ("Beams", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Beam); SAMPLER(sampler_Beam);
            struct A { float3 p : POSITION; float4 c : COLOR; float3 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float3 uv : TEXCOORD0; };
            V vert(A i)
            {
                V o;
                o.p = float4(i.p.xy * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.p.y = -o.p.y;
                #endif
                o.c = i.c;
                o.uv = i.uv;
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float a;
                if (i.uv.z > 0.5) a = SAMPLE_TEXTURE2D(_Beam, sampler_Beam, i.uv.xy * 0.5 + 0.5).a;
                else
                {
                    float d = length(i.uv.xy);
                    a = d < 0.25 ? lerp(1.0, 0.62, d * 4.0)
                      : d < 0.6 ? lerp(0.62, 0.16, (d - 0.25) / 0.35) : 0.16 * saturate((1.0 - d) / 0.4);
                }
                return float4(i.c.rgb * a, a);
            }
            ENDHLSL
        }
    }
}
