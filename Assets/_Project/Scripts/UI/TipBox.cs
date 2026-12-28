using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One tip at the top of the screen: the keys to press and what they do, e.g. [Space] Dash. It never stops the game.
/// TipBox.Show every frame while it is needed, TipBox.Hide once it isn't. Makes itself the first time.
/// TipBox.ShowNear / HideNear: a second, bigger one that follows a spot in the world, for what he must not miss.
/// Key names come from GameInput.
/// </summary>
[DefaultExecutionOrder(1000)] // draws after every Show and Hide of the frame
public class TipBox : MonoBehaviour
{
    const float Height = 24f, KeyHeight = 16f, Side = 8f, Gap = 3f, Top = 26f, TopInWindow = 8f, FadeTime = 0.2f;
    static readonly Color32 Plate = new(28, 30, 38, 235), Edge = new(150, 146, 150, 255), KeyColor = new(245, 236, 226, 255),
        KeyInk = new(38, 40, 52, 255), Ink = new(245, 236, 226, 255);

    /// <summary>Between two key names: a plain word, not a key.</summary>
    public const string Or = "or";

    const float BigHeight = 42f, BigKeyHeight = 30f;

    static TipBox instance, near;

    float height = Height, keyHeight = KeyHeight, fontSize = 16f;
    bool big;
    Vector3 spot; // the big one: the point in the world it stands on

    CanvasScaler scaler;
    CanvasGroup group;
    RectTransform box;
    TMP_Text words;
    TMP_FontAsset font;
    readonly List<(RectTransform plate, TMP_Text text)> keys = new();
    string shown;
    bool wanted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => instance = near = null;

    /// <summary>What the player reads now, or null.</summary>
    public static string Current => instance != null && instance.wanted ? instance.shown : null;

    /// <summary>What the big tip says now, or null.</summary>
    public static string CurrentNear => near != null && near.wanted ? near.shown : null;

    /// <param name="keyNames">Drawn as keys in front of the words; null = none.</param>
    public static void Show(string[] keyNames, string text)
    {
        if (instance == null) instance = Make(false);
        instance.Set(keyNames, text);
    }

    /// <summary>The big one, its lower edge at <paramref name="at"/> in the world, kept on the screen.</summary>
    public static void ShowNear(string[] keyNames, string text, Vector3 at)
    {
        if (near == null) near = Make(true);
        near.spot = at;
        near.Set(keyNames, text);
    }

    public static void HideNear()
    {
        if (near != null) near.wanted = false;
    }

    static TipBox Make(bool big)
    {
        var tip = new GameObject(big ? "TipBoxNear" : "TipBox").AddComponent<TipBox>();
        DontDestroyOnLoad(tip.gameObject);
        if (big) (tip.big, tip.height, tip.keyHeight, tip.fontSize) = (true, BigHeight, BigKeyHeight, 32f); // twice the pixel font: stays crisp
        tip.Build();
        return tip;
    }

    void Set(string[] keyNames, string text)
    {
        wanted = true;
        string all = (keyNames == null ? "" : string.Join(" ", keyNames) + " ") + text;
        if (all == shown) return;
        shown = all;
        Fill(keyNames ?? Array.Empty<string>(), text);
    }

    public static void Hide()
    {
        if (instance != null) instance.wanted = false;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // over the bag, under the title and the black of ScreenFade
        scaler = gameObject.AddComponent<CanvasScaler>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = group.interactable = false;
        font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name.StartsWith("monogram"));

        box = Rect("Edge", transform, Edge);
        if (big) { box.anchorMin = box.anchorMax = Vector2.zero; box.pivot = new Vector2(0.5f, 0f); }
        else
        {
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = new Vector2(0f, -Top);
        }
        var fill = Rect("Plate", box, Plate);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.one;
        fill.offsetMax = -Vector2.one;
        words = Text(box, Ink);
    }

    void Fill(string[] names, string text)
    {
        while (keys.Count < names.Length)
        {
            var plate = Rect("Key", box, KeyColor);
            keys.Add((plate, Text(plate, KeyInk)));
        }
        float x = Side;
        for (int i = 0; i < keys.Count; i++)
        {
            var (plate, label) = keys[i];
            plate.gameObject.SetActive(i < names.Length);
            if (i >= names.Length) continue;
            label.text = names[i];
            bool or = names[i] == Or;
            plate.GetComponent<Image>().enabled = !or;
            label.color = or ? Ink : KeyInk;
            float width = Mathf.Max(keyHeight, Mathf.Ceil(label.GetPreferredValues(names[i]).x) + (or ? 4f : 8f));
            Place(plate, x, width, keyHeight);
            Place(label.rectTransform, 0f, width, keyHeight);
            x += width + Gap;
        }
        if (names.Length > 0) x += 4f;
        words.text = text;
        float wide = Mathf.Ceil(words.GetPreferredValues(text).x) + 1f;
        Place(words.rectTransform, x, wide, keyHeight);
        box.sizeDelta = new Vector2(Mathf.Ceil((x + wide + Side) / 2f) * 2f, height);
    }

    void LateUpdate()
    {
        scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        if (!big) box.anchoredPosition = new Vector2(0f, GamePause.IsPaused ? -TopInWindow : -Top); // clear of the tabs of an open window
        else if (wanted && Camera.main != null)
        {
            Vector2 at = (Vector2)Camera.main.WorldToScreenPoint(spot) / scaler.scaleFactor;
            Vector2 screen = new Vector2(Screen.width, Screen.height) / scaler.scaleFactor, half = box.sizeDelta / 2f;
            box.anchoredPosition = new Vector2(Mathf.Round(Mathf.Clamp(at.x, half.x, screen.x - half.x)), Mathf.Round(Mathf.Clamp(at.y, 0f, screen.y - box.sizeDelta.y)));
        }
        group.alpha = Mathf.MoveTowards(group.alpha, wanted ? 1f : 0f, Time.unscaledDeltaTime / FadeTime);
    }

    static void Place(RectTransform r, float x, float width, float height)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0.5f);
        r.anchoredPosition = new Vector2(x, 0f);
        r.sizeDelta = new Vector2(width, height);
    }

    static RectTransform Rect(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    TMP_Text Text(RectTransform parent, Color color)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (font != null) t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
