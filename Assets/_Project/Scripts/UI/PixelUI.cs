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
