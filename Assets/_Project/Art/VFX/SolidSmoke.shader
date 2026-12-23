// Solid black-violet smoke for the clearing (MistVfx.cs drives it). Every pixel is one of four flat colours or nothing:
// no transparency, no soft edges, on the game's own pixel grid. It grows, curls and breaks by changing shape.
Shader "OpenWorld/Solid Smoke"
{
    Properties
    {
        [HideInInspector] _MainTex ("Unused", 2D) = "white" {}
        _Core ("Core", Color) = (0.035, 0.027, 0.06, 1)
        _Deep ("Deep violet", Color) = (0.115, 0.065, 0.2, 1)
        _Mid ("Violet", Color) = (0.24, 0.13, 0.42, 1)
        _Rim ("Rim", Color) = (0.6, 0.41, 0.96, 1)
        _Centre ("Centre (world)", Vector) = (0, 0, 0, 0)
        _T ("Time", Float) = 0
        _Grow ("0 none, 1 covers all", Range(0, 1)) = 0
        _Cuts ("Width of the three cuts", Vector) = (0, 0, 0, 0)
        _Cut1 ("Cut: x, y, angle", Vector) = (0, 0, 0, 0)
        _Cut2 ("Cut: x, y, angle", Vector) = (0, 0, 0, 0)
        _Cut3 ("Cut: x, y, angle", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Blend Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Core, _Deep, _Mid, _Rim;
            float4 _Centre, _Cuts, _Cut1, _Cut2, _Cut3;
            float _T, _Grow;
            CBUFFER_END

            static const float TAU = 6.2831853, PX = 1.0 / 32.0;

            struct V { float4 clip : SV_POSITION; float2 world : TEXCOORD0; };

            V Vert(float3 at : POSITION)
            {
                V o;
                float3 w = TransformObjectToWorld(at);
                o.clip = TransformWorldToHClip(w);
                o.world = w.xy;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            // Smooth noise. around > 0: it repeats after that many cells in x, so a ring closes.
            float Noise(float2 p, float around)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                float a = i.x, b = i.x + 1;
                if (around > 0) { a -= around * floor(a / around); b -= around * floor(b / around); }
                return lerp(lerp(Hash(float2(a, i.y)), Hash(float2(b, i.y)), f.x), lerp(Hash(float2(a, i.y + 1)), Hash(float2(b, i.y + 1)), f.x), f.y);
            }

            float Part(float from, float to) { return smoothstep(from, to, _Grow); }

            // Ribbons that curl in from far away, each ending in a sharp tip. Returns about how deep inside one we are (units).
            float Ribbons(float2 p, float time, float arms, float pitch, float seed, float tip, float wide, float flat)
            {
                p.y *= flat;
                p += (float2(Noise(p * 0.5 + float2(seed, -time * 0.5), 0), Noise(p * 0.55 + float2(-seed, time * 0.6), 0)) - 0.5) * float2(2.6, 2.2);
                float r = length(p) + 0.001, turn = atan2(p.y, p.x) / TAU, far = log(r);
                float s = arms * turn + pitch * far + time * arms * 0.16 + seed * 0.37;
                float arm = floor(s); arm -= arms * floor(arm / arms);
                float off = abs(frac(s) - 0.5) * 2;
                float start = tip * (0.65 + 0.75 * Hash(float2(arm, seed)));
                float lick = (0.5 - abs(Noise(float2(turn * 18 + seed, far * 4 + time * 2.2), 18) * 2 - 1)) * 0.6 // folded: creases, not bumps
                           + (0.5 - abs(Noise(float2(turn * 37 + seed, far * 9 + time * 3.5), 37) * 2 - 1)) * 0.35;
                float width = r < start ? -1 : wide * pow(saturate((r - start) / (2.2 + 0.12 * r)), 0.8) * (1 + lick) - 0.02;
                return (width - off) * r / (2 * length(float2(arms / TAU, pitch)));
            }

            // How deep inside a cut we are. It has ragged sides.
            float Cut(float2 p, float4 cut, float width)
            {
                if (width <= 0) return -9;
                float2 d = p - cut.xy;
                float2 dir = float2(cos(cut.z), sin(cut.z));
                float along = dot(d, dir), across = abs(d.y * dir.x - d.x * dir.y);
                float ragged = 1 + 0.9 * (Noise(float2(along * 1.3 + cut.z * 7, _T * 1.5), 0) - 0.5) + 0.5 * (Noise(float2(along * 4, _T * 3), 0) - 0.5);
                return width * ragged - across;
            }

            half4 Frag(V i) : SV_Target
            {
                float2 world = (floor(i.world / PX) + 0.5) * PX;
                float2 p = world - _Centre.xy;

                float flat = 2.1 - 1.1 * Part(0.1, 0.5); // low along the ground first, then it rises
                float tip = 9.0 - 8.6 * Part(0.0, 0.75);
                float wide = 0.16 + 0.42 * Part(0.1, 0.6) + 0.5 * Part(0.7, 1.0);
                float back = Ribbons(p, _T * 0.8, 5, 1.1, 3, tip * 1.05, wide * 1.05, flat);
                float front = Ribbons(p, _T, 4, 1.6, 8, tip, wide * 0.85, flat);

                int c = -1; // 0 core, 1 deep, 2 violet, 3 rim
                if (back > 0) c = back < 1.6 * PX ? 3 : back < 4 * PX ? 2 : 1;
                if (front > 0) c = front < 1.6 * PX ? 3 : front < 6 * PX ? 1 : 0;

                // The rest: a solid wall with flame-like teeth that closes in from the edges of the screen.
                float far = length(p * float2(0.62, 1));
                float turn = (atan2(p.y, p.x) / TAU + _T * 0.1 + 0.055 * far) * 19 + (Noise(p * 0.8 + _T, 0) - 0.5) * 0.9;
                float tooth = floor(turn); tooth -= 19 * floor(tooth / 19);
                float teeth = pow(1 - abs(frac(turn) - 0.5) * 2, 1.4) * (1.2 + 3.6 * Noise(float2(tooth * 7.3, _T * 1.3), 0));
                teeth = lerp(Noise(p * 1.3 + float2(_T, -_T * 1.4), 0) * 3.2, teeth, smoothstep(1.5, 5, far)); // all of them meeting in the middle would be a pinwheel
                float wall = far - (12.5 - 15 * Part(0.5, 1.0)) + teeth;
                if (wall > 0) c = wall < 1.6 * PX ? 3 : wall < 8 * PX ? 2 : (back > 0 && back < 5 * PX) || (front > 0 && front < 3 * PX) ? 1 : 0;

                float cut = max(Cut(p, _Cut1, _Cuts.x), max(Cut(p, _Cut2, _Cuts.y), Cut(p, _Cut3, _Cuts.z)));
                if (c >= 0 && cut > -5 * PX) c = cut > -1.6 * PX ? 3 : max(c, 2);

                if (cut > 0 || c < 0) discard;
                return c == 0 ? _Core : c == 1 ? _Deep : c == 2 ? _Mid : _Rim;
            }
            ENDHLSL
        }
    }
}
