using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// A talk the hero only overhears: the words stand in a bubble over the head of whoever speaks. No box and no faces, and the picture gets darker around
/// the speakers. F, Space, Enter and the click work as in <see cref="DialogueSystem"/>: first the whole line, then the next one. Only inside a
/// StoryScene's Skippable part: that one stops it for Esc. First used in the Guild (card 107), built by GuildHallBuilder.
/// </summary>
public class SpeechBubble : MonoBehaviour
{
    public CanvasGroup group;
    public RawImage dark;
    public RectTransform paper, tail;
    public TMP_Text words;
    [Tooltip("In the world: the middle of what stays bright.")]
    public Transform bright;
    [Tooltip("A little light on them while they talk.")]
    public Light2D shine;
    public float strength = 0.35f;

    static readonly Vector2 Spot = new(420f, 320f); // the whole picture of the light, in canvas units
    const float SecondsPerChar = 0.035f, Side = 8f, High = 22f, Above = 2f, Rim = 6f, FadeTime = 0.25f;
    const int LettersPerBlip = 2;

    Canvas canvas;
    SpriteRenderer head;
    Texture2D spotlight;

    /// <summary>Plays the talk to its end. who: the figure that says this line.</summary>
    public IEnumerator Say(Talk talk, Func<TalkLine, SpriteRenderer> who)
    {
        Ready();
        gameObject.SetActive(true);
        paper.gameObject.SetActive(false);
        yield return Fade(1f);
        foreach (var line in talk.lines)
        {
            head = who(line);
            yield return Line(talk, line);
        }
        paper.gameObject.SetActive(false);
        yield return Fade(0f);
        Hide();
    }

    /// <summary>Gone at once, wherever it was: after a skip.</summary>
    public void Hide()
    {
        group.alpha = 0f;
        if (shine != null) shine.enabled = false;
        gameObject.SetActive(false);
    }

    static bool Pressed => !SkipBox.HasKeys && (GameInput.AdvancePressed || GameInput.ClickPressed);

    IEnumerator Line(Talk talk, TalkLine line)
    {
        float scale = canvas.scaleFactor;
        words.text = HeroName.Fill(line.text);
        words.fontSize = 16f * Mathf.Max(1, Mathf.RoundToInt(scale * 4f / 3f)) / scale; // as large as in the talk box, whole screen pixels per dot
        words.maxVisibleCharacters = 0;
        paper.sizeDelta = new Vector2(Mathf.Ceil(words.GetPreferredValues(words.text).x / 2f) * 2f + Side * 2f, High);
        paper.gameObject.SetActive(true);
        Place();
        words.ForceMeshUpdate();
        var clip = Sfx.Recording(talk.id, line.number);
        if (clip != null) Sfx.Say(clip);
        yield return null; // the press that ended the last line

        int count = words.textInfo.characterCount;
        float timer = 0f;
        for (int shown = 0; shown < count;)
        {
            if (Pressed) break;
            for (timer += Time.unscaledDeltaTime; shown < count && timer >= Delay(shown);)
            {
                timer -= Delay(shown);
                words.maxVisibleCharacters = ++shown;
                if (clip == null && shown % LettersPerBlip == 1 && char.IsLetterOrDigit(words.textInfo.characterInfo[shown - 1].character)) Sfx.Play(line.person.sound);
            }
            yield return null;
        }
        words.maxVisibleCharacters = int.MaxValue;
        yield return null;
        while (!Pressed) yield return null;
        Sfx.Hush();
        Sfx.Play(Sound.Click);
    }

    // A short rest after the end of a sentence, as in the talk box.
    float Delay(int shown)
    {
        if (shown == 0) return SecondsPerChar;
        char c = words.textInfo.characterInfo[shown - 1].character;
        return c is '.' or '!' or '?' ? SecondsPerChar * 8f : c == ',' ? SecondsPerChar * 4f : SecondsPerChar;
    }

    IEnumerator Fade(float to)
    {
        while (!Mathf.Approximately(group.alpha, to))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, to, Time.unscaledDeltaTime / FadeTime);
            if (shine != null) { shine.enabled = group.alpha > 0f; shine.intensity = group.alpha * strength; }
            yield return null;
        }
    }

    void LateUpdate() => Place();

    // Over his head and wholly inside the picture; the tail stays on him.
    void Place()
    {
        if (canvas == null || Camera.main == null) return;
        Vector2 size = ((RectTransform)canvas.transform).rect.size, middle = OnCanvas(bright.position);
        dark.uvRect = new Rect(0.5f - middle.x / Spot.x, 0.5f - middle.y / Spot.y, size.x / Spot.x, size.y / Spot.y);
        if (head == null) return;
        Vector2 top = OnCanvas(new Vector3(head.bounds.center.x, head.bounds.max.y, 0f));
        float half = paper.sizeDelta.x / 2f, foot = tail.sizeDelta.y - 1f;
        float x = Mathf.Clamp(top.x, half + Rim, size.x - half - Rim), y = Mathf.Min(top.y + Above + foot, size.y - High - Rim);
        paper.anchoredPosition = new Vector2(Mathf.Round(x - half), Mathf.Round(y)); // its lower left corner
        tail.anchoredPosition = new Vector2(Mathf.Round(Mathf.Clamp(top.x - paper.anchoredPosition.x, 10f, half * 2f - 10f)), 1f);
    }

    Vector2 OnCanvas(Vector3 place) => (Vector2)Camera.main.WorldToScreenPoint(place) / canvas.scaleFactor;

    void Ready()
    {
        if (canvas != null) return;
        canvas = GetComponent<Canvas>();
        gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases(); // or the scale of the first line is not known yet
        // Clear in the middle, darker outside; its rim goes on past the picture.
        const int N = 64;
        spotlight = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float far = new Vector2(x + 0.5f - N / 2f, y + 0.5f - N / 2f).magnitude / (N / 2f);
                spotlight.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.95f, far))));
            }
        spotlight.Apply();
        dark.texture = spotlight;
    }

    void OnDestroy() { if (spotlight != null) Destroy(spotlight); }
}
