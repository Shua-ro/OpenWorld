// Lies over a sprite that stands in the dark (DungeonLook.cs) and ignores the lights: its brightest pixels (eyes, wet shine)
// stay bright, and the edge towards the nearest lamp gets a line one pixel wide in the lamp's colour.
Shader "OpenWorld/In The Dark"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Edge ("Edge colour, alpha = how strong", Color) = (0,0,0,0)
        _Way ("Towards the lamp, in pixels of the picture", Vector) = (0,1,0,0)
        _Shine ("Brighter than this stays bright", Float) = 2
        _Fill ("The rest of the picture, how strong", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, Zero One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Edge;
            float4 _Way;
            float _Shine, _Fill;
            struct v { float4 pos : POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            struct f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            f vert(v i) { f o; o.pos = UnityObjectToClipPos(i.pos); o.uv = i.uv; o.col = i.col; return o; }
            fixed4 frag(f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                clip(c.a - 0.5);
                float2 uv = i.uv + _Way.xy * _MainTex_TexelSize.xy;
                float edge = step(tex2Dlod(_MainTex, float4(uv, 0, 0)).a, 0.5) * _Edge.a;
                float shine = step(_Shine, dot(LinearToGammaSpace(c.rgb), float3(0.3, 0.59, 0.11)));
                fixed4 o = fixed4(c.rgb * i.col.rgb, max(shine, _Fill));
                if (shine < 0.5 && edge > 0.01) o = fixed4(_Edge.rgb, max(edge, _Fill));
                o.a *= i.col.a;
                return o;
            }
            ENDHLSL
        }
    }
}
