Shader "Chicago/Sprite"
{
    // People, cars and furniture: SpriteRenderers lit by the street's light field.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Lit ("Lit", Float) = 1
        _Pixel ("Pixel art (U008.5)", Float) = 0
    }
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Chicago.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Lit, _Pixel;
            CBUFFER_END
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 w : TEXCOORD1; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(UnityFlipSprite(i.p, unity_SpriteProps.xy));
                o.p = TransformWorldToHClip(w);
                o.w = w.xy;
                o.uv = i.uv;
                o.c = i.c * _Color * unity_SpriteColor;
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                // derivatives outside any branch; the pixel art's uv and light point only where it is pixel art
                float2 t = i.uv * _MainTex_TexelSize.zw, centre = ChPixelCentre(i.w, t), even = ChPixelUv(t, _MainTex_TexelSize);
                bool pixel = _Pixel > 0.5;
                float2 uv = pixel ? even : i.uv, at = pixel ? centre : i.w;
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * i.c;
                if (_Lit > 0.5)
                {
                    float3 light = ChStreetLight(at);
                    c.rgb *= _Pixel > 0.5 ? ChPixelLight(light) : light;
                }
                return c;
            }
            ENDHLSL
        }
    }
}
