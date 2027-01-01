using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How an item on the ground looks besides its name: a shadow, and light rays for Rare and Unique. Every ItemPickup makes
/// its own; nothing to set up. It stays put while the item bobs. The names are <see cref="LootNames"/>.
/// </summary>
public class GroundLook : MonoBehaviour
{
    const int PPU = 32;
    const float RiseTime = 0.35f;
    static readonly Color32 ShadowColor = new(16, 10, 24, 95), Hot = new(255, 205, 175, 255);

    static readonly List<GroundLook> all = new();
    public static IReadOnlyList<GroundLook> All => all;

    ItemPickup pickup;
    SpriteRenderer rays;
    float lightAge = -1f;

    public ItemPickup Pickup => pickup;
    /// <summary>How far under the item its name has its own place.</summary>
    public float Below { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { all.Clear(); shadowSprite = rareRays = uniqueRays = null; unlit = null; }

    public static GroundLook For(ItemPickup pickup)
    {
        var look = new GameObject("GroundLook").AddComponent<GroundLook>();
        look.transform.position = pickup.Home;
        look.pickup = pickup;
        look.Build();
        LootNames.Ensure();
        return look;
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Build()
    {
        var picture = pickup.GetComponentInChildren<SpriteRenderer>();
        bool big = picture != null && picture.sprite != null && picture.sprite.bounds.size.y > 0.8f; // swords, potions
        Below = big ? 23.5f / PPU : 16.5f / PPU;

        if (pickup.transform.Find("Ground") == null) // stones and materials bring their own shadow
        {
            var shadow = Part("Shadow", ShadowSprite(), -2, transform);
            shadow.color = ShadowColor;
            shadow.transform.localPosition = new Vector3(1f, -11.5f) / PPU;
        }
        Rarity rarity = pickup.item.Rarity;
        if (rarity >= Rarity.Rare)
        {
            rays = Part("Rays", RaysOf(rarity), -1, transform);
            rays.transform.localPosition = Vector3.down * 8f / PPU;
            rays.enabled = false;
        }
    }

    /// <summary>The item has landed after dropping: the light shoots up.</summary>
    public void Reveal() => lightAge = 0f;

    void LateUpdate()
    {
        if (rays == null) return;

        rays.enabled = pickup.Landed;
        if (lightAge < 0f || lightAge >= RiseTime)
        {
            rays.transform.localScale = Vector3.one;
            rays.color = new Color(1f, 1f, 1f, 0.85f + 0.15f * Mathf.Sin(Time.time * 2.4f + transform.position.x));
            return;
        }
        lightAge += Time.deltaTime;
        float t = Mathf.Clamp01(lightAge / RiseTime), left = 1f - t;
        rays.transform.localScale = new Vector3(1f + 0.8f * left, 1f - left * left + 0.35f * Mathf.Sin(t * Mathf.PI), 1f); // a little too high, then back
        rays.color = Color.white;
    }

    // ------------------------------------------------------------ parts, drawn here

    static Material unlit;
    static Sprite shadowSprite, rareRays, uniqueRays;

    public static SpriteRenderer Part(string name, Sprite sprite, int order, Transform parent)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.sprite = sprite;
        r.sortingLayerName = "Players";
        r.sortingOrder = order;
        if (unlit == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"); // readable in the dark too
            if (shader != null) unlit = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        if (unlit != null) r.sharedMaterial = unlit;
        return r;
    }

    static Sprite ShadowSprite() => shadowSprite != null ? shadowSprite : shadowSprite = Draw(26, 7, Vector2.one / 2f, 0, (x, y) => InOval(x, y, 13f, 3.5f, 13f, 3.5f) ? Color.white : Color.clear);

    static bool InOval(int x, int y, float cx, float cy, float rx, float ry)
    {
        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    // Each ray: its left edge from the middle, how wide, and how high (1 = the whole picture), all in game pixels.
    static readonly (int x, int wide, float high)[] Rare = { (-7, 1, 0.62f), (-3, 2, 0.86f), (0, 3, 1f), (4, 2, 0.8f), (8, 1, 0.55f) };
    static readonly (int x, int wide, float high)[] Unique = { (-13, 1, 0.45f), (-9, 2, 0.7f), (-5, 2, 0.86f), (-1, 4, 1f), (4, 3, 0.92f), (8, 2, 0.72f), (12, 1, 0.5f) };

    static Sprite RaysOf(Rarity rarity) => rarity == Rarity.Unique
        ? uniqueRays != null ? uniqueRays : uniqueRays = DrawRays(Unique, 165, 26, 9, RarityLook.Bright(rarity), true)
        : rareRays != null ? rareRays : rareRays = DrawRays(Rare, 105, 18, 6, RarityLook.Bright(rarity), false);

    static Sprite DrawRays((int x, int wide, float high)[] rays, int high, int glowX, int glowY, Color color, bool hotCore)
    {
        int middle = glowX, foot = glowY; // the glow on the floor sits around the foot of the rays
        return Draw(glowX * 2, foot + high, new Vector2(0.5f, foot / (float)(foot + high)), 0, (x, y) =>
        {
            Color c = color;
            c.a = InOval(x, y, middle, foot, glowX * 0.62f, glowY * 0.62f) ? 0.5f : InOval(x, y, middle, foot, glowX, glowY) ? 0.24f : 0f;
            foreach (var ray in rays)
            {
                if (y < foot || x < middle + ray.x || x >= middle + ray.x + ray.wide) continue;
                float up = Mathf.Floor((y - foot) / 2f) * 2f / (high * ray.high);
                if (up >= 1f) continue;
                float strong = 0.85f * Mathf.Pow(1f - up, 1.4f);
                if (hotCore && ray.wide == 4) { c = Hot; strong = Mathf.Min(1f, strong + 0.15f); }
                c.a = Mathf.Max(c.a * (1f - strong), 0f) + strong;
            }
            return c;
        });
    }

    public static Sprite Draw(int w, int h, Vector2 pivot, int border, System.Func<int, int, Color> pixel)
    {
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) texture.SetPixel(x, y, pixel(x, y));
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, PPU, 0, SpriteMeshType.FullRect, Vector4.one * border);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
