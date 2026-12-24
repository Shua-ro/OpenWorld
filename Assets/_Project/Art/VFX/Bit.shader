// Small particles in their own colour, untouched by the lights: leaves and fireflies (MapLook.cs).
Shader "OpenWorld/Bit"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, Zero One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float3 at : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 clip : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.clip = TransformObjectToHClip(i.at); o.color = i.color; o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color; }
            ENDHLSL
        }
    }
}
