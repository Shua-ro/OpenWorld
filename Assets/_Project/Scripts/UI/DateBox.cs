using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The small box under the minimap: weekday, date and time, with a sun or a moon. In zones without a map it stands in the corner itself.
/// It only shows what <see cref="DayClock"/> says, in steps of ten minutes. <see cref="MinimapUI"/> makes it, beside the map, so it comes and goes with the HUD.
/// </summary>
public class DateBox : MonoBehaviour
{
    const float Wide = 91f, High = 31f, Left = 23f, Under = 1f, Inset = 2f; // canvas pixels
    static readonly Color32 Edge = new(52, 50, 62, 255), Cream = new(252, 242, 230, 255), Dark = new(38, 34, 46, 255), Gold = new(255, 206, 92, 255), Pale = new(170, 196, 240, 255);
    static readonly string[] Sun = { "....#....", ".#.....#.", "...###...", "..#####..", "#.#####.#", "..#####..", "...###...", ".#.....#.", "....#...." };
    static readonly string[] Moon = { "...###...", ".###.....", ".##......", "###......", "###......", "###.....#", ".###...##", ".#######.", "...###..." };

    RectTransform box, map;
    Image picture;
    Sprite sun, moon;
    TMP_Text date, hour;
    int shown = -1;

    /// <summary>The box, or null before the UI is there.</summary>
    public static RectTransform Box { get; private set; }

    public static void Make(RectTransform map)
    {
        var box = NewRect("Date", map.parent);
        box.SetSiblingIndex(map.GetSiblingIndex() + 1); // windows lie over it
        var it = box.gameObject.AddComponent<DateBox>();
        it.map = map;
        Box = it.box = box;
        it.Build();
    }

    void Build()
    {
        box.sizeDelta = new Vector2(Wide, High);
        var panel = box.gameObject.AddComponent<Image>();
        panel.sprite = Panel();
        panel.type = Image.Type.Sliced;
        panel.raycastTarget = false;
        sun = Picture(Sun, Gold);
        moon = Picture(Moon, Pale);
        var rect = NewRect("Sky", box);
        rect.sizeDelta = new Vector2(9f, 9f);
        rect.anchoredPosition = new Vector2(7f, -11f);
        picture = rect.gameObject.AddComponent<Image>();
        picture.raycastTarget = false;
        var font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name == "monogram (Pixel)"); // it comes with the UI scene
        date = Text("Day", font, Cream, 1f);
        hour = Text("Hour", font, Gold, 13f);
        LateUpdate();
    }

    void LateUpdate()
    {
        // Pivot and anchors of the map don't matter this way.
        Rect r = map.rect;
        bool under = map.gameObject.activeSelf;
        box.localPosition = map.localPosition + new Vector3(r.xMax - Inset - Wide, under ? r.yMin - Under : r.yMax - Inset);

        int ten = (int)(DayClock.Minute / 10f), now = DayClock.Today.Index * 144 + ten;
        picture.sprite = DayClock.Dark > 0.5f ? moon : sun;
        if (now == shown) return;
        shown = now;
        date.text = DayClock.Today.Shown;
        hour.text = Clock(ten * 10);
    }

    /// <summary>"6:10 AM".</summary>
    public static string Clock(int minutes)
    {
        int h = minutes / 60;
        return $"{(h + 11) % 12 + 1}:{minutes % 60:00} {(h < 12 ? "AM" : "PM")}";
    }

    TMP_Text Text(string name, TMP_FontAsset font, Color colour, float down)
    {
        var r = NewRect(name, box);
        r.sizeDelta = new Vector2(Wide - Left, 16f);
        r.anchoredPosition = new Vector2(Left, -down);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = 16f;
        t.color = colour;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        return r;
    }

    static Sprite Panel() => Draw(7, 7, (x, y) => Mathf.Min(x, y, 6 - x, 6 - y) switch { 0 => Edge, 1 => Cream, _ => Dark }, 3f);

    static Sprite Picture(string[] rows, Color32 colour) => Draw(9, 9, (x, y) => rows[8 - y][x] == '#' ? colour : new Color32(0, 0, 0, 0), 0f);

    static Sprite Draw(int w, int h, Func<int, int, Color32> at, float border)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, at(x, y));
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }
}
