using TMPro;
using UnityEngine;

/// <summary>
/// The golden burst when the player levels up: additive light behind the hero, a gold
/// outline, rising embers and a "LEVEL 2" callout. Never pauses or blocks anything.
/// Lives as a child of the Player (placed by Tools > OpenWorld > Build Level Up Effect).
/// To preview: press Play, select the Player, right-click its Experience component > Test: Level Up.
/// </summary>
public class LevelUpEffect : MonoBehaviour
{
    [Header("Sheets: 4x4 frames")]
    public Texture2D lightSheet;
    public Texture2D emberSheet;

    [Header("Set by the builder")]
    public SpriteRenderer lightRenderer;   // on the ground, under characters
    public Transform body;                 // outline, flash and embers: joins the hero's Sorting Group
    public SpriteRenderer embers;          // over the hero
    public SpriteRenderer flash;           // hero silhouette, over the hero
    public SpriteRenderer[] outline;       // hero silhouette nudged 1px each way, behind the hero
    public Transform label;
    public TMP_Text[] labelTexts;          // last one is the gold face, the rest its dark outline

    [Header("Feel")]
    public float frameTime = 0.07f;
    public Color flashStart = new Color32(255, 251, 224, 255);
    public Color gold = new Color32(255, 232, 120, 255);

    const int Frames = 16;
    const float Pixel = 1f / 32f;
    const float HeroPixel = 1f / 48f;
    const float LabelIn = 0.14f, LabelHold = 1.2f, LabelOut = 1.5f;
    static readonly float[] FlashAlpha = { 1f, 0.6f, 0.25f, 0.1f };
    static readonly Vector2[] Sides = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

    Player player;
    SpriteRenderer hero;
    Sprite[] lightFrames, emberFrames;
    Vector3 labelHome;
    float time = -1f;

    static LevelUpEffect instance;

    public bool IsPlaying => time >= 0f;
    /// <summary>The hero's own burst is on the screen.</summary>
    public static bool Playing => instance != null && instance.IsPlaying;

    void Awake()
    {
        instance = this;
        player = GetComponentInParent<Player>();
        hero = player.GetComponent<SpriteRenderer>();
        lightFrames = Slice(lightSheet);
        emberFrames = Slice(emberSheet);
        labelHome = label.localPosition;
        // Stand alone, so hit flashes and hiding the hero (teleport) don't touch these sprites.
        transform.SetParent(null, false);
        transform.localScale = Vector3.one;
        Show(false);
    }

    void Start() => player.Experience.LeveledUp += Play;
    void OnDestroy() { if (player != null && player.Experience != null) player.Experience.LeveledUp -= Play; }

    /// <summary>Plays from the start (a second level-up mid-effect restarts it).</summary>
    public void Play(int level)
    {
        Sfx.Play(Sound.LevelUp);
        foreach (var t in labelTexts) t.text = "LEVEL " + level;
        if (body.parent != hero.transform)
        {
            // Inside the hero's Sorting Group, so it layers right around the hero and behind trees.
            Vector3 s = hero.transform.lossyScale;
            body.SetParent(hero.transform, false);
            body.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
        }
        time = 0f;
        Show(true);
        Draw();
    }

    public void Cancel()
    {
        time = -1f;
        Show(false);
    }

    void LateUpdate()
    {
        if (player == null) { Destroy(gameObject); return; }
        if (time < 0f) return;
        time += Time.deltaTime;
        if (time >= LabelOut) { time = -1f; Show(false); return; }
        Draw();
    }

    void Draw()
    {
        transform.position = hero.transform.position;
        int f = (int)(time / frameTime);
        bool playing = f < Frames;
        lightRenderer.enabled = embers.enabled = playing;
        if (playing) { lightRenderer.sprite = lightFrames[f]; embers.sprite = emberFrames[f]; }

        Silhouette(flash, Vector2.zero, f == 0 ? flashStart : gold, f < FlashAlpha.Length ? FlashAlpha[f] : 0f);
        float edge = f <= 8 ? 1f : Mathf.Clamp01(1f - (f - 8) / 7f);
        for (int i = 0; i < outline.Length; i++) Silhouette(outline[i], Sides[i] * HeroPixel, gold, edge);

        // Callout: rises 6px, holds, then fades.
        label.gameObject.SetActive(time >= LabelIn);
        float rise = Mathf.Clamp01((time - LabelIn) / 0.2f);
        label.localPosition = labelHome + Vector3.up * (Mathf.Round(6f * (1f - (1f - rise) * (1f - rise))) * Pixel);
        float alpha = 1f - Mathf.Clamp01((time - LabelHold) / (LabelOut - LabelHold));
        foreach (var t in labelTexts) t.alpha = alpha;
    }

    // Copies the hero's current pose, so it matches while walking or swinging.
    void Silhouette(SpriteRenderer r, Vector2 offset, Color color, float alpha)
    {
        r.enabled = alpha > 0f && hero.enabled;
        r.sprite = hero.sprite; r.flipX = hero.flipX; r.flipY = hero.flipY;
        r.transform.localScale = hero.transform.lossyScale;
        r.transform.localPosition = offset;
        color.a = alpha;
        r.color = color;
    }

    void Show(bool on)
    {
        lightRenderer.enabled = embers.enabled = flash.enabled = on;
        foreach (var o in outline) o.enabled = on;
        if (!on) label.gameObject.SetActive(false);
    }

    static Sprite[] Slice(Texture2D sheet)
    {
        int size = sheet.width / 4;
        var frames = new Sprite[Frames];
        for (int i = 0; i < Frames; i++)
            frames[i] = Sprite.Create(sheet, new Rect(i % 4 * size, sheet.height - (i / 4 + 1) * size, size, size),
                                      new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
        return frames;
    }
}
