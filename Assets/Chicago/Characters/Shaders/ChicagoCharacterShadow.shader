Shader "Chicago/CharacterShadow"
{
    // A figure's shadow on the floor (y = 0): its shapes laid flat along the light, in the floor's own colour, darker. The
    // darkest wins (Min), so shapes over each other do not darken twice. No stencil: straight to a window there may be none.
    Properties
    {
        _Dark ("Darkness", Range(0, 1)) = .45
        _BaseColor ("The floor's colour", Color) = (.5, .5, .5, 1)
        _Surface ("The floor's roughness", Vector) = (.95, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual BlendOp Min Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Surface;
            float _Dark;
            CBUFFER_END
            #include "ChicagoCharacterLight.hlsl"
            float4 _CharShadow;   // towards the light, as this floor sees it
            float _Through;       // how much light the cloth that throws it lets by

            struct V { float4 p : SV_POSITION; float h : TEXCOORD0; float3 w : TEXCOORD1; };

            V vert(float4 p : POSITION)
            {
                V o;
                float3 w = TransformObjectToWorld(p.xyz);
                o.h = max(w.y, 0);
                w.xz -= _CharShadow.xz / max(_CharShadow.y, 0.3) * o.h;
                w.y = 0.004;
                o.w = w;
                o.p = TransformWorldToHClip(w);
                return o;
            }

            float4 frag(V i) : SV_Target
            {
                float3 floorColour = Painted(_BaseColor.rgb, float3(0, 1, 0), normalize(_WorldSpaceCameraPos - i.w), i.w, _Surface.x, 0);
                return float4(floorColour * (1 - _Dark * (1 - _Through) * saturate(1.15 - i.h * 0.3)), 1);
            }
            ENDHLSL
        }
    }
}
