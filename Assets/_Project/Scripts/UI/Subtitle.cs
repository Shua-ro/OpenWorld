using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The words of a recorded line that is spoken while the game goes on: small, at the bottom of the screen, there exactly as long as the voice.
/// Subtitle.Say plays the recording too. A conversation has its own box, so the subtitle goes when one opens. Makes itself the first time.
/// </summary>
public class Subtitle : MonoBehaviour
{
    const float Bottom = 74f, SideRoom = 8f, HeightRoom = 4f, FadeTime = 0.2f; // clear of the bars and the hotbar
    static readonly Color32 Plate = new(14, 16, 24, 170), Ink = new(245, 236, 226, 255);

    static Subtitle instance;

    CanvasScaler scaler;
    CanvasGroup group;
    RectTransform plate;
    TMP_Text words;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => instance = null;

    public static void Say(AudioClip voice, string text)
    {
        if (instance == null)
        {
            instance = new GameObject("Subtitle").AddComponent<Subtitle>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Build();
        }
        Sfx.Say(voice);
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
        bool talk = DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen;
        group.alpha = talk ? 0f : Mathf.MoveTowards(group.alpha, Sfx.Speaking ? 1f : 0f, Time.unscaledDeltaTime / FadeTime);
    }
}
