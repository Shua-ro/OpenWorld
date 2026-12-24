using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small yellow arrows that show the player where to walk in a story scene. Over a place in the picture the arrow bobs and points down
/// at it; a place outside the picture has its arrow at the edge, pointing the way. They only show while he can walk.
/// Drawn here, in the yellow of the minimap. <see cref="AshfordScene"/> uses it for the well, the bakery and the crooked lamp.
/// </summary>
[DefaultExecutionOrder(1000)] // after the camera
public class SpotMarkers : MonoBehaviour
{
    static readonly Color32 Yellow = new Color32(255, 216, 61, 255), Bright = new Color32(255, 240, 160, 255), Ink = new Color32(26, 20, 32, 255);
    const float Edge = 16f, FadeTime = 0.3f; // canvas pixels from the edge of the picture

    // Down, and down to the left. The other six are these two, turned. # rim, o yellow, - light
    static readonly string[] Straight =
    {
        ".#############.",
        "#------------o#",
        ".#-oooooooooo#.",
        "..#-oooooooo#..",
        "...#-oooooo#...",
        "....#-oooo#....",
        ".....#-oo#.....",
        "......#o#......",
        ".......#.......",
    }, Slanted =
    {
        ".#..........",
        "#-#.........",
        "#-o#........",
        "#-oo#.......",
        "#-ooo#......",
        "#-oooo#.....",
        "#-ooooo#....",
        "#-oooooo#...",
        "#-ooooooo#..",
        "#-oooooooo#.",
        "#-ooooooooo#",
        ".##########.",
    };

    Func<int, Vector2?> place; // where number i is, or nothing when it is done
    Image[] arrows;
    float[] shown;
    Sprite straight, slanted;
    CanvasScaler scaler;

    public static SpotMarkers Open(int count, Func<int, Vector2?> place)
    {
        var canvas = new GameObject("SpotMarkers").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30; // under every window
        var m = canvas.gameObject.AddComponent<SpotMarkers>();
        m.scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        m.place = place;
        m.straight = Draw(Straight);
        m.slanted = Draw(Slanted);
        m.arrows = new Image[count];
        m.shown = new float[count];
        for (int i = 0; i < count; i++)
        {
            var a = m.arrows[i] = new GameObject("Arrow", typeof(Image)).GetComponent<Image>();
            a.raycastTarget = false;
            a.rectTransform.SetParent(canvas.transform, false);
            a.rectTransform.anchorMin = a.rectTransform.anchorMax = Vector2.zero;
            a.enabled = false;
        }
        return m;
    }

    void LateUpdate()
    {
        var lens = Camera.main;
        if (lens == null) return;
        float scale = scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        Vector2 size = new Vector2(Screen.width, Screen.height) / scale;
        bool walks = StoryScene.Stroll > 0f && !GamePause.IsPaused;
        for (int i = 0; i < arrows.Length; i++)
        {
            Vector2? there = place(i);
            shown[i] = Mathf.MoveTowards(shown[i], walks && there != null ? 1f : 0f, Time.unscaledDeltaTime / FadeTime);
            var a = arrows[i];
            a.enabled = shown[i] > 0f;
            if (!a.enabled) continue;
            a.color = new Color(1f, 1f, 1f, shown[i]);
            if (there == null) continue; // fades where it was

            Vector2 at = (Vector2)lens.WorldToScreenPoint(there.Value) / scale;
            var inside = new Vector2(Mathf.Clamp(at.x, Edge, size.x - Edge), Mathf.Clamp(at.y, Edge, size.y - Edge));
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 5f) * 1.5f);
            int turn = 0; // eighths, from down, against the clock
            if (at != inside)
            {
                Vector2 way = at - size / 2f;
                turn = (Mathf.RoundToInt((Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 90f) / 45f) + 8) % 8;
            }
            bool slant = turn % 2 == 1;
            a.sprite = slant ? slanted : straight;
            a.SetNativeSize();
            // "Down to the left" is seven eighths.
            float degrees = slant ? (turn + 1) % 8 * 45f : turn * 45f;
            a.rectTransform.localEulerAngles = new Vector3(0f, 0f, degrees);
            float angle = (turn * 45f - 90f) * Mathf.Deg2Rad;
            Vector2 p = inside + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * bob;
            a.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)) + (slant ? Vector2.one * 0.5f : turn % 4 == 0 ? new Vector2(0.5f, 0f) : new Vector2(0f, 0.5f));
        }
    }

    static Sprite Draw(string[] rows)
    {
        int w = rows[0].Length, h = rows.Length;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                t.SetPixel(x, h - 1 - y, rows[y][x] switch { '#' => Ink, 'o' => Yellow, '-' => Bright, _ => new Color32(0, 0, 0, 0) });
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    void OnDestroy()
    {
        foreach (var s in new[] { straight, slanted })
            if (s != null) { Destroy(s.texture); Destroy(s); }
    }
}
