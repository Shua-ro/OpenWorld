// A soft shape as big as the screen that drifts over the world: cloud shadows by day, mist at night (MapLook.cs).
// It moves in whole art pixels and stands still while the game is paused. The quad only has to cover the screen.
Shader "OpenWorld/Drift"
{
    Properties
    {
        [NoScaleOffset] _Shape ("Shape (alpha)", 2D) = "black" {}
        _Color ("Colour", Color) = (0, 0, 0, 1)
        _Size ("World units per picture", Vector) = (32, 32, 0, 0)
        _Wind ("Units per second", Vector) = (0.5, -0.2, 0, 0)
        _Clear ("Clear around the middle: none within x, full from y", Vector) = (-2, -1, 0, 0)
    }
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
            TEXTURE2D(_Shape); SAMPLER(sampler_Shape);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _Size, _Wind, _Clear;
            CBUFFER_END
            struct A { float3 at : POSITION; };
            struct V { float4 clip : SV_POSITION; float2 world : TEXCOORD0; };
            V Vert(A i) { V o; float3 w = TransformObjectToWorld(i.at); o.clip = TransformWorldToHClip(w); o.world = w.xy; return o; }
            half4 Frag(V i) : SV_Target
            {
                const float P = 32;
                float2 at = (floor(i.world * P) + 0.5 - floor(_Wind.xy * _Time.y * P)) / P;
                half a = SAMPLE_TEXTURE2D_LOD(_Shape, sampler_Shape, at / _Size.xy, 0).a;
                a *= smoothstep(_Clear.x, _Clear.y, length((i.world - _WorldSpaceCameraPos.xy) * float2(1, 1.7)));
                return half4(_Color.rgb, _Color.a * a);
            }
            ENDHLSL
        }
    }
}
