using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The small glint over the title of a new quest: a slanted band of light runs over the letters once, then two pixel sparkles flash at its end.
/// The band is a lighter copy of the title seen through narrow windows, one for every few rows, so everything moves in whole pixels.
/// <see cref="QuestTracker"/> makes it, steps it and takes it away.
/// </summary>
public class QuestGlint : MonoBehaviour
{
    const float SweepTime = 0.7f, Frame = 0.07f;          // seconds
    const float SecondAfter = 0.12f;                      // the second sparkle follows the first
    const int RowHigh = 3, Lean = 2, Wide = 14, Core = 6; // canvas pixels: rows of the band, its slant, its width, its brightest part
    static readonly int[] Arms = { 0, 1, 2, 1, 0 };       // how far a sparkle reaches, frame by frame

    RectTransform[] windows, copies;
    float from, to, age;
    int rows;
    Sparkle first, second;

    class Sparkle
    {
        public Image flat, upright, middle;

        public void Show(int frame)
        {
            bool on = frame >= 0 && frame < Arms.Length;
            flat.enabled = upright.enabled = middle.enabled = on;
            if (!on) return;
            float length = Arms[frame] * 2 + 1;
            flat.rectTransform.sizeDelta = new Vector2(length, 1f);
            upright.rectTransform.sizeDelta = new Vector2(1f, length);
        }
    }

    public static QuestGlint Make(RectTransform entry, TMP_Text title, Color light, Color core)
    {
        var place = title.rectTransform;
        var root = Rect("Glint", entry, place.anchorMin, place.pivot, place.anchoredPosition, place.sizeDelta);
        var g = root.gameObject.AddComponent<QuestGlint>();
        title.ForceMeshUpdate();
        var letters = title.textBounds; // from the title's top right corner
        float left = Mathf.Floor(place.sizeDelta.x + letters.min.x), right = Mathf.Ceil(place.sizeDelta.x + letters.max.x);
        float high = place.sizeDelta.y;
        g.rows = Mathf.CeilToInt(high / RowHigh);
        g.from = left - Wide - (g.rows - 1) * Lean;
        g.to = right;
        g.windows = new RectTransform[g.rows * 2];
        g.copies = new RectTransform[g.rows * 2];
        for (int i = 0; i < g.windows.Length; i++)
        {
            bool inner = i >= g.rows; // drawn over the outer ones
            int row = i % g.rows;
            var window = Rect("Window", root, Vector2.up, Vector2.up, new Vector2(0f, -row * RowHigh), new Vector2(inner ? Core : Wide, RowHigh));
            window.gameObject.AddComponent<RectMask2D>();
            var copy = Rect("Light", window, Vector2.up, Vector2.up, Vector2.zero, place.sizeDelta);
            var text = copy.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = title.font;
            text.fontSharedMaterial = title.fontSharedMaterial;
            text.fontSize = title.fontSize;
            text.alignment = title.alignment;
            text.textWrappingMode = title.textWrappingMode;
            text.overflowMode = title.overflowMode;
            text.color = inner ? core : light;
            text.raycastTarget = false;
            text.text = title.text;
            g.windows[i] = window;
            g.copies[i] = copy;
        }
        g.first = MakeSparkle(root, new Vector2(right + 1f, -2f), light, core);
        g.second = MakeSparkle(root, new Vector2(right - 9f, -high + 1f), light, core);
        g.Step(0f);
        return g;
    }

    /// <summary>False = it is over.</summary>
    public bool Step(float dt)
    {
        age += dt;
        float x = Mathf.Lerp(from, to, age / SweepTime);
        for (int i = 0; i < windows.Length; i++)
        {
            int row = i % rows;
            float at = Mathf.Round(x) + (rows - 1 - row) * Lean + (i >= rows ? (Wide - Core) / 2 : 0);
            windows[i].anchoredPosition = new Vector2(at, -row * RowHigh);
            copies[i].anchoredPosition = new Vector2(-at, row * RowHigh); // stays where the title is
            windows[i].gameObject.SetActive(age < SweepTime);
        }
        float since = age - SweepTime * 0.85f;
        first.Show(since < 0f ? -1 : (int)(since / Frame));
        second.Show(since < SecondAfter ? -1 : (int)((since - SecondAfter) / Frame));
        return since < SecondAfter + Arms.Length * Frame;
    }

    static Sparkle MakeSparkle(RectTransform parent, Vector2 at, Color light, Color core)
    {
        Image Dot(Color color)
        {
            var r = Rect("Sparkle", parent, Vector2.up, new Vector2(0.5f, 0.5f), at + new Vector2(0.5f, -0.5f), Vector2.one); // on the pixel
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }
        return new Sparkle { flat = Dot(light), upright = Dot(light), middle = Dot(core) };
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = at;
        r.sizeDelta = size;
        return r;
    }
}
