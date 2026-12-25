// Everything a boss draws on the floor, in whole game pixels: the red warnings, the wave of a landing, acid pools and cracks.
// Red = it will hurt here. Acid green = it hurts while you stand in it. Pale blue = safe. DangerZone.cs sets the numbers.
Shader "OpenWorld/DangerZone"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Base ("Warned", Color) = (0.55, 0.05, 0.06, 1)
        _Full ("Filled", Color) = (0.95, 0.13, 0.07, 1)
        _Rim ("Edge", Color) = (1, 0.27, 0.13, 1)
        _Hot ("Hottest", Color) = (1, 0.9, 0.55, 1)
        _Ink ("Outline", Color) = (0.09, 0.01, 0.04, 1)
        _Acid ("Acid", Color) = (0.36, 0.72, 0.13, 1)
        _AcidDeep ("Acid, deep", Color) = (0.12, 0.36, 0.14, 1)
        _AcidRim ("Acid, edge", Color) = (0.82, 1, 0.35, 1)
        _Calm ("Safe", Color) = (0.55, 0.95, 1, 1)
    }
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
            #define PX 0.03125
            #define TAU 6.2831853

            fixed4 _Base, _Full, _Rim, _Hot, _Ink, _Acid, _AcidDeep, _AcidRim, _Calm;
            float _Shape, _Fill, _Age, _Seed, _Band;
            float4 _Place;               // middle (a lane: its start), half size (a lane: length, half its width)
            float4 _Way;                 // a lane's direction
            float4 _Floor;               // the room: middle, half size
            float4 _Safe1, _Safe2, _Safe3; // middle, half size

            struct v { float4 pos : POSITION; fixed4 col : COLOR; };
            struct f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; fixed4 col : COLOR; };
            f vert(v i) { f o; o.pos = UnityObjectToClipPos(i.pos); o.world = mul(unity_ObjectToWorld, i.pos).xy; o.col = i.col; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 c = floor(p), u = frac(p); u = u * u * (3 - 2 * u);
                return lerp(lerp(hash(c), hash(c + float2(1, 0)), u.x), lerp(hash(c + float2(0, 1)), hash(c + float2(1, 1)), u.x), u.y);
            }
            // How far inside an oval, in tiles. Outside: below 0.
            float inside(float2 p, float2 size)
            {
                float k = length(p / size);
                return (1 - k) * k / max(length(p / (size * size)), 0.0001);
            }
            fixed4 over(fixed4 under, fixed4 top) // top on under
            {
                float a = top.a + under.a * (1 - top.a);
                return fixed4((top.rgb * top.a + under.rgb * under.a * (1 - top.a)) / max(a, 0.001), a);
            }
            fixed4 tint(fixed4 c, float a) { return fixed4(c.rgb, a); }

            // The shared look of every red warning. d = tiles from the edge, mark = 0..1 the drawing inside it.
            fixed4 danger(float d, bool full, float front, float mark)
            {
                float late = saturate((_Fill - 0.78) / 0.22), blink = late * step(0.5, frac(_Age * 11));
                if (d < -PX) return tint(_Rim, 0.30 * saturate(1 + d / (7 * PX)));
                if (d < 0) return tint(_Ink, 0.9);
                fixed4 c;
                if (d < 2 * PX) c = tint(lerp(_Rim, _Hot, max(blink, 0.35 + 0.35 * sin(_Age * 9))), 1);
                else if (d < 3 * PX) c = tint(_Ink, 0.75);
                else
                {
                    c = full ? tint(_Full, 0.58) : tint(_Base, 0.42);
                    c = over(c, tint(full ? _Hot : _Rim, mark * (full ? 0.5 : 0.6)));
                    c = over(c, tint(_Hot, front));
                    c = over(c, tint(_Hot, blink * 0.4));
                }
                return c;
            }

            fixed4 oval(float2 w, bool pulling)
            {
                float2 p = w - _Place.xy, s = _Place.zw;
                float k = length(p / s), a = atan2(p.y / s.y, p.x / s.x) / TAU, small = min(s.x, s.y);
                float mark = 0;
                // A ring of fangs that closes like a mouth, long and short in turn. 0 = none here, 1 = its dark edge, 2 = inside.
                float bite = 0;
                if (small > 0.5)
                {
                    float count = 2 * round(clamp((s.x + s.y) * 3.4, 10, 34) / 2), tooth = a * count, side = abs(frac(tooth) - 0.5);
                    float base = 1 - 4 * PX / small, grown = lerp(0.2, 0.46, _Fill * _Fill) * (frac(floor(tooth) * 0.5) < 0.25 ? 1 : 0.62);
                    float share = (k - (base - grown)) / grown;     // 0 at its tip, 1 at the ring
                    float room = (share * 0.46 - side) / count * TAU * k * small * 1.2; // tiles from its edge
                    if (k < base && share > 0) bite = room > PX * 1.2 ? 2 : room > -PX * 0.4 ? 1 : 0;
                }
                if (pulling)
                {
                    float lane = floor(a * 30), run = frac(k * 1.6 + _Age * 1.5 + hash(float2(lane, 3)));
                    mark = step(0.45, hash(float2(lane, 7))) * step(run, 0.32) * step(0.2, k);
                }
                else if (small > 0.7)
                {
                    mark = step(abs(k - 0.44), 1.3 * PX / small) * step(frac(a * 12 - _Age * 0.6), 0.6);
                }
                float d = inside(p, s);
                fixed4 c = danger(d, k < _Fill, step(abs(k - _Fill) * small, 1.2 * PX) * step(0.02, _Fill), mark);
                if (bite > 0 && d > 3 * PX) c = over(c, bite > 1.5 ? tint(lerp(_Rim, _Hot, saturate(_Fill * 1.3 - 0.35)), 0.95) : tint(_Ink, 0.85));
                return c;
            }

            fixed4 lane(float2 w)
            {
                float2 p = w - _Place.xy;
                float x = dot(p, _Way.xy), y = abs(p.x * -_Way.y + p.y * _Way.x), full = _Fill * _Place.z;
                float d = min(min(x, _Place.z - x), _Place.w - y);
                float mark = step(frac((x + y) * 0.7 - _Age * 2.4), 0.26) * step(y, _Place.w - 0.2);
                return danger(d, x < full, step(abs(x + y * 0.6 - full), 1.6 * PX), mark);
            }

            fixed4 safe(float2 w, float4 s, inout float d)
            {
                if (s.z <= 0) return 0;
                float2 p = w - s.xy;
                float i = inside(p, s.zw);
                d = min(d, -i);
                if (i < 0) return 0;
                float k = length(p / s.zw);
                float ring = step(frac(k * 2 - _Age * -1.2), 0.12) * step(k, 0.9);
                return i < 2 * PX ? tint(_Calm, 1) : i < 3 * PX ? tint(_Ink, 0.6) : tint(_Calm, 0.10 + 0.35 * ring);
            }

            fixed4 room(float2 w)
            {
                float2 p = abs(w - _Place.xy);
                float d = min(_Place.z - p.x, _Place.w - p.y);
                if (d < 0) return 0;
                fixed4 calm = safe(w, _Safe1, d); calm = over(calm, safe(w, _Safe2, d)); calm = over(calm, safe(w, _Safe3, d));
                if (calm.a > 0) return calm;
                float n = noise(w * 1.1 + _Age * 0.15) * 0.7 + noise(w * 2.7 - _Age * 0.2) * 0.3;
                float level = _Fill * 1.1 - 0.05;
                float hatch = step(frac((w.x + w.y) * 0.8 - _Age * 0.9), 0.14);
                return danger(d, n < level, step(abs(n - level), 0.012), hatch);
            }

            // The wave a landing sends over the floor. Only the band hurts; the rest is dust behind it.
            fixed4 wave(float2 w)
            {
                float2 p = w - _Place.xy;
                float d = inside(p, _Place.zw), a = atan2(p.y / _Place.w, p.x / _Place.z);
                d += (noise(float2(a * 9, _Seed)) - 0.5) * 0.12;
                float b = abs(d);
                if (b < _Band * 0.4) return tint(_Hot, 1);
                if (b < _Band - PX) return tint(d < 0 ? _Rim : _Full, 0.92);
                if (b < _Band) return tint(_Ink, 0.9);
                float back = (d - _Band) / 1.1;
                if (back < 0 || back > 1) return 0;
                return tint(_Full, step(back, noise(float2(a * 14, d * 5 + _Age * 3))) * 0.5 * (1 - back));
            }

            fixed4 pool(float2 w)
            {
                float2 p = w - _Place.xy, s = _Place.zw * _Fill;
                float a = atan2(p.y / s.y, p.x / s.x);
                float k = length(p / s) + 0.07 * sin(3 * a + _Seed) + 0.05 * sin(5 * a - _Seed * 2 + _Age * 1.3) + 0.02 * sin(9 * a + _Age * 2);
                float d = (1 - k) * min(s.x, s.y);
                if (d < 0) return tint(_AcidRim, 0.16 * saturate(1 + d / (6 * PX)));
                if (d < PX) return tint(_AcidDeep * 0.35, 0.9);
                if (d < 2.6 * PX) return tint(_AcidRim, 0.95);
                float n = noise(w * 3 + float2(_Age * 0.35, _Seed));
                fixed4 c = tint(n > 0.55 ? _Acid : _AcidDeep, 0.8);
                float2 cell = floor(w * 4), at = frac(w * 4) - 0.5;
                float h = hash(cell + floor(_Seed * 10)), t = frac(_Age * 0.8 + h * 7), l = length(at);
                if (h > 0.62 && abs(l - 0.38 * t) < 0.13) c = tint(_AcidRim, 0.9);
                return c;
            }

            // _Fill: 0 = just broken and glowing, 1 = old.
            fixed4 crack(float2 w)
            {
                float2 p = w - _Place.xy;
                float k = length(p / _Place.zw), a = atan2(p.y / _Place.w, p.x / _Place.z) / TAU * 11 + _Seed;
                a += (noise(float2(k * 7, floor(a) * 3 + _Seed)) - 0.5) * 0.9;
                float i = floor(a), reach = 0.6 + 0.4 * hash(float2(i, _Seed));
                float off = abs(frac(a) - 0.5) / 11 * TAU * k * _Place.z;
                float wide = 0.13 * (1 - k / reach);
                if (k > reach || off > wide + PX) return 0;
                float heat = saturate(1 - _Fill * 1.6) * (1 - k * 0.5);
                if (off > wide) return tint(_Ink, 0.55);
                return tint(lerp(_Ink, lerp(_Full, _Hot, heat), saturate(heat * 1.6)), 0.95);
            }

            fixed4 frag(f i) : SV_Target
            {
                float2 w = (floor(i.world / PX) + 0.5) * PX;
                float2 r = abs(w - _Floor.xy) - _Floor.zw;
                if (_Floor.z > 0 && (r.x > 0 || r.y > 0)) return 0; // not on the walls
                fixed4 c;
                if (_Shape < 0.5) c = oval(w, false);
                else if (_Shape < 1.5) c = oval(w, true);
                else if (_Shape < 2.5) c = lane(w);
                else if (_Shape < 3.5) c = room(w);
                else if (_Shape < 4.5) c = wave(w);
                else if (_Shape < 5.5) c = pool(w);
                else c = crack(w);
                c.a *= i.col.a;
                return c;
            }
            ENDHLSL
        }
    }
}
