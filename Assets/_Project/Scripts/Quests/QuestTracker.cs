using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The list on the right, a bit above the middle of the screen: what the player has to do. It only shows what <see cref="Quests"/> says and makes itself.
/// A new quest slides in; a step that is done lights up, then the next one slides in. What changes while the list can't be seen
/// is simply right when it comes back. Only a quest that has just started (<see cref="Quests.IsNew"/>) waits until he is free to look:
/// then it slides in and a <see cref="QuestGlint"/> runs over its title, several one after the other. It has a canvas of its own, because in Ashford's first scene he walks without the HUD.
/// Sounds for a new or finished quest belong to the events of Quests, not here.
/// </summary>
public class QuestTracker : MonoBehaviour
{
    const float FromTop = 0.36f; // where the first title stands: this part of the screen's height from the top (0.5 = the middle)
    const float Side = 6f, Under = 6f, Wide = 190f, FadeOver = 60f, Between = 7f, Slide = 20f; // canvas pixels
    const float Bottom = 60f;                                              // stays free for the hotbar
    const float FadeTime = 0.2f, SlideTime = 0.3f, DoneTime = 1.1f, PulseTime = 0.8f;
    const float GlintGap = 0.25f; // a breath before each glint
    const float LastLook = 1.8f; // so long it may still be seen when a scene begins with the goal that was just done
    static readonly Color Gold = new Color32(255, 206, 92, 255), Ink = new Color32(245, 236, 226, 255), Dim = new Color32(178, 170, 166, 255),
        Bright = new Color32(255, 240, 140, 255), Done = new Color32(158, 222, 116, 255);

    class Entry
    {
        public QuestData quest;
        public int step, done;
        public RectTransform root;
        public CanvasGroup group;
        public TMP_Text title, text, reward;
        public Image mark; // the arrow of the followed one
        public float height, y;
        public float shown, textShown = 1f; // 0 to 1
        public float lit, pulse;            // seconds left
        public bool leaving, placed, fits;
        public QuestGlint glint;            // running now, or null
        public string portalKey; // written beside the step, or null
    }

    readonly List<Entry> entries = new List<Entry>();
    CanvasScaler scaler;
    CanvasGroup all;
    RectTransform list, shade;
    TMP_FontAsset font;
    Material outlined;
    MinimapUI minimap;
    float lookUntil, glintWait;

    /// <summary>He can walk, so he may be told where to. Also when he can do nothing but walk and the HUD is away.</summary>
    public static bool PlayerIsFree =>
        Zones.Current != null && !Zones.Travelling && NothingOver() && !StoryScene.Running && (StoryScene.Stroll > 0f || HudIsOn);

    // No window, no conversation (also not one that doesn't stop the game), and he lives.
    static bool NothingOver() => !GamePause.IsPaused && !RespawnManager.IsDying && DialogueSystem.Instance != null && !DialogueSystem.Instance.IsOpen;

    static bool HudIsOn
    {
        get
        {
            foreach (var g in DialogueSystem.Instance.hideWhileTalking) if (g != null && g.alpha < 0.5f) return false;
            return true;
        }
    }

    /// <summary>The part of the screen the list covers now, in canvas pixels from the bottom left. Empty = nothing is shown.</summary>
    public static Rect Box { get; private set; }

    internal static void Make()
    {
        var go = new GameObject("Quests");
        DontDestroyOnLoad(go);
        go.AddComponent<QuestTracker>();
        new GameObject("Arrows").AddComponent<SpotMarkers>().transform.SetParent(go.transform, false);
    }

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40; // under the HUD and every window
        scaler = gameObject.AddComponent<CanvasScaler>();
        shade = Rect("Shade", transform);
        all = shade.gameObject.AddComponent<CanvasGroup>();
        all.alpha = 0f;
        all.blocksRaycasts = all.interactable = false;
        var dark = shade.gameObject.AddComponent<Image>();
        dark.sprite = SoftDark();
        dark.type = Image.Type.Sliced;
        dark.raycastTarget = false;
        list = Rect("List", shade);
        Quests.Loaded += Forget;
        Quests.GoalDone += OnGoal;
    }

    void OnDestroy()
    {
        Quests.Loaded -= Forget;
        Quests.GoalDone -= OnGoal;
    }

    void Forget()
    {
        foreach (var e in entries) Destroy(e.root.gameObject);
        entries.Clear();
        lookUntil = 0f;
        all.alpha = 0f;
    }

    void OnGoal(QuestData quest, int step) => lookUntil = Time.unscaledTime + LastLook;

    void LateUpdate()
    {
        bool see = PlayerIsFree || (Time.unscaledTime < lookUntil && Zones.Current != null && !Zones.Travelling && NothingOver());
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        all.alpha = Mathf.MoveTowards(all.alpha, see ? 1f : 0f, dt / FadeTime);
        if (!see)
        {
            if (all.alpha <= 0f) CatchUp();
            return;
        }
        if (font == null && !FindFont()) return;
        Place();

        bool inFull = all.alpha >= 1f && PlayerIsFree && !ScreenFade.IsDark;
        foreach (var now in Quests.Active) // a new one comes only where he can watch it come
            if ((inFull || !Quests.IsNew(now.quest)) && !entries.Exists(e => e.quest == now.quest)) Add(now);
        for (int i = entries.Count - 1; i >= 0; i--) Move(entries[i], dt);
        Arrange(dt);
        Glint(inFull, dt);
    }

    // One at a time, from the top. Cut off (a window, a talk), it runs again from the start later.
    void Glint(bool inFull, float dt)
    {
        var running = entries.Find(e => e.glint != null);
        if (running != null)
        {
            bool on = inFull && running.fits && !running.leaving;
            if (on && running.glint.Step(dt)) return;
            if (on) Quests.Seen(running.quest);
            Destroy(running.glint.gameObject);
            running.glint = null;
            glintWait = GlintGap;
            return;
        }
        Entry next = null;
        if (inFull)
            foreach (var e in entries) // the highest of those that stand ready
                if (Quests.IsNew(e.quest) && e.fits && !e.leaving && e.shown >= 1f && (next == null || e.y < next.y)) next = e;
        if (next == null) { glintWait = GlintGap; return; }
        glintWait -= dt;
        if (glintWait <= 0f) next.glint = QuestGlint.Make(next.root, next.title, Bright, Ink);
    }

    // ------------------------------------------------------------ one quest

    void Move(Entry e, float dt)
    {
        e.shown = Mathf.MoveTowards(e.shown, e.leaving ? 0f : 1f, dt / SlideTime);
        e.textShown = Mathf.MoveTowards(e.textShown, 1f, dt / SlideTime);
        e.pulse = Mathf.Max(0f, e.pulse - dt);
        var now = Quests.Find(e.quest);
        if (e.leaving)
        {
            if (e.shown <= 0f) { Destroy(e.root.gameObject); entries.Remove(e); return; }
        }
        else if (e.lit > 0f)
        {
            e.lit -= dt;
            if (e.lit <= 0f)
            {
                if (now == null) e.leaving = true;
                else { Write(e, now.step, now.done); e.textShown = 0f; }
            }
        }
        else if (now == null)
        {
            if (Quests.IsFinished(e.quest)) Light(e);
            else e.leaving = true;
        }
        else if (now.step != e.step) Light(e);
        else if (now.done != e.done) { Write(e, now.step, now.done); e.pulse = PulseTime; }
        else if (e.portalKey != PortalKey(e.quest.steps[e.step])) Write(e, e.step, e.done);

        e.text.color = Faded(e.lit > 0f ? Color.Lerp(Done, Bright, (e.lit / DoneTime - 0.6f) / 0.4f) : Color.Lerp(Ink, Bright, e.pulse / PulseTime), e.textShown);
    }

    // The step is done: once more with the full number, in green.
    void Light(Entry e)
    {
        Write(e, e.step, e.quest.steps[e.step].goals.Length);
        e.lit = DoneTime;
    }

    // Nobody sees it: no show, only the truth. New quests wait until he can see them come.
    void CatchUp()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            var now = Quests.Find(e.quest);
            // gone, or new and not yet shown: that one slides in again when he can watch
            if (now == null || Quests.IsNew(e.quest)) { Destroy(e.root.gameObject); entries.RemoveAt(i); continue; }
            if (now.step != e.step || now.done != e.done || e.lit > 0f) Write(e, now.step, now.done);
            e.lit = e.pulse = 0f;
            e.leaving = false;
            e.shown = e.textShown = 1f;
        }
    }

    void Add(Quests.Progress now)
    {
        var e = new Entry { quest = now.quest, root = Rect(now.quest.id, list) };
        e.group = e.root.gameObject.AddComponent<CanvasGroup>();
        e.title = Text(e.root, Gold);
        e.text = Text(e.root, Ink);
        e.reward = Text(e.root, Dim);
        e.title.text = now.quest.title;
        e.mark = Rect("Followed", e.root).gameObject.AddComponent<Image>();
        e.mark.sprite = QuestMarks.Arrow;
        e.mark.raycastTarget = false;
        e.mark.enabled = false;
        Write(e, now.step, now.done);
        entries.Add(e);
    }

    static void Write(Entry e, int step, int done)
    {
        e.step = step;
        e.done = done;
        var s = e.quest.steps[step];
        e.portalKey = PortalKey(s);
        e.text.text = StepText(s, done, e.portalKey);
        e.reward.text = string.IsNullOrEmpty(e.quest.reward) ? "" : "Reward: " + e.quest.reward;
        float y = 0f;
        foreach (var t in new[] { e.title, e.text, e.reward })
        {
            t.gameObject.SetActive(t.text != "");
            if (t.text == "") continue;
            float height = Mathf.Ceil(t.GetPreferredValues(t.text, Wide, 0f).y);
            t.rectTransform.sizeDelta = new Vector2(Wide, height);
            t.rectTransform.anchoredPosition = new Vector2(0f, -y);
            y += height;
        }
        e.height = y;
    }

    /// <summary>With the cap in his hands the way back is the news (<see cref="TownPortal.HomeTip"/>): this step names the portal's key too.</summary>
    static string PortalKey(QuestData.Step step) =>
        TownPortal.HomeTip && step.goals.Any(g => g.flag == CapGuardScene.Over) ? GameInput.TownPortalKey : null;

    public static string StepText(QuestData.Step step, int done, string portalKey)
    {
        string text = step.goals.Length > 1 ? $"{step.text} <nobr>{done}/{step.goals.Length}</nobr>" : step.text;
        return portalKey == null ? text : $"{text} <nobr>([{portalKey}] portal)</nobr>";
    }

    // ------------------------------------------------------------ where everything stands

    // Always at the same height, a bit above the middle; longer lists grow downwards. Only a minimap that reaches lower pushes it down.
    void Place()
    {
        float scale = scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        if (minimap == null) minimap = FindAnyObjectByType<MinimapUI>();
        float top = Mathf.Round(Screen.height / scale * FromTop);
        if (minimap != null && minimap.frame != null && minimap.frame.activeInHierarchy && HudIsOn)
        {
            var corners = new Vector3[4];
            ((RectTransform)minimap.frame.transform).GetWorldCorners(corners);
            top = Mathf.Max(top, Mathf.Round((Screen.height - corners[0].y) / scale) + Under);
        }
        shade.anchoredPosition = new Vector2(0f, -top + 4f);
        list.anchoredPosition = new Vector2(-Side, -4f);
    }

    void Arrange(float dt)
    {
        float room = Screen.height / scaler.scaleFactor + shade.anchoredPosition.y - Bottom, y = 0f, end = 0f;
        var followed = Quests.Followed?.quest;
        foreach (var e in entries.OrderBy(e => e.quest != followed).ThenBy(e => e.quest.kind).ThenBy(e => e.quest.order).ThenBy(e => e.quest.id, StringComparer.Ordinal))
        {
            bool fits = y == 0f || y + e.height <= room; // the last ones wait until there is room
            e.y = e.placed ? Mathf.MoveTowards(e.y, y, dt * 160f) : y;
            e.placed = true;
            float shown = Mathf.SmoothStep(0f, 1f, e.shown);
            e.fits = fits;
            e.mark.enabled = e.quest == followed;
            if (e.mark.enabled) // 11 left of the title's first letter
            {
                e.mark.rectTransform.sizeDelta = new Vector2(7f, 7f);
                e.mark.rectTransform.anchoredPosition = new Vector2(-Mathf.Ceil(e.title.preferredWidth) - 4f, -4f);
            }
            e.group.alpha = fits ? shown : 0f;
            e.root.sizeDelta = new Vector2(Wide, e.height);
            e.root.anchoredPosition = new Vector2(Mathf.Round((1f - shown) * Slide), -Mathf.Round(e.y));
            e.text.rectTransform.anchoredPosition = new Vector2(Mathf.Round((1f - Mathf.SmoothStep(0f, 1f, e.textShown)) * Slide), e.text.rectTransform.anchoredPosition.y);
            if (!fits) continue;
            end = Mathf.Max(end, (e.y + e.height) * shown);
            if (!e.leaving) y += e.height + Between;
        }
        shade.sizeDelta = new Vector2(Wide + Side + FadeOver, Mathf.Round(end) + 10f);
        shade.GetComponent<Image>().enabled = end > 0f;
        Vector2 screen = new Vector2(Screen.width, Screen.height) / scaler.scaleFactor;
        float bottom = screen.y + shade.anchoredPosition.y - shade.sizeDelta.y;
        Box = end > 0f ? new Rect(screen.x - Wide - Side, bottom, Wide + Side, shade.sizeDelta.y) : default;
    }

    // ------------------------------------------------------------ how it is made

    bool FindFont() // it comes with the UI scene
    {
        font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name.StartsWith("monogram"));
        outlined = Array.Find(Resources.FindObjectsOfTypeAll<Material>(), m => m.name == "monogram (Pixel) Outlined");
        return font != null;
    }

    static Color Faded(Color c, float alpha) { c.a = alpha; return c; }

    static RectTransform Rect(string name, Transform parent)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one; // everything hangs from the top right
        return r;
    }

    TMP_Text Text(RectTransform parent, Color color)
    {
        var t = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        if (outlined != null) t.fontSharedMaterial = outlined;
        t.fontSize = 16f;
        t.color = color;
        t.alignment = TextAlignmentOptions.TopRight;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // Dark at the edge of the screen, gone to the left, soft above and below.
    static Sprite SoftDark()
    {
        const int W = 64, H = 24, Soft = 8;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                t.SetPixel(x, y, new Color(0.04f, 0.03f, 0.06f, 0.85f * Mathf.SmoothStep(0f, 1f, x / (W * 0.75f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min(y + 0.5f, H - y - 0.5f) / Soft)));
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(0, Soft, 0, Soft));
    }
}
