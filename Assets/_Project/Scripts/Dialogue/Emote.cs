using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A small speech bubble with a symbol over somebody's head: question, surprise, glare, sweat, dots, annoyed, happy, heart, sleep.
/// In a talk file: <c>@emote sweat</c> under a line. In a scene script: <c>Emote.Show(elda.transform, "glare")</c>. Sparingly.
/// Pictures: Resources/Emotes, a row of 24x24 cells: two for coming in, then the loop. Drawn by Tools/Redesign/Emotes/build.py.
/// </summary>
public class Emote : MonoBehaviour
{
    const int Cell = 24, PixelsPerUnit = 32;
    const float ComesIn = 0.06f, Stays = 2.2f, UsualStep = 0.2f;
    const float Gap = -2f / PixelsPerUnit; // the two lowest rows of a cell are empty: the tip ends right over the hair

    struct Pace
    {
        public float step;   // seconds for one picture
        public int from;     // the loop goes back to this picture, those before are shown once
        public float still;  // above 0: after so many seconds it stands still
        public float stays;  // 0 = as long as usual
    }

    static readonly Dictionary<string, Pace> Paces = new()
    {
        { "question", new Pace { step = 0.35f } }, { "surprise", new Pace { step = 0.12f } }, { "sweat", new Pace { step = 0.22f } },
        { "glare", new Pace { step = 0.11f, from = 2, still = 1.1f, stays = 3.2f } }, // the eyes open, tremble, then only stare
        { "dots", new Pace { step = 0.35f } }, { "annoyed", new Pace { step = 0.3f } }, { "happy", new Pace { step = 0.22f } },
        { "heart", new Pace { step = 0.16f } }, { "sleep", new Pace { step = 0.45f } },
    };

    /// <summary>Shown in place of the hero, as when he lies on the ground in the clearing. Counts only while it can be seen.</summary>
    public static SpriteRenderer StandIn { private get; set; }

    static readonly Dictionary<string, Sprite[]> pictures = new();
    static readonly Dictionary<Sprite, float> tops = new();
    static readonly List<Emote> open = new();
    static Material look;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { pictures.Clear(); tops.Clear(); open.Clear(); StandIn = null; look = null; }

    public static bool Exists(string name) => Resources.Load<Texture2D>("Emotes/" + name) != null;

    static Sprite[] Pictures(string name)
    {
        if (pictures.TryGetValue(name, out var found)) return found;
        var row = Resources.Load<Texture2D>("Emotes/" + name);
        if (row == null) { Debug.LogError($"[Emote] There is no bubble \"{name}\" in Resources/Emotes."); return null; }
        found = Enumerable.Range(0, row.width / Cell)
            .Select(i => Sprite.Create(row, new Rect(i * Cell, 0, Cell, Cell), new Vector2(0.5f, 0f), PixelsPerUnit, 0, SpriteMeshType.FullRect)).ToArray();
        return pictures[name] = found;
    }

    // ------------------------------------------------------------ showing one

    /// <summary>Over this figure. A bubble it already has is replaced.</summary>
    public static void Show(Transform figure, string name)
    {
        var body = figure == null ? null : figure.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(Seen);
        if (body != null) Show(body, name);
    }

    /// <summary>Over somebody from People.txt who stands in this zone. Nobody to be seen: nothing happens.</summary>
    public static void Show(Person who, string name)
    {
        var body = Find(who);
        if (body != null) Show(body, name);
    }

    static void Show(SpriteRenderer body, string name)
    {
        var frames = Pictures(name);
        if (frames == null) return;
        foreach (var old in open.Where(e => e.body == body).ToArray()) old.Close();
        var bubble = new GameObject("Emote " + name).AddComponent<Emote>();
        bubble.Begin(body, frames, Paces.TryGetValue(name, out var pace) ? pace : new Pace { step = UsualStep });
    }

    static bool Seen(SpriteRenderer r) => r != null && r.enabled && r.gameObject.activeInHierarchy && r.sprite != null && r.color.a > 0.1f;

    /// <summary>The picture of somebody in the world, or null. By the names of the pictures: "Elda_Walk_05" is Elda.</summary>
    public static SpriteRenderer Find(Person who)
    {
        if (who == null) return null;
        var hero = Player.Instance;
        if (who.IsHero) return Seen(StandIn) ? StandIn : hero == null ? null : hero.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(Seen);
        string named = (string.IsNullOrEmpty(who.faces) ? who.id : who.faces) + "_";
        Vector2 here = hero != null ? hero.transform.position : Vector2.zero;
        return FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .Where(r => Seen(r) && r.sprite.name.StartsWith(named) && !r.sprite.name.Contains("_Rim"))
            .OrderByDescending(r => r.GetComponent<NpcSprite>() != null).ThenBy(r => ((Vector2)r.transform.position - here).sqrMagnitude).FirstOrDefault();
    }

    // ------------------------------------------------------------ one bubble

    SpriteRenderer body, picture;
    Sprite[] frames;
    Pace pace;
    Vector2 head;   // from where he stands. Measured once, so the bubble does not shake with his breathing
    float age;

    void Begin(SpriteRenderer over, Sprite[] with, Pace at)
    {
        (body, frames, pace) = (over, with, at);
        open.Add(this);
        picture = gameObject.AddComponent<SpriteRenderer>();
        if (look == null) look = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
        picture.sharedMaterial = look; // as bright at night as by day
        picture.sortingLayerName = "2ndLayer"; // over everything in the world
        picture.sortingOrder = 1000;
        picture.color = new Color(0.9f, 0.9f, 0.9f); // full white would glow at night
        float top = TopOf(body.sprite) * Mathf.Abs(body.transform.lossyScale.y);
        head = new Vector2(body.bounds.center.x - body.transform.position.x, top + Gap);
        Draw();
    }

    // Where the hair ends, from the pivot: most of a cell above it is empty. The pictures can't be read directly, so it goes through the graphics card.
    static float TopOf(Sprite sprite)
    {
        if (tops.TryGetValue(sprite, out float top)) return top;
        Rect r = sprite.textureRect;
        int wide = (int)r.width, high = (int)r.height;
        var sheet = sprite.texture;
        var copy = RenderTexture.GetTemporary(wide, high, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(sheet, copy, new Vector2(r.width / sheet.width, r.height / sheet.height), new Vector2(r.x / sheet.width, r.y / sheet.height));
        var before = RenderTexture.active;
        RenderTexture.active = copy;
        var read = new Texture2D(wide, high, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(copy);
        var pixels = read.GetPixels32();
        Destroy(read);
        int last = System.Array.FindLastIndex(pixels, p => p.a > 128); // the rows go from the bottom up
        float row = last < 0 ? high : last / wide + 1;
        return tops[sprite] = (sprite.textureRectOffset.y + row - sprite.pivot.y) / sprite.pixelsPerUnit;
    }

    void LateUpdate()
    {
        age += Time.unscaledDeltaTime; // talks stop the game
        if (!Seen(body)) Close(); else Draw();
    }

    void OnDestroy() => open.Remove(this);

    void Close()
    {
        open.Remove(this);
        Destroy(gameObject);
    }

    void Draw()
    {
        float stays = pace.stays > 0f ? pace.stays : Stays, t = age - 2f * ComesIn;
        if (t >= stays + ComesIn) { Close(); return; }
        picture.sprite = t < 0f ? frames[age < ComesIn ? 0 : 1] : t >= stays ? frames[1] : frames[2 + Loop(t)];
        Vector3 at = body.transform.position + (Vector3)head;
        var lens = Camera.main;
        if (lens != null) at.y = Mathf.Min(at.y, lens.transform.position.y + lens.orthographicSize - (float)Cell / PixelsPerUnit); // he may stand at the edge of the picture
        transform.position = at;
    }

    int Loop(float t)
    {
        int count = frames.Length - 2, i = (int)(t / pace.step);
        if (i < count) return i;
        return pace.still > 0f && t >= pace.still ? pace.from : pace.from + (i - pace.from) % (count - pace.from);
    }
}
