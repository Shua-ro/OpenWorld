using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Makes figures and things stand IN a dungeon instead of on it. One rule: the same lights fall on the floor and on the figures.
/// Cold dark stone with pools of warm torchlight, dark where a wall meets the floor, a dark spot under everything that stands,
/// and an edge of light on the side of the nearest lamp. The eyes and wet shine of enemies stay bright, so they are easy to see.
/// All of it follows from the DungeonMap and the lamps, so it fits any layout. It belongs to the scene and takes back what it gave the hero.
/// On Low graphics the slimes' glow, the flicker and the dust are off.
/// </summary>
[DefaultExecutionOrder(600)] // after everything that moves or changes a picture
public class DungeonLook : MonoBehaviour
{
    [Range(0f, 1f), Tooltip("0 = soft, 1 = strong: darker stone, stronger torches.")]
    public float strength = 1f;

    [Tooltip("Colours the dark stone: bluer is colder. White = as it is.")]
    public Color tint = Color.white;
    [Tooltip("How strong the torches are.")]
    public float torchBy = 1f;

    [Header("Set by the builder")]
    public Light2D stone;
    public Light2D things;
    public Light2D[] torches = new Light2D[0];
    [Tooltip("Other lamps that light an edge: the altar, the boss door.")]
    public Light2D[] coldLamps = new Light2D[0];
    [Tooltip("Pillars, statues, chests: their pictures.")]
    public SpriteRenderer[] props = new SpriteRenderer[0];
    [Tooltip("Pictures that are light themselves: torches and fire bowls.")]
    public SpriteRenderer[] flames = new SpriteRenderer[0];
    public ParticleSystem[] dust = new ParticleSystem[0];
    public Material inTheDark, contact, plain;

    static readonly Color SoftStone = new Color(0.24f, 0.30f, 0.41f), StrongStone = new Color(0.10f, 0.135f, 0.215f);
    static readonly Color Fire = new Color(1f, 0.47f, 0.16f); // very orange: on blue stone a pale flame turns grey
    static readonly Color Warm = new Color(1f, 0.66f, 0.3f), Teal = new Color(0.2f, 0.75f, 0.85f), Cold = new Color(0.55f, 0.72f, 1f);
    const float FigureLift = 1.35f;  // figures are only this much brighter than the stone
    const float EdgeReach = 7f, Look4 = 0.4f;
    const float HeroFeet = 0.4375f;
    const int Fine = 16;             // pixels a tile in the shade picture

    static readonly int Edge = Shader.PropertyToID("_Edge"), Way = Shader.PropertyToID("_Way"), Shine = Shader.PropertyToID("_Shine"), Fill = Shader.PropertyToID("_Fill");

    class Figure
    {
        public SpriteRenderer body, over;
        public Transform foot;
        public Light2D glow;
        public float shine, fill;
        public bool edge;
    }

    readonly List<Figure> figures = new();
    readonly HashSet<SpriteRenderer> known = new();
    readonly List<Object> made = new();
    MaterialPropertyBlock block;
    Sprite spot;
    SpriteRenderer shade;
    Light2D his;
    float lookAgain;
    bool high;

    void Start()
    {
        block = new MaterialPropertyBlock();
        spot = Spot();
        Shade();
        foreach (var p in props) if (p != null) Add(p, 2f, 0f, true); // their shadows are made by the builder
        foreach (var f in flames) if (f != null) Add(f, 0.5f, 0f, false);
        high = GameSettings.HighGraphics;
        Apply();
    }

    /// <summary>Sets the lights by <see cref="strength"/>.</summary>
    public void Apply()
    {
        Color dark = Color.Lerp(SoftStone, StrongStone, strength) * tint;
        stone.color = dark;
        things.color = new Color(dark.r * FigureLift, dark.g * FigureLift, dark.b * FigureLift);
        foreach (var t in torches) { t.intensity = Torch; t.color = Fire; }
        if (shade != null) shade.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.75f, 1f, strength));
        foreach (var d in dust) if (d != null) d.gameObject.SetActive(high);
    }

    float Torch => Mathf.Lerp(1.5f, 2.3f, strength) * torchBy;

    void LateUpdate()
    {
        if (high != GameSettings.HighGraphics) { high = !high; Apply(); }
        if (high)
            for (int i = 0; i < torches.Length; i++)
                torches[i].intensity = Torch * (0.94f + 0.12f * Mathf.PerlinNoise(Time.time * 3f, i * 7.3f));

        lookAgain -= Time.unscaledDeltaTime;
        if (lookAgain <= 0f) { lookAgain = Look4; FindFigures(); }

        for (int i = figures.Count - 1; i >= 0; i--)
        {
            Figure f = figures[i];
            if (f.body == null) { figures.RemoveAt(i); continue; }
            Follow(f);
        }
    }

    void FindFigures()
    {
        known.RemoveWhere(k => k == null);
        var hero = Player.Instance;
        if (hero != null && hero.TryGetComponent(out SpriteRenderer body) && !known.Contains(body))
        {
            Add(body, 2f, 0f, true);
            Foot(hero.transform, Vector2.down * HeroFeet, 0.8f);
            his = Lamp(hero.transform, Cold, 0.22f, 3.2f);
        }
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (hero != null && h == hero.Health) continue;
            foreach (var r in h.GetComponentsInChildren<SpriteRenderer>())
            {
                if (known.Contains(r) || r.name is "Shadow" or "InTheDark" || r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("Sprite-Lit")) continue;
                Figure f = Add(r, 0.6f, 0f, true);
                if (!h.TryGetComponent(out SkeletonFight _)) f.glow = Lamp(r.transform, Teal, 0.4f, Mathf.Max(1.6f, r.bounds.size.x * 0.9f));
                break;
            }
        }
        foreach (var item in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None)) // loot must be found in the dark
            if (item.TryGetComponent(out SpriteRenderer r) && !known.Contains(r)) Add(r, 2f, 0.45f, false);
    }

    // ------------------------------------------------------------ what a figure gets

    Figure Add(SpriteRenderer body, float shine, float fill, bool edge)
    {
        var over = new GameObject("InTheDark").AddComponent<SpriteRenderer>();
        over.transform.SetParent(body.transform, false);
        over.sharedMaterial = inTheDark;
        over.sortingLayerID = body.sortingLayerID;
        over.sortingOrder = body.sortingOrder + 1;
        var f = new Figure { body = body, over = over, shine = shine, fill = fill, edge = edge };
        figures.Add(f);
        known.Add(body);
        made.Add(over.gameObject);
        return f;
    }

    void Foot(Transform parent, Vector2 at, float width)
    {
        var r = new GameObject("Foot").AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = spot;
        r.sharedMaterial = contact;
        r.sortingLayerName = "FrontObjects"; // over the ground, under everything that stands
        r.transform.localScale = new Vector3(width, Mathf.Min(0.4f, width * 0.38f), 1f);
        r.transform.position = (Vector2)parent.position + at;
        figures.Add(new Figure { body = parent.GetComponentInChildren<SpriteRenderer>(), foot = r.transform });
        footOf[r.transform] = (parent, at);
    }

    readonly Dictionary<Transform, (Transform of, Vector2 at)> footOf = new();

    Light2D Lamp(Transform parent, Color color, float intensity, float radius)
    {
        var l = new GameObject("Glow").AddComponent<Light2D>();
        l.transform.SetParent(parent, false);
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightInnerRadius = 0f;
        float size = Mathf.Max(0.01f, Mathf.Abs(parent.lossyScale.x));
        l.pointLightOuterRadius = radius / size;
        l.falloffIntensity = 0.6f;
        l.targetSortingLayers = System.Array.ConvertAll(SortingLayer.layers, s => s.id);
        made.Add(l.gameObject);
        return l;
    }

    void Follow(Figure f)
    {
        if (f.foot != null)
        {
            var (of, at) = footOf[f.foot];
            f.foot.position = (Vector2)of.position + at;
            bool show = f.body.enabled && f.body.gameObject.activeInHierarchy;
            if (f.foot.gameObject.activeSelf != show) f.foot.gameObject.SetActive(show);
            return;
        }
        f.over.enabled = f.body.enabled;
        if (f.glow != null) f.glow.enabled = high && f.body.enabled;
        if (!f.body.enabled) return;
        f.over.sprite = f.body.sprite;
        f.over.flipX = f.body.flipX;
        f.over.flipY = f.body.flipY;
        f.over.color = f.body.color;

        Color light = Color.clear;
        Vector2 way = Vector2.up;
        if (f.edge) Nearest(f.body.bounds.center, ref light, ref way);
        if (f.body.flipX) way.x = -way.x;
        f.over.GetPropertyBlock(block);
        block.SetColor(Edge, light);
        block.SetVector(Way, way);
        block.SetFloat(Shine, f.shine);
        block.SetFloat(Fill, f.fill);
        f.over.SetPropertyBlock(block);
    }

    void Nearest(Vector2 at, ref Color light, ref Vector2 way)
    {
        float best = EdgeReach;
        foreach (var set in new[] { torches, coldLamps })
            foreach (var l in set)
            {
                Vector2 to = (Vector2)l.transform.position - at;
                float far = to.magnitude;
                if (far >= best) continue;
                best = far;
                light = set == torches ? Warm : Teal;
                light.a = Mathf.Lerp(0.55f, 0.85f, strength) * (1f - far / EdgeReach);
                way = new Vector2(Mathf.Round(to.x / far), Mathf.Round(to.y / far));
            }
    }

    // ------------------------------------------------------------ pictures

    // An oval, soft in three steps.
    Sprite Spot()
    {
        const int n = 32;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 16f;
                t.SetPixel(x, y, new Color(0f, 0f, 0f, d > 1f ? 0f : d > 0.8f ? 0.35f : d > 0.6f ? 0.6f : 0.85f));
            }
        t.Apply();
        made.Add(t);
        var s = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2f, n);
        made.Add(s);
        return s;
    }

    // Rooms get darker towards their walls, narrow ways are darker than rooms. Dark along the walls, darkest in corners and at the foot of the wall behind, and worn patches so the floor isn't one flat colour.
    void Shade()
    {
        DungeonMap map = DungeonMap.Current;
        if (map == null || map.areas.Length == 0) return;
        RectInt all = map.areas[0];
        foreach (var a in map.areas) all.SetMinMax(Vector2Int.Min(all.min, a.min), Vector2Int.Max(all.max, a.max));
        all.SetMinMax(all.min - Vector2Int.one, all.max + Vector2Int.one * 3);
        var floor = new bool[all.width, all.height];
        foreach (var a in map.areas) foreach (var p in a.allPositionsWithin) floor[p.x - all.x, p.y - all.y] = true;
        bool F(int x, int y) => x >= 0 && y >= 0 && x < all.width && y < all.height && floor[x, y];

        int w = all.width * Fine, h = all.height * Fine;
        var pixels = new Color32[w * h];
        for (int cy = 0; cy < all.height; cy++)
            for (int cx = 0; cx < all.width; cx++)
            {
                bool ground = F(cx, cy), low = !ground && F(cx, cy - 1);
                if (!ground && !low) continue;
                bool up = !F(cx, cy + 1), down = !F(cx, cy - 1), left = !F(cx - 1, cy), right = !F(cx + 1, cy);
                for (int py = 0; py < Fine; py++)
                    for (int px = 0; px < Fine; px++)
                    {
                        float u = (px + 0.5f) / Fine, v = (py + 0.5f) / Fine, light = 1f;
                        if (low) light = 1f - 0.5f * Fall(v, 0.8f);
                        else
                        {
                            if (up) light *= 1f - 0.62f * Fall(1f - v, 0.95f);
                            if (down) light *= 1f - 0.35f * Fall(v, 0.7f);
                            if (left) light *= 1f - 0.45f * Fall(u, 0.8f);
                            if (right) light *= 1f - 0.45f * Fall(1f - u, 0.8f);
                            // the end of a wall that sticks into the floor
                            if (!up && !left && !F(cx - 1, cy + 1)) light *= 1f - 0.5f * Fall(new Vector2(u, 1f - v).magnitude, 0.8f);
                            if (!up && !right && !F(cx + 1, cy + 1)) light *= 1f - 0.5f * Fall(new Vector2(1f - u, 1f - v).magnitude, 0.8f);
                            float near = Wide; // to the nearest wall
                            for (int ny = -2; ny <= 2; ny++)
                                for (int nx = -2; nx <= 2; nx++)
                                    if (!F(cx + nx, cy + ny))
                                        near = Mathf.Min(near, new Vector2(Mathf.Max(0f, Mathf.Max(nx - u, u - nx - 1f)), Mathf.Max(0f, Mathf.Max(ny - v, v - ny - 1f))).magnitude);
                            light *= 1f - 0.38f * (1f - Mathf.SmoothStep(0f, 1f, near / Wide));
                            float worn = Mathf.PerlinNoise((all.x + cx + u) * 0.8f + 50f, (all.y + cy + v) * 0.8f + 50f);
                            light *= 1f - 0.2f * Mathf.SmoothStep(0f, 1f, (worn - 0.42f) * 3f);
                        }
                        float dark = (1f - light) * 10f;
                        dark = (int)(dark + Uneven[(py & 3) * 4 + (px & 3)] / 16f) / 10f; // steps, not a smooth blur
                        pixels[(cy * Fine + py) * w + cx * Fine + px] = new Color(0.01f, 0.02f, 0.05f, dark);
                    }
            }
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        t.SetPixels32(pixels);
        t.Apply(false, true);
        made.Add(t);
        var s = Sprite.Create(t, new Rect(0, 0, w, h), Vector2.zero, Fine, 0, SpriteMeshType.FullRect);
        made.Add(s);
        shade = new GameObject("Shade").AddComponent<SpriteRenderer>();
        shade.transform.SetParent(transform, false);
        shade.transform.position = new Vector3(all.x, all.y);
        shade.sprite = s;
        shade.sharedMaterial = plain;
        shade.sortingOrder = -70; // over floor and walls, under what hangs on them
    }

    const float Wide = 2.5f; // tiles
    static readonly int[] Uneven = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    static float Fall(float far, float reach) => far >= reach ? 0f : (1f - far / reach) * (1f - far / reach);

    void OnDestroy()
    {
        foreach (var o in made) if (o != null) Destroy(o);
    }
}
