using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Small parts for boxes that build themselves in code. Places are from the parent's top left, y going down.</summary>
public static class PixelUI
{
    static readonly string[] HeartRows = { "011000110", "111101111", "111111111", "111111111", "011111110", "001111100", "000111000", "000010000" };
    static Sprite full, empty;
    static TMP_FontAsset font;

    public static TMP_FontAsset Font => font != null ? font : font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name.StartsWith("monogram"));

    /// <summary>9 x 8. Affinity everywhere: full = he has it or it counts.</summary>
    public static Sprite Heart(bool on)
    {
        ref Sprite sprite = ref on ? ref full : ref empty;
        if (sprite != null) return sprite;
        var t = new Texture2D(9, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
        bool Is(int x, int y) => x >= 0 && x < 9 && y >= 0 && y < 8 && HeartRows[y][x] == '1';
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 9; x++)
            {
                bool rim = !(Is(x - 1, y) && Is(x + 1, y) && Is(x, y - 1) && Is(x, y + 1));
                Color32 c = on ? rim ? new Color32(150, 60, 92, 255) : GainBox.Rose : rim ? new Color32(110, 92, 86, 255) : new Color32(178, 158, 142, 255);
                if (on && x == 2 && y == 2) c = new Color32(255, 214, 222, 255);
                t.SetPixel(x, 7 - y, Is(x, y) ? c : new Color32(0, 0, 0, 0));
            }
        t.Apply();
        sprite = Sprite.Create(t, new Rect(0, 0, 9, 8), new Vector2(0.5f, 0.5f), 1f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    static Sprite darkFrame, paperFrame, buttonFrame;

    /// <summary>
    /// The one frame (Art/UI/Box), drawn here for the boxes scripts make: 7 x 7, border 3, sliced. Near-black outline with the corner dots off,
    /// one line inside it, flat middle. Dark over the game, paper where something is read.
    /// </summary>
    public static Sprite Frame(bool dark) => dark
        ? Made(ref darkFrame, new Color32(112, 96, 84, 255), new Color32(38, 36, 46, 255))
        : Made(ref paperFrame, new Color32(150, 122, 102, 255), new Color32(220, 206, 190, 255));

    /// <summary>The frame of buttons, closed tabs and rows not chosen, on paper.</summary>
    public static Sprite ButtonFrame => Made(ref buttonFrame, new Color32(150, 122, 102, 255), new Color32(188, 170, 150, 255));

    static Sprite Made(ref Sprite sprite, Color32 line, Color32 middle)
    {
        if (sprite != null) return sprite;
        var outline = new Color32(24, 20, 26, 255);
        var t = new Texture2D(7, 7, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
            {
                int ring = Mathf.Min(x, y, 6 - x, 6 - y);
                bool corner = (x == 0 || x == 6) && (y == 0 || y == 6), inside = Mathf.Abs(x - 3) + Mathf.Abs(y - 3) <= 1;
                t.SetPixel(x, y, corner ? new Color32(0, 0, 0, 0) : ring == 0 ? outline : inside ? middle : line);
            }
        t.Apply();
        sprite = Sprite.Create(t, new Rect(0, 0, 7, 7), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(3f, 3f, 3f, 3f));
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    /// <summary>Makes an image a frame. Its canvas must have the usual 100 reference pixels per unit.</summary>
    public static void Framed(Image image, Sprite frame = null)
    {
        image.sprite = frame != null ? frame : Frame(true);
        image.type = Image.Type.Sliced;
        image.color = Color.white;
    }

    /// <summary>A box with a frame; the dark one unless another is given.</summary>
    public static RectTransform Window(string name, Transform parent, float x, float y, float wide, float high, Sprite frame = null)
    {
        var image = Picture(name, parent, x, y, wide, high, null);
        Framed(image, frame);
        return image.rectTransform;
    }

    public static void Place(RectTransform r, float x, float y, float wide, float high)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(wide, high);
    }

    public static RectTransform Box(string name, Transform parent, float x, float y, float wide, float high, Color color)
    {
        var image = Picture(name, parent, x, y, wide, high, null);
        image.color = color;
        return image.rectTransform;
    }

    public static Image Picture(string name, Transform parent, float x, float y, float wide, float high, Sprite sprite)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.raycastTarget = false;
        Place(image.rectTransform, x, y, wide, high);
        return image;
    }

    public static TMP_Text Text(Transform parent, string words, float x, float y, float wide, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (Font != null) t.font = Font;
        t.fontSize = 16f;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.text = words;
        Place(t.rectTransform, x, y, wide, 14f);
        return t;
    }
}
