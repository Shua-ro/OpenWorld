using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The words of a recorded line that is spoken while the game goes on: small, at the bottom of the screen, there exactly as long as the voice.
/// Without a recording it stays as long as it takes to read. Where two people talk, a name in its own colour stands in front.
/// Subtitle.Say plays the recording too. A conversation has its own box, so the subtitle goes when one opens. Makes itself the first time.
/// </summary>
public class Subtitle : MonoBehaviour
{
    const float Bottom = 74f, OverBoss = 86f, SideRoom = 8f, HeightRoom = 4f, FadeTime = 0.2f; // clear of the bars and the hotbar
    static readonly Color32 Plate = new(14, 16, 24, 170), Ink = new(245, 236, 226, 255);

    const float ShortestTime = 1.5f, TimePerLetter = 0.05f, SilentTime = 0.8f; // without a recording; SilentTime: "..."

    static Subtitle instance;

    CanvasScaler scaler;
    CanvasGroup group;
    RectTransform plate;
    TMP_Text words;
    float left; // seconds, without a recording

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => instance = null;

    /// <summary>A line is being said, or still to be read.</summary>
    public static bool Showing => Sfx.Speaking || (instance != null && instance.left > 0f);

    /// <summary>The line ends now.</summary>
    public static void Clear()
    {
        Sfx.Hush();
        if (instance != null) instance.left = 0f;
    }

    /// <summary>One line of a talk with @subtitle (line from 0), with its recording. "alone": no name and no brackets, he talks to himself.</summary>
    public static void Say(Talk talk, int line)
    {
        if (talk == null || line >= talk.lines.Count) return;
        var l = talk.lines[line];
        string words = HeroName.Fill(l.text);
        if (talk.alone && l.IsThought) words = words[1..^1];
        string name = l.person.IsHero ? HeroName.Speaker : l.unknown ? "???" : l.person.shows;
        string shown = talk.alone || name == "" ? words : $"<color=#{ColorUtility.ToHtmlStringRGB(l.person.colour)}>{name}</color>  {words}";
        float read = l.text == "..." ? SilentTime : ShortestTime + TimePerLetter * words.Length;
        Say(Sfx.Recording(talk.id, line), shown, read, l.IsThought);
    }

    static void Say(AudioClip voice, string text, float read, bool thought)
    {
        if (instance == null)
        {
            instance = new GameObject("Subtitle").AddComponent<Subtitle>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Build();
        }
        if (voice == null) Sfx.Hush();
        Sfx.Say(voice, thought);
        instance.left = voice == null ? read : 0f;
        instance.words.text = text;
        var size = instance.words.GetPreferredValues(text);
        // Even numbers, so the middle falls on a whole pixel.
        instance.plate.sizeDelta = new Vector2(Mathf.Ceil(size.x / 2f + SideRoom) * 2f, Mathf.Ceil(size.y / 2f + HeightRoom) * 2f);
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40; // under the bag and the conversations
        scaler = gameObject.AddComponent<CanvasScaler>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = group.interactable = false;

        var back = new GameObject("Plate", typeof(RectTransform)).AddComponent<Image>();
        back.transform.SetParent(transform, false);
        back.color = Plate;
        back.raycastTarget = false;
        plate = back.rectTransform;
        plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 0f);
        plate.anchoredPosition = new Vector2(0f, Bottom);

        words = new GameObject("Words", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        words.transform.SetParent(plate, false);
        var font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name.StartsWith("monogram"));
        if (font != null) words.font = font;
        words.fontSize = 16f;
        words.color = Ink;
        words.alignment = TextAlignmentOptions.Center;
        words.textWrappingMode = TextWrappingModes.NoWrap;
        words.overflowMode = TextOverflowModes.Overflow;
        words.raycastTarget = false;
        words.rectTransform.anchorMin = Vector2.zero;
        words.rectTransform.anchorMax = Vector2.one;
        words.rectTransform.offsetMin = words.rectTransform.offsetMax = Vector2.zero;
    }

    void Update()
    {
        scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        bool boss = BossBar.Instance != null && BossBar.Instance.box.activeSelf;
        plate.anchoredPosition = new Vector2(0f, boss ? OverBoss : Bottom); // clear of his name too
        bool talk = DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen;
        if (talk || Zones.Travelling) left = 0f;
        else if (!GamePause.IsPaused) left -= Time.unscaledDeltaTime;
        group.alpha = talk ? 0f : Mathf.MoveTowards(group.alpha, Showing ? 1f : 0f, Time.unscaledDeltaTime / FadeTime);
    }
}
