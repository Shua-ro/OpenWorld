using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small box at the top of the screen: a new title, a finished quest, or somebody likes him more. One after the other, never stops the game,
/// and waits while the screen is black. Makes itself the first time.
/// </summary>
public class GainBox : MonoBehaviour
{
    const float Wide = 176f, High = 42f, Top = 14f, Seconds = 4f, FadeTime = 0.25f, FillAfter = 0.5f, FillTime = 0.8f;
    static readonly Color32 Plate = new(28, 30, 38, 245), Edge = new(150, 146, 150, 255), Cream = new(245, 236, 226, 255), Gold = new(255, 206, 122, 255),
        Grey = new(62, 60, 75, 255), Behind = new(58, 62, 92, 255);
    public static readonly Color32 Rose = new(236, 120, 150, 255);

    class Gain
    {
        public Sprite face;
        public string name, amount, words;
        public float from, to; // of the bar; below 0 = no bar
        public float wait;     // seconds before it comes: what earned it is still happening
    }

    static GainBox instance;
    readonly Queue<Gain> waiting = new();
    Gain now;
    float age;

    CanvasScaler scaler;
    CanvasGroup group;
    RectTransform box, bar;
    GameObject window, track, heart;
    Image face;
    TMP_Text title, amount, words;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { instance = null; Hold = false; }

    /// <summary>A scene keeps them back until it is over. None is lost.</summary>
    public static bool Hold;

    /// <summary>What it shows now, or null.</summary>
    public static string Current => instance != null && instance.now != null ? instance.now.name + " " + instance.now.amount + " " + instance.now.words : null;

    public static void Title(Titles.Title title) =>
        Add(new Gain { name = "New title", words = title.name, amount = title.words, from = -1f });

    /// <summary>A quest is over.</summary>
    public static void Quest(string title) => Add(new Gain { name = "Quest complete", words = title, amount = "", from = -1f });

    public static void Affinity(AffinityData person, int before, int gained)
    {
        int points = before + gained, step = global::Affinity.StepAt(person, points);
        int next = step + 1 < person.steps.Length ? person.steps[step + 1].points : 0;
        // Counted from 0 to the next step, as on the Bonds page.
        float Whole(int p) => next == 0 ? 1f : Mathf.Clamp01(p / (float)next);
        Add(new Gain { face = person.face, name = person.displayName, amount = "+" + gained, words = "Now: " + person.steps[step].name, from = Whole(before), to = Whole(points), wait = 1.6f });
    }

    static void Add(Gain gain)
    {
        if (instance == null)
        {
            instance = new GameObject("GainBox").AddComponent<GainBox>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Build();
        }
        instance.waiting.Enqueue(gain);
    }

    void OnEnable() => StoryFlags.Loaded += Forget;
    void OnDisable() => StoryFlags.Loaded -= Forget;
    void Forget() { waiting.Clear(); now = null; group.alpha = 0f; } // another game

    void Update()
    {
        scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        if (Hold || ScreenFade.IsDark || RespawnManager.IsDying || SkipBox.IsOpen) { group.alpha = 0f; return; }
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (now == null)
        {
            if (waiting.Count == 0) return;
            if ((waiting.Peek().wait -= dt) > 0f) return;
            now = waiting.Dequeue();
            age = 0f;
            Fill();
            Sfx.Play(Sound.Learn);
        }
        age += dt;
        group.alpha = Mathf.Min(age / FadeTime, (Seconds - age) / FadeTime);
        box.anchoredPosition = new Vector2(0f, -Top + Mathf.Round(8f * (1f - Mathf.Clamp01(age / FadeTime))));
        if (now.from >= 0f) bar.sizeDelta = new Vector2(Mathf.Round(((RectTransform)track.transform).sizeDelta.x * Mathf.Lerp(now.from, now.to, Mathf.SmoothStep(0f, 1f, (age - FillAfter) / FillTime))), 4f);
        if (age >= Seconds) { now = null; group.alpha = 0f; }
    }

    void Fill()
    {
        bool person = now.face != null;
        window.SetActive(person);
        track.SetActive(person);
        heart.SetActive(person);
        face.sprite = now.face;
        title.text = now.name;
        amount.text = now.amount;
        amount.color = person ? Rose : Cream;
        words.text = now.words;
        // A title has no face: its rows stand in the middle, three or (a quest) two.
        float down = person || now.amount != "" ? 0f : 6f;
        foreach (var t in new[] { title, amount, words }) t.alignment = person ? t == amount ? TextAlignmentOptions.Right : TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        float left = person ? 46f : 6f, wide = Wide - left - 6f;
        PixelUI.Place(title.rectTransform, left, person ? 3f : 1f + down, wide, 14f);
        PixelUI.Place(amount.rectTransform, left, person ? 3f : 26f, wide, 14f);
        PixelUI.Place(words.rectTransform, left, person ? 25f : 13f + down, wide, 14f);
        words.color = person ? Cream : Gold;
        title.color = person ? Gold : (Color)Edge;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 550; // over the conversation and the tips
        scaler = gameObject.AddComponent<CanvasScaler>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = group.interactable = false;

        box = PixelUI.Box("Edge", transform, 0f, 0f, Wide, High, Edge);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 1f);
        PixelUI.Box("Plate", box, 1f, 1f, Wide - 2f, High - 2f, Plate);
        window = PixelUI.Box("Window", box, 3f, 3f, 36f, 36f, Behind).gameObject;
        face = PixelUI.Picture("Face", window.transform, 0f, 0f, 36f, 36f, null);
        title = PixelUI.Text(box, "", 46f, 3f, 120f, Gold);
        amount = PixelUI.Text(box, "", 46f, 3f, 120f, Rose);
        words = PixelUI.Text(box, "", 46f, 25f, 120f, Cream);
        heart = PixelUI.Picture("Heart", box, Wide - 42f, 7f, 9f, 8f, PixelUI.Heart(true)).gameObject;
        track = PixelUI.Box("Track", box, 46f, 19f, Wide - 52f, 4f, Grey).gameObject;
        bar = PixelUI.Box("Bar", track.transform, 0f, 0f, 0f, 4f, Rose);
    }
}
