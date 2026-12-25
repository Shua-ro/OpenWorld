using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Skipping a part of the story. While a part can be skipped, a small [Esc] Skip stands in the corner. Esc stops everything and asks:
/// what happens in this part, in two or three sentences, then Keep watching or Skip.
/// StoryScene.Skippable does the rest; scenes only write the summary. Makes itself the first time.
/// </summary>
public class SkipBox : MonoBehaviour
{
    const float Wide = 336f, Side = 18f, ButtonWide = 120f, ButtonHigh = 22f;
    static readonly Color32 Night = new(14, 18, 34, 200), Plate = new(28, 30, 38, 255), Edge = new(150, 146, 150, 255), Grey = new(62, 60, 75, 255),
        Cream = new(245, 236, 226, 255), Quiet = new(150, 146, 150, 255), Gold = new(255, 206, 122, 255), Ink = new(24, 14, 34, 255);

    static SkipBox instance;
    static int closedFrame = -1;

    UnityEngine.Object owner; // the scene that offers it. Gone = nothing to skip any more
    string summary;
    bool accepted;

    CanvasScaler scaler;
    CanvasGroup hint;
    GameObject window;
    RectTransform box;
    TMP_Text words;
    TMP_FontAsset font;
    readonly RectTransform[] buttons = new RectTransform[2]; // 0 keep watching, 1 skip
    readonly TMP_Text[] labels = new TMP_Text[2];
    readonly MenuChooser chooser = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { instance = null; closedFrame = -1; }

    /// <summary>The question is on the screen: the story stands still.</summary>
    public static bool IsOpen => instance != null && instance.window.activeSelf;
    /// <summary>Also in the frame it closes, so the key that answered doesn't press anything under it.</summary>
    public static bool HasKeys => IsOpen || closedFrame == Time.frameCount;
    /// <summary>The player said yes.</summary>
    public static bool Accepted => instance != null && instance.accepted;

    public static void Offer(UnityEngine.Object owner, string summary)
    {
        if (instance == null)
        {
            instance = new GameObject("SkipBox").AddComponent<SkipBox>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Build();
        }
        instance.owner = owner;
        instance.summary = summary;
        instance.accepted = false;
    }

    public static void Withdraw()
    {
        if (instance == null) return;
        instance.owner = null;
        instance.accepted = false;
        if (IsOpen) instance.Close();
    }

    void Update()
    {
        scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        if (IsOpen)
        {
            if (owner == null) { Withdraw(); return; }
            if (GameInput.CancelPressed) { Close(); return; }
            if (!chooser.Choose(buttons, Draw, sideways: true)) return;
            Sfx.Play(Sound.Click);
            accepted = chooser.Selected == 1;
            Close();
            return;
        }
        bool offered = owner != null && !accepted && !Zones.Travelling && !RespawnManager.IsDying;
        hint.alpha = Mathf.MoveTowards(hint.alpha, offered ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (offered && !HasKeys && GameInput.CancelPressed) Open();
    }

    void OnDestroy() => GamePause.Release(this);

    void Open()
    {
        words.text = summary;
        float high = Mathf.Ceil(words.GetPreferredValues(summary, Wide - Side * 2f, 0f).y);
        words.rectTransform.sizeDelta = new Vector2(Wide - Side * 2f, high);
        box.sizeDelta = new Vector2(Wide, Mathf.Ceil((high + 116f) / 2f) * 2f);
        hint.alpha = 0f;
        window.SetActive(true);
        GamePause.Request(this);
        Sfx.HoldVoice(true);
        Sfx.Play(Sound.WindowOpen);
        chooser.Begin(0); // a key pressed too quickly skips nothing
        Draw();
    }

    void Close()
    {
        window.SetActive(false);
        closedFrame = Time.frameCount;
        GamePause.Release(this);
        Sfx.HoldVoice(false);
        Sfx.Play(Sound.WindowClose);
    }

    void Draw()
    {
        for (int i = 0; i < 2; i++)
        {
            bool chosen = chooser.Selected == i;
            buttons[i].GetComponent<Image>().color = chosen ? Gold : Grey;
            labels[i].color = chosen ? Ink : Cream;
        }
    }

    // ------------------------------------------------------------ building it

    static readonly Vector2 Top = new(0.5f, 1f), Bottom = new(0.5f, 0f), Middle = new(0.5f, 0.5f);

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600; // over the conversation and the tips, under the black of ScreenFade
        scaler = gameObject.AddComponent<CanvasScaler>();
        gameObject.AddComponent<GraphicRaycaster>(); // the dark back catches clicks meant for what is under it
        font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name.StartsWith("monogram"));

        var corner = Box("Hint", transform, Vector2.one, new Vector2(-10f, -10f), new Vector2(66f, 20f), new Color32(28, 30, 38, 170));
        hint = corner.gameObject.AddComponent<CanvasGroup>();
        hint.alpha = 0f;
        hint.blocksRaycasts = false;
        var key = Box("Key", corner, new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(26f, 14f), Cream);
        Text(key, "Esc", Middle, Vector2.zero, new Vector2(26f, 14f), Ink);
        Text(corner, "Skip", new Vector2(1f, 0.5f), new Vector2(-3f, 0f), new Vector2(32f, 14f), Cream);

        var back = Box("Window", transform, Middle, Vector2.zero, Vector2.zero, Night);
        back.anchorMin = Vector2.zero;
        back.anchorMax = Vector2.one;
        back.GetComponent<Image>().raycastTarget = true;
        window = back.gameObject;

        box = Box("Edge", back, Middle, Vector2.zero, new Vector2(Wide, 160f), Edge);
        var fill = Box("Plate", box, Middle, Vector2.zero, Vector2.zero, Plate);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.one;
        fill.offsetMax = -Vector2.one;

        Text(box, "Are you sure you want to skip?", Top, new Vector2(0f, -12f), new Vector2(Wide - Side * 2f, 16f), Gold);
        Text(box, "What happens in this part:", Top, new Vector2(0f, -34f), new Vector2(Wide - Side * 2f, 16f), Quiet).alignment = TextAlignmentOptions.TopLeft;
        words = Text(box, "", Top, new Vector2(0f, -52f), new Vector2(Wide - Side * 2f, 48f), Cream);
        words.alignment = TextAlignmentOptions.TopLeft;
        words.textWrappingMode = TextWrappingModes.Normal;

        for (int i = 0; i < 2; i++)
        {
            buttons[i] = Box("Button", box, Bottom, new Vector2(i == 0 ? -68f : 68f, 14f), new Vector2(ButtonWide, ButtonHigh), Grey);
            labels[i] = Text(buttons[i], i == 0 ? "Keep watching" : "Skip", Middle, Vector2.zero, new Vector2(ButtonWide, 16f), Cream);
        }
        window.SetActive(false);
    }

    static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        var r = image.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = at;
        r.sizeDelta = size;
        return r;
    }

    TMP_Text Text(RectTransform parent, string what, Vector2 anchor, Vector2 at, Vector2 size, Color color)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (font != null) t.font = font;
        t.fontSize = 16f;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.text = what;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = at;
        r.sizeDelta = size;
        return t;
    }
}
