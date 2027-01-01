using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Completed" in the middle of the screen when a quest is finished: a dark band with gold ornaments, the title large, the reward
/// (Tools/Redesign/Quest_Banner). A quest without <see cref="QuestData.banner"/> gets a small notice. It waits until he is free:
/// no scene, talk, pause or journey, and until no <see cref="GainBox"/> or level-up is there; what comes in between hides it, and it goes on after.
/// While it shows, GainBox and the tip over the hero wait. It only shows: <see cref="QuestRewards"/> pays.
/// </summary>
public class QuestBanner : MonoBehaviour
{
    const float FadeIn = 0.45f, Stays = 3.6f, FadeOut = 0.6f, FreeFor = 0.6f, Back = 0.25f;
    static readonly Color32 Gold = new(255, 206, 92, 255), GoldDeep = new(184, 128, 52, 255), Cream = new(245, 236, 226, 255), Dark = new(20, 16, 26, 210);

    static QuestBanner instance;
    static Sprite band, diamond;

    readonly Queue<QuestData> waiting = new();
    GameObject shown;

    /// <summary>It is there, or hidden for a moment by something else.</summary>
    public static bool Showing => instance != null && instance.shown != null;

    /// <summary>It is there or comes next: nothing else may begin in its place.</summary>
    public static bool TakesPlace => Showing || (instance != null && instance.waiting.Count > 0 && Free);

    public static void Make()
    {
        if (instance != null) return;
        var root = new GameObject("QuestBanner");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<QuestBanner>();
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450;
        root.AddComponent<CanvasScaler>();
        Quests.Loaded += instance.Forget;
        instance.StartCoroutine(instance.Run());
    }

    public static void Show(QuestData quest)
    {
        if (instance != null) instance.waiting.Enqueue(quest);
    }

    // A loaded game: what was waiting is old news.
    void Forget()
    {
        StopAllCoroutines();
        waiting.Clear();
        if (shown != null) Destroy(shown);
        StartCoroutine(Run());
    }

    static bool Free => Player.Instance != null && !StoryScene.HandsOff && !Prologue.Playing && !GamePause.IsPaused
        && DialogueSystem.Instance != null && !DialogueSystem.Instance.IsOpen && !RespawnManager.IsDying && !Zones.Travelling && !ScreenFade.IsDark;

    IEnumerator Run()
    {
        float free = 0f;
        while (true)
        {
            yield return null;
            free = Free ? free + Time.unscaledDeltaTime : 0f;
            if (waiting.Count == 0 || free < FreeFor || GainBox.Current != null || LevelUpEffect.Playing) continue;
            yield return Play(waiting.Dequeue());
            free = 0f;
        }
    }

    IEnumerator Play(QuestData quest)
    {
        GetComponent<CanvasScaler>().scaleFactor = Screen.height / 360f;
        var root = Build(quest);
        shown = root.gameObject;
        var group = shown.AddComponent<CanvasGroup>();
        Sfx.Play(quest.banner ? Sound.QuestDone : Sound.Pickup);
        float seen = 1f; // back in softly after something hid it
        for (float t = 0f; t < FadeIn + Stays + FadeOut; )
        {
            bool hidden = !Free;
            seen = hidden ? 0f : Mathf.MoveTowards(seen, 1f, Time.unscaledDeltaTime / Back);
            group.alpha = Mathf.Clamp01(Mathf.Min(seen, t / FadeIn, (FadeIn + Stays + FadeOut - t) / FadeOut));
            // It settles into place from a little larger.
            root.localScale = Vector3.one * (1f + 0.12f * Mathf.Pow(1f - Mathf.Clamp01(t / FadeIn), 2f));
            yield return null;
            if (!hidden) t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        }
        Destroy(shown);
    }

    // 640 x 110 units around its middle; places from its top left, as in the mockup.
    RectTransform Build(QuestData quest)
    {
        bool big = quest.banner;
        float high = big ? 108f : 46f;
        var root = new GameObject("Banner", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(640f, high);
        root.anchoredPosition = new Vector2(0f, -60f - high / 2f); // under the tips and GainBox

        Band(root, 0f, high, Dark);
        Band(root, 0f, 1f, GoldDeep);
        Band(root, high - 1f, 1f, GoldDeep);

        if (big)
        {
            Diamond(root, 320f, 0f, 16f, Gold);
            Diamond(root, 320f, 0f, 6f, Cream);
            Diamond(root, 306f, 0f, 6f, GoldDeep);
            Diamond(root, 334f, 0f, 6f, GoldDeep);
            Centre(root, quest.kind == QuestData.Kind.Main ? "MAIN QUEST" : "SUB QUEST", 8f, GoldDeep, 16f);
            float wide = Centre(root, quest.title, 24f, Cream, 32f);
            foreach (int side in new[] { -1, 1 })
            {
                float from = 320f + side * (wide / 2f + 12f), to = from + side * 46f;
                PixelUI.Box("Rule", root, Mathf.Min(from, to), 37f, 46f, 1f, Gold);
                PixelUI.Box("Rule", root, Mathf.Min(from, from + side * 28f), 40f, 28f, 1f, GoldDeep);
                Diamond(root, from, 37.5f, 8f, Gold);
                Diamond(root, to, 37.5f, 4f, Gold);
            }
            PixelUI.Box("Rule", root, 250f, 51f, 140f, 1f, GoldDeep);
            Diamond(root, 320f, 51.5f, 8f, Gold);
            Centre(root, "COMPLETED", 56f, Gold, 16f);
            Rewards(root, quest, 82f);
        }
        else
        {
            Centre(root, quest.title + " - Completed", 6f, Gold, 16f);
            Rewards(root, quest, 26f);
        }
        return root;
    }

    void Rewards(RectTransform root, QuestData quest, float y)
    {
        var parts = new List<(Sprite icon, string words)>();
        if (quest.exp > 0) parts.Add((null, quest.exp + " EXP"));
        if (quest.money > 0) parts.Add((null, Money.Coins(quest.money)));
        if (quest.stones > 0) parts.Add((QuestRewards.Stone(quest)?.icon, "x" + quest.stones));
        var (person, points) = QuestRewards.Affinity(quest);
        if (person != null) parts.Add((PixelUI.Heart(true), $"{person.displayName} +{points}"));

        const float Gap = 16f, Icon = 14f;
        var texts = new List<TMP_Text>();
        float all = -Gap;
        foreach (var part in parts)
        {
            var t = PixelUI.Text(root, part.words, 0f, y, 0f, Cream);
            texts.Add(t);
            all += t.GetPreferredValues(part.words).x + Gap + (part.icon != null ? Icon + 3f : 0f);
        }
        float x = Mathf.Round(320f - all / 2f);
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].icon != null)
            {
                PixelUI.Picture("Icon", root, x, y, Icon, Icon, parts[i].icon).preserveAspect = true;
                x += Icon + 3f;
            }
            PixelUI.Place(texts[i].rectTransform, x, y, 0f, 14f);
            x += Mathf.Round(texts[i].GetPreferredValues(parts[i].words).x) + Gap;
        }
    }

    static float Centre(Transform root, string words, float y, Color color, float size)
    {
        var shade = PixelUI.Text(root, words, 1f, y + 1f, 640f, Dark, TextAlignmentOptions.Center);
        var text = PixelUI.Text(root, words, 0f, y, 640f, color, TextAlignmentOptions.Center);
        shade.fontSize = text.fontSize = size;
        float high = size > 16f ? 24f : 14f;
        PixelUI.Place(shade.rectTransform, 1f, y + 1f, 640f, high);
        PixelUI.Place(text.rectTransform, 0f, y, 640f, high);
        return text.GetPreferredValues(words).x;
    }

    // Full in the middle, gone at both sides.
    static void Band(Transform root, float y, float high, Color color)
    {
        if (band == null) band = Drawn(160, 1, (x, _) => Mathf.Clamp01((75f - Mathf.Abs(x - 79.5f)) / 42f), FilterMode.Bilinear);
        PixelUI.Picture("Band", root, 0f, y, 640f, high, band).color = color;
    }

    static void Diamond(Transform root, float x, float y, float size, Color color)
    {
        if (diamond == null) diamond = Drawn(17, 17, (i, j) => Mathf.Abs(i - 8) + Mathf.Abs(j - 8) <= 8 ? 1f : 0f, FilterMode.Point);
        PixelUI.Picture("Diamond", root, x - size / 2f, y - size / 2f, size, size, diamond).color = color;
    }

    static Sprite Drawn(int wide, int high, System.Func<int, int, float> alpha, FilterMode filter)
    {
        var picture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < wide; x++)
            for (int y = 0; y < high; y++) picture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x, y)));
        picture.Apply();
        return Sprite.Create(picture, new Rect(0f, 0f, wide, high), new Vector2(0.5f, 0.5f), 1f);
    }
}
