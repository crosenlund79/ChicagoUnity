Shader "Chicago/World"
{
    // Static and dynamic meshes: ground, walls, roofs, props, glows. Height above the street is in uv1.x,
    // a building's window moment in uv1.y, and which building it is in uv1.z (0: none).
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Street,0,Roof,1,Unlit,2)] _Lit ("Lit by", Float) = 0
        [Enum(Always,0,Lamps,1,Windows,2)] _Glow ("Shines", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        _Pixel ("Pixel art (U008.5)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha [_Dst], One OneMinusSrcAlpha
            Cull [_Cull] ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Chicago.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _MainTex_TexelSize;
                float _Lit, _Glow, _Dst, _Cull, _Pixel;
            CBUFFER_END
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 h : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 w : TEXCOORD1; float over : TEXCOORD2; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.p);
                if (i.h.x != 0) w.xy = ChProject(w.xy, i.h.x);
                o.p = TransformWorldToHClip(w);
                o.w = w.xy;
                o.uv = i.uv;
                o.c = i.c * _Color;
                if (_Glow > 1.5) o.c.a *= ChWindows(i.h.y);
                else if (_Glow > 0.5) o.c.a *= _ChEye.w;
                o.over = i.h.z < -0.5 ? 1 : 0;   // hangs over the street (CityView.Overhead)
                if (i.h.z > 0.5) o.c.a *= ChRoofOn(i.h.z);
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                // derivatives outside any branch; the pixel art's uv and light point only where it is pixel art
                float2 t = i.uv * _MainTex_TexelSize.zw, centre = ChPixelCentre(i.w, t), even = ChPixelUv(t, _MainTex_TexelSize);
                bool pixel = _Pixel > 0.5;
                float2 uv = pixel ? even : i.uv, at = pixel ? centre : i.w;
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * i.c;
                if (i.over > 0.5) c.a *= 1.0 - _ChUnder.w * (1.0 - smoothstep(0.45, 1.0, distance(i.w, _ChUnder.xy) / max(_ChUnder.z, 0.01)));
                if (_Lit < 0.5) c.rgb *= _Pixel > 0.5 ? ChPixelLight(ChStreetLight(at)) : ChStreetLight(i.w);
                else if (_Lit < 1.5) c.rgb *= _ChRoof.rgb;
                return c;
            }
            ENDHLSL
        }
    }
}
