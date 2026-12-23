// Shadows on the ground (MapShadows.cs). It darkens what is under it, so it works by day and at night, and where two
// shadows overlap it doesn't get darker: each pixel is only drawn once (stencil).
Shader "OpenWorld/Ground Shadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shape", 2D) = "white" {}
        _Dim ("Taken away at full alpha", Color) = (0.9, 1, 0.84, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Blend DstColor Zero, Zero One
        Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Dim;
            CBUFFER_END
            struct A { float3 at : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.clip = TransformObjectToHClip(i.at); o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                clip(a - 0.1);
                return half4(1 - a * _Dim.rgb, 1);
            }
            ENDHLSL
        }
    }
}
