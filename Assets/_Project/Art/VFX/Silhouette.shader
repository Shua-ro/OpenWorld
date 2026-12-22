// Draws a sprite as one flat colour (its SpriteRenderer colour). Skips see-through pixels like the soft shadow.
Shader "OpenWorld/Silhouette"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            struct v { float4 pos : POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            struct f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            f vert(v i) { f o; o.pos = UnityObjectToClipPos(i.pos); o.uv = i.uv; o.col = i.col; return o; }
            fixed4 frag(f i) : SV_Target { clip(tex2D(_MainTex, i.uv).a - 0.8); return i.col * _Color; }
            ENDHLSL
        }
    }
}
