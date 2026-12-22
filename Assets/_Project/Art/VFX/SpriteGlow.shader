// Additive sprite: adds light to whatever is behind it instead of covering it.
Shader "OpenWorld/SpriteGlow"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v { float4 pos : POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            struct f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            f vert(v i) { f o; o.pos = UnityObjectToClipPos(i.pos); o.uv = i.uv; o.col = i.col; return o; }
            // The project blends in linear space, which makes added light look dim and orange.
            // The extra lift for strong light brings back the bright yellow gold it was drawn with.
            fixed4 frag(f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.col;
                return fixed4(c.rgb * c.a * (1 + 1.1 * c.a), 0);
            }
            ENDHLSL
        }
    }
}
