using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The yellow arrows that show the player where his quests want him. Over a place in the picture the arrow bobs and points down
/// at it; a place outside the picture has its arrow at the edge, pointing the way. They only show while he can walk.
/// Drawn here, in the yellow of the minimap. <see cref="Quests"/> says where to; this is the only thing that draws such arrows.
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

    class Arrow
    {
        public Image image;
        public Vector2 place;
        public float shown;
        public bool wanted;
    }

    readonly Dictionary<string, Arrow> arrows = new Dictionary<string, Arrow>(); // one for each target, however many quests want it
    readonly List<string> gone = new List<string>();
    Sprite straight, slanted;
    CanvasScaler scaler;

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30; // under every window
        scaler = gameObject.AddComponent<CanvasScaler>();
        straight = Draw(Straight);
        slanted = Draw(Slanted);
    }

    void LateUpdate()
    {
        foreach (var a in arrows.Values) a.wanted = false;
        var followed = Quests.Followed;
        if (QuestTracker.PlayerIsFree)
            foreach (var now in Quests.Active.Where(p => followed == null || p == followed))
                foreach (var goal in now.Step.goals)
                    if (!StoryFlags.Has(goal.flag) && Quests.PlaceOf(goal) is Vector2 there) Want(goal.scene + "/" + goal.target, there);
        if (arrows.Count == 0) return;

        var lens = Camera.main;
        if (lens == null) return;
        float scale = scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        Vector2 size = new Vector2(Screen.width, Screen.height) / scale;
        foreach (var (key, a) in arrows)
        {
            a.shown = Zones.Travelling ? 0f : Mathf.MoveTowards(a.shown, a.wanted ? 1f : 0f, Time.unscaledDeltaTime / FadeTime);
            if (a.shown > 0f) Put(a, lens, scale, size);
            else if (!a.wanted) gone.Add(key);
        }
        foreach (var key in gone)
        {
            Destroy(arrows[key].image.gameObject);
            arrows.Remove(key);
        }
        gone.Clear();
    }

    void Want(string key, Vector2 place)
    {
        if (!arrows.TryGetValue(key, out var a))
        {
            a = arrows[key] = new Arrow { image = new GameObject("Arrow", typeof(Image)).GetComponent<Image>() };
            a.image.raycastTarget = false;
            a.image.color = Color.clear;
            a.image.rectTransform.SetParent(transform, false);
            a.image.rectTransform.anchorMin = a.image.rectTransform.anchorMax = Vector2.zero;
        }
        a.wanted = true;
        a.place = place;
    }

    void Put(Arrow a, Camera lens, float scale, Vector2 size)
    {
        a.image.color = new Color(1f, 1f, 1f, a.shown);
        Vector2 at = (Vector2)lens.WorldToScreenPoint(a.place) / scale;
        var inside = new Vector2(Mathf.Clamp(at.x, Edge, size.x - Edge), Mathf.Clamp(at.y, Edge, size.y - Edge));
        float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 5f) * 1.5f);
        int turn = 0; // eighths, from down, against the clock
        FindCovers(scale, size);
        bool behind = at == inside && solid.Exists(c => c.Contains(at)); // in the picture, but the HUD is in front of it
        if (at != inside || behind)
        {
            inside = Clear(inside, size);
            Vector2 way = behind ? at - inside : at - size / 2f;
            turn = (Mathf.RoundToInt((Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 90f) / 45f) + 8) % 8;
        }
        bool slant = turn % 2 == 1;
        a.image.sprite = slant ? slanted : straight;
        a.image.SetNativeSize();
        // "Down to the left" is seven eighths.
        var r = a.image.rectTransform;
        r.localEulerAngles = new Vector3(0f, 0f, slant ? (turn + 1) % 8 * 45f : turn * 45f);
        float angle = (turn * 45f - 90f) * Mathf.Deg2Rad;
        Vector2 p = inside + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * bob;
        r.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)) + (slant ? Vector2.one * 0.5f : turn % 4 == 0 ? new Vector2(0.5f, 0f) : new Vector2(0f, 0.5f));
    }

    // ------------------------------------------------------------ not behind the HUD

    static readonly string[] Parts = { "HUD/Status", "HUD/Minimap", "Hotbar", "PotionBar", "PortalButton" }; // names from InventoryUIBuilder
    readonly List<Rect> solid = new List<Rect>();
    Rect list; // the minimap and the quests under it

    void FindCovers(float scale, Vector2 size)
    {
        solid.Clear();
        list = QuestTracker.Box;
        foreach (var hud in DialogueSystem.Instance != null ? DialogueSystem.Instance.hideWhileTalking : System.Array.Empty<CanvasGroup>())
        {
            if (hud == null || hud.alpha < 0.5f) continue;
            foreach (var name in Parts)
                if (hud.transform.Find(name) is RectTransform part && part.gameObject.activeInHierarchy) solid.Add(OnScreen(part, scale));
        }
        foreach (var c in solid)
            if (list.width > 0f && c.xMax > size.x / 2f && c.yMax > size.y / 2f) list = Rect.MinMaxRect(Mathf.Min(list.xMin, c.xMin), Mathf.Min(list.yMin, c.yMin), size.x, size.y);
    }

    static readonly Vector3[] corners = new Vector3[4];

    static Rect OnScreen(RectTransform part, float scale)
    {
        part.GetWorldCorners(corners);
        Vector2 min = corners[0] / scale, max = corners[2] / scale;
        foreach (RectTransform child in part) // the hotbar's own rect says nothing, its slots do
        {
            child.GetWorldCorners(corners);
            min = Vector2.Min(min, corners[0] / scale);
            max = Vector2.Max(max, corners[2] / scale);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // The nearest place beside whatever covers it.
    Vector2 Clear(Vector2 p, Vector2 size)
    {
        foreach (var cover in new List<Rect>(solid) { list })
        {
            const float Air = 10f;
            var c = Rect.MinMaxRect(cover.xMin - Air, cover.yMin - Air, cover.xMax + Air, cover.yMax + Air);
            if (cover.width <= 0f || !c.Contains(p)) continue;
            Vector2 best = p;
            float way = float.MaxValue;
            foreach (var q in new[] { new Vector2(c.xMin, p.y), new Vector2(c.xMax, p.y), new Vector2(p.x, c.yMin), new Vector2(p.x, c.yMax) })
            {
                if (q.x < Edge || q.x > size.x - Edge || q.y < Edge || q.y > size.y - Edge || Vector2.Distance(p, q) >= way) continue;
                way = Vector2.Distance(p, q);
                best = q;
            }
            p = best;
        }
        return p;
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
