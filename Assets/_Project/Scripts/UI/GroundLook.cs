using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// How an item on the ground is shown: its name in the colour of its rarity, how many, a shadow, and light rays for Rare and
/// Unique. Every ItemPickup makes its own; nothing to set up. It stays put while the item bobs.
/// Plain things show their name only near the hero. Names never cover each other: the rarer, then the nearer one stays.
/// </summary>
public class GroundLook : MonoBehaviour
{
    const float Near = 5.5f;
    const int PPU = 32;
    const float PlateHeight = 13f / PPU, KeySize = 9f / PPU, KeySpace = 13f / PPU, Side = 5f / PPU;
    const float RiseTime = 0.35f;
    static readonly Color32 PlateColor = new(28, 30, 38, 235), KeyColor = new(245, 236, 226, 255), KeyInk = new(38, 40, 52, 255);
    static readonly Color32 ShadowColor = new(16, 10, 24, 95), Hot = new(255, 205, 175, 255);

    static readonly List<GroundLook> all = new();
    static int placedFrame = -1;

    ItemPickup pickup;
    GameObject label;
    SpriteRenderer plate, frame, key, rays;
    TextMeshPro words, keyWords;
    float below, width, lightAge = -1f;
    string shown;
    bool withKey, needsUpdate = true;
    int keyVersion;  // of the player's keys
    float keyWide = KeySize;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { all.Clear(); placedFrame = -1; plateSprite = frameSprite = shadowSprite = rareRays = uniqueRays = null; unlit = null; font = null; }

    public static GroundLook For(ItemPickup pickup)
    {
        var look = new GameObject("GroundLook").AddComponent<GroundLook>();
        look.transform.position = pickup.Home;
        look.pickup = pickup;
        look.Build();
        return look;
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Build()
    {
        var picture = pickup.GetComponentInChildren<SpriteRenderer>();
        bool big = picture != null && picture.sprite != null && picture.sprite.bounds.size.y > 0.8f; // swords, potions
        below = big ? 23.5f / PPU : 16.5f / PPU;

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

        label = new GameObject("Label");
        label.transform.SetParent(transform, false);
        plate = Part("Plate", PlateSprite(), 203, label.transform);
        plate.color = PlateColor;
        plate.drawMode = SpriteDrawMode.Sliced;
        frame = Part("Frame", FrameSprite(), 204, label.transform);
        frame.color = RarityLook.OnGround(rarity);
        frame.drawMode = SpriteDrawMode.Sliced;
        frame.enabled = rarity != Rarity.Common;
        key = Part("Key", PlateSprite(), 204, label.transform);
        key.color = KeyColor;
        key.drawMode = SpriteDrawMode.Sliced;
        key.size = Vector2.one * KeySize;
        words = Words("Text", RarityLook.OnGround(rarity));
        keyWords = Words("KeyText", KeyInk);
        label.SetActive(false);
    }

    /// <summary>Is this point on its name?</summary>
    public bool IsUnder(Vector2 point) => label != null && label.activeSelf
        && Mathf.Abs(point.x - label.transform.position.x) < width / 2f && Mathf.Abs(point.y - label.transform.position.y) < PlateHeight / 2f;

    /// <summary>The item has landed after dropping: the light shoots up.</summary>
    public void Reveal() => lightAge = 0f;

    void LateUpdate()
    {
        if (placedFrame != Time.frameCount) { placedFrame = Time.frameCount; PlaceLabels(); }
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

    // ------------------------------------------------------------ the names

    static readonly List<GroundLook> wanted = new();
    static readonly List<Rect> placed = new();

    static void PlaceLabels()
    {
        Vector2 hero = Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;
        bool none = Player.Instance == null || GamePause.IsPaused || RespawnManager.IsDying;
        ItemPickup withF = PlayerInteractor.KeyTarget;
        wanted.Clear();
        placed.Clear();
        foreach (var look in all)
        {
            var p = look.pickup;
            bool show = !none && p != null && p.Landed && !p.IsTaken
                && (p.item.Rarity > Rarity.Common || IsPrecious(p.item) || ((Vector2)p.Home - hero).sqrMagnitude < Near * Near);
            if (show) wanted.Add(look);
            else look.label.SetActive(false);
        }
        wanted.Sort((a, b) =>
        {
            int order = (b.pickup == withF).CompareTo(a.pickup == withF);
            if (order == 0) order = b.pickup.item.Rarity.CompareTo(a.pickup.item.Rarity);
            if (order == 0) order = IsPrecious(b.pickup.item).CompareTo(IsPrecious(a.pickup.item));
            return order != 0 ? order : ((Vector2)a.pickup.Home - hero).sqrMagnitude.CompareTo(((Vector2)b.pickup.Home - hero).sqrMagnitude);
        });
        foreach (var look in wanted)
        {
            Rect rect = look.Write(look.pickup == withF);
            bool free = true;
            foreach (var other in placed) if (other.Overlaps(rect)) { free = false; break; }
            look.label.SetActive(free);
            if (free) placed.Add(rect);
        }
    }

    /// <summary>Mana stones of grade D and better: named from any distance, like coloured gear.</summary>
    static bool IsPrecious(Item item) => ManaStones.GradeOf(item) >= Grade.D;

    // Sets the words and returns where the plate is.
    Rect Write(bool f)
    {
        string text = pickup.count > 1 ? $"{pickup.item.Label} x{pickup.count}" : pickup.item.Label;
        if (text != shown || f != withKey || needsUpdate || keyVersion != KeyBinds.Version)
        {
            keyVersion = KeyBinds.Version;
            keyWords.text = GameInput.ShortName(GameSettings.MouseMode ? GameKey.Walk : GameKey.Use);
            keyWide = Mathf.Max(KeySize, Mathf.Ceil((keyWords.GetPreferredValues(keyWords.text).x + 4f / PPU) * PPU / 2f) * 2f / PPU);
            key.size = new Vector2(keyWide, KeySize);
            shown = text;
            withKey = f;
            needsUpdate = false;
            words.text = text;
            float space = f ? KeySpace + keyWide - KeySize : 0f, wide = words.GetPreferredValues(text).x;
            width = Mathf.Ceil((wide + 2f * Side + space) * PPU / 2f) * 2f / PPU;
            plate.size = frame.size = new Vector2(width, PlateHeight);
            words.transform.localPosition = new Vector3(space / 2f, 0f);
            key.enabled = keyWords.enabled = f;
            key.transform.localPosition = keyWords.transform.localPosition = new Vector3(-width / 2f + 2f / PPU + keyWide / 2f, 0f);
        }
        // Under the item; above it when the hero stands on it. On whole pixels.
        Vector3 at = pickup.Home + (f ? Vector3.up : Vector3.down * below);
        at.x = Mathf.Round(at.x * PPU) / PPU;
        at.y = (Mathf.Round(at.y * PPU) + 0.5f) / PPU;
        label.transform.position = at;
        return new Rect(at.x - width / 2f, at.y - PlateHeight / 2f, width, PlateHeight);
    }

    // ------------------------------------------------------------ parts, drawn here

    static TMP_FontAsset font;
    static Material unlit;
    static Sprite plateSprite, frameSprite, shadowSprite, rareRays, uniqueRays;

    static SpriteRenderer Part(string name, Sprite sprite, int order, Transform parent)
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

    TextMeshPro Words(string name, Color color)
    {
        if (font == null) font = Resources.Load<FloatingText>("FloatingText").text.font;
        var go = new GameObject(name);
        go.transform.SetParent(label.transform, false);
        var text = go.AddComponent<TextMeshPro>();
        text.font = font;
        text.fontSize = 5f; // the font's own pixels
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(8f, 0.5625f);
        text.color = color;
        text.sortingLayerID = SortingLayer.NameToID("Players");
        text.sortingOrder = 205;
        return text;
    }

    static Sprite PlateSprite() => plateSprite != null ? plateSprite : plateSprite = Draw(3, 3, Vector2.one / 2f, 1, (x, y) => Color.white);
    static Sprite FrameSprite() => frameSprite != null ? frameSprite : frameSprite = Draw(3, 3, Vector2.one / 2f, 1, (x, y) => x == 1 && y == 1 ? Color.clear : Color.white);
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

    static Sprite Draw(int w, int h, Vector2 pivot, int border, System.Func<int, int, Color> pixel)
    {
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) texture.SetPixel(x, y, pixel(x, y));
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, PPU, 0, SpriteMeshType.FullRect, Vector4.one * border);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
