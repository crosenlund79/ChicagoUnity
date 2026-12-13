Shader "Chicago/Fog"
{
    // Street fog: drifting banks over the open ground, under the walls and roofs, lit by the lamps.
    // _Feet 1: the thicker band at the buildings' feet, its strength in the vertex alpha.
    Properties { _MainTex ("Banks", 2D) = "gray" {} _Feet ("Feet", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Chicago.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _ChFog; // colour, density
            float _ChFogTime;
            CBUFFER_START(UnityPerMaterial)
                float _Feet;
            CBUFFER_END
            struct A { float3 p : POSITION; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float a : COLOR; float2 w : TEXCOORD0; };
            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p).xy;
                o.p = TransformWorldToHClip(float3(o.w, 0));
                o.a = i.c.a;
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                if (ChInHole(i.w)) discard;
                float a = i.a * _ChFog.a * 0.9;
                if (_Feet < 0.5)
                {
                    float2 m = float2(i.w.x, -i.w.y) * 32.0 / 900.0, t = _ChFogTime.xx;
                    float banks = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, m + t * float2(0.007, 0.0025)).r;
                    float wisps = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, m * 2.7 - t * float2(0.013, -0.005)).r;
                    a = _ChFog.a * (0.08 + 0.55 * smoothstep(0.32, 0.74, banks * 0.8 + wisps * 0.35));
                }
                return float4(_ChFog.rgb * ChStreetLight(i.w), a);
            }
            ENDHLSL
        }
    }
}
