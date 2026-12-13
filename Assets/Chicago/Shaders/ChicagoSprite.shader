Shader "Chicago/Sprite"
{
    // People, cars and furniture: SpriteRenderers lit by the street's light field.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Lit ("Lit", Float) = 1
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Lit;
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
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c;
                if (_Lit > 0.5) c.rgb *= ChStreetLight(i.w);
                return c;
            }
            ENDHLSL
        }
    }
}
