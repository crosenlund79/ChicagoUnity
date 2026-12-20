Shader "Hidden/Chicago/CharacterData"
{
    // What the pixel finisher needs of a figure seen straight down (the Editor's ChicagoBake, pass 1, in Unity's own axes):
    // R the material's number / 255, G the key light on it, B its height above the ground / 2 m. Drawn by PixelFigure.
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _Data;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float h : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                float4 w = mul(unity_ObjectToWorld, float4(i.p.xyz, 1));
                o.p = mul(UNITY_MATRIX_VP, w);
                o.n = mul(i.n, (float3x3)unity_WorldToObject);
                o.h = w.y;
                return o;
            }

            float4 frag(V i) : SV_Target
            {
                float light = dot(normalize(i.n), normalize(float3(-0.55, 1.35, 0.835)));
                return float4(_Data.x, light * 0.5 + 0.5, saturate(i.h / 2.0), 1);
            }
            ENDHLSL
        }
    }
}
