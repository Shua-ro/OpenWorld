using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// The video of a new game: Zones plays it after an empty slot is picked and before the first zone loads. Play(path) shows any other one
/// the same way, without words of its own (the boss room, in DungeonStory).
/// The video is Resources/Prologue/Prologue_Clean.mp4 and has no words in it; they are drawn here (see PrologueLines).
/// Holding Esc skips it. If it is missing, broken or stuck, this is logged and the game goes on.
/// </summary>
public class Prologue : MonoBehaviour
{
    // What is said, and when (seconds of the video).
    static readonly (float from, float to, string text)[] PrologueLines =
    {
        (4.8f, 8.7f, "(Can't believe this game is shutting down.)"),
        (9.7f, 12.8f, "(One last run before goodbye.)"),
    };

    const string VideoPath = "Prologue/Prologue_Clean"; // in Resources
    const float LettersPerSecond = 30f;
    const float HoldToSkip = 1.2f, FadeOut = 0.5f, HintTime = 4f;
    const float GiveUpLoading = 10f, GiveUpPlaying = 5f; // a picture that stands still this long is broken

    static readonly Color TextColor = new Color32(232, 238, 244, 255), Outline = new Color32(8, 12, 20, 255), Quiet = new Color32(140, 140, 150, 255);

    /// <summary>True while it plays.</summary>
    public static bool Playing { get; private set; }

    CanvasScaler scaler;
    RawImage picture;
    Image black, bar;
    CanvasGroup hint;
    readonly List<TMP_Text> words = new List<TMP_Text>(); // the outline copies, then the line itself
    VideoPlayer player;
    RenderTexture texture;
    (float from, float to, string text)[] lines;
    bool seen, ended;
    string problem;
    long lastFrame = -1;
    float stuck, age, held, leaving = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Playing = false;

    /// <summary>Plays to the end, or until the player skips. The screen under it must be black.</summary>
    public static IEnumerator Play() => Play(VideoPath, PrologueLines);

    /// <summary>Another video from Resources. The game may be paused meanwhile.</summary>
    public static IEnumerator Play(string path) => Play(path, new (float, float, string)[0]);

    static IEnumerator Play(string path, (float from, float to, string text)[] lines)
    {
        Prologue show = null;
        Playing = true;
        // Caught: an error must never leave the player on a black screen.
        try
        {
            var film = Resources.Load<VideoClip>(path);
            if (film == null) Debug.LogWarning($"[Prologue] No video at Resources/{path}: skipped.");
            else
            {
                show = new GameObject("Prologue").AddComponent<Prologue>();
                show.lines = lines;
                show.Build(film);
            }
        }
        catch (Exception e) { Debug.LogException(e); Close(ref show); }

        while (show != null)
        {
            bool more;
            try { more = show.Step(); }
            catch (Exception e) { Debug.LogException(e); more = false; }
            if (!more) Close(ref show);
            else yield return null;
        }
        Playing = false;
        yield return Resources.UnloadUnusedAssets(); // the video
    }

    static void Close(ref Prologue show)
    {
        if (show != null) Destroy(show.gameObject);
        show = null;
    }

    void Build(VideoClip film)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30500; // above the black of ScreenFade
        scaler = gameObject.AddComponent<CanvasScaler>();

        Cover("Back", Color.black);

        // The picture and the words lie on a 480x270 board: one unit is one pixel of the video's art.
        var board = New("Board", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 270f));
        picture = board.gameObject.AddComponent<RawImage>();
        picture.enabled = false;

        var font = Array.Find(Resources.FindObjectsOfTypeAll<TMP_FontAsset>(), f => f.name.StartsWith("monogram"));
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                if (x != 0 || y != 0) words.Add(Text(board, font, new Vector2(0.5f, 0f), new Vector2(x, 22 + y), Outline, TextAlignmentOptions.Left));
        words.Add(Text(board, font, new Vector2(0.5f, 0f), new Vector2(0f, 22f), TextColor, TextAlignmentOptions.Left));

        var corner = New("Hint", board, new Vector2(1f, 0f), new Vector2(-6f, 4f), new Vector2(90f, 14f));
        hint = corner.gameObject.AddComponent<CanvasGroup>();
        hint.alpha = 0f;
        var label = Text(corner, font, new Vector2(1f, 0f), new Vector2(0f, 2f), Quiet, TextAlignmentOptions.BottomRight);
        label.text = "Hold Esc to skip";
        bar = New("Bar", corner, new Vector2(1f, 0f), Vector2.zero, new Vector2(90f, 1f)).gameObject.AddComponent<Image>();
        bar.color = Quiet;
        bar.rectTransform.localScale = new Vector3(0f, 1f, 1f);

        black = Cover("Black", Color.clear);

        texture = new RenderTexture((int)film.width, (int)film.height, 0) { filterMode = FilterMode.Point };
        picture.texture = texture;

        var sound = gameObject.AddComponent<AudioSource>(); // through the listener, so the volume setting counts
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;

        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.source = VideoSource.VideoClip;
        player.clip = film;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        player.controlledAudioTrackCount = 1;
        player.EnableAudioTrack(0, true);
        player.SetTargetAudioSource(0, sound);
        player.isLooping = false;
        if (GamePause.IsPaused) player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; // or it would stand still
        player.sendFrameReadyEvents = true;
        player.frameReady += (_, _) => seen = true;
        player.loopPointReached += _ => ended = true;
        player.errorReceived += (_, message) => problem = message;
        player.prepareCompleted += p => p.Play();
        player.Prepare();
    }

    // One frame. False = over.
    bool Step()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        scaler.scaleFactor = Mathf.Min(Screen.width / 480f, Screen.height / 270f);

        if (problem != null) { Debug.LogError($"[Prologue] The video can't be played: {problem}"); return false; }

        if (ended || leaving >= 0f)
        {
            leaving = Mathf.Max(leaving, 0f) + dt;
            float gone = Mathf.Clamp01(leaving / FadeOut);
            black.color = new Color(0f, 0f, 0f, gone);
            player.GetTargetAudioSource(0).volume = 1f - gone;
            return gone < 1f;
        }

        // The old black stays until there is a real frame to show.
        if (seen) picture.enabled = true;
        if (player.frame != lastFrame) { lastFrame = player.frame; stuck = 0f; }
        else stuck += dt;
        if (stuck > (seen ? GiveUpPlaying : GiveUpLoading)) { Debug.LogError("[Prologue] The video stands still: skipped."); return false; }

        DrawLine(seen ? (float)player.time : 0f);

        bool holding = GameInput.CancelHeld;
        held = holding ? held + dt : 0f;
        age += dt;
        hint.alpha = Mathf.MoveTowards(hint.alpha, holding || age < HintTime ? 1f : 0f, dt * 3f);
        bar.rectTransform.localScale = new Vector3(Mathf.Clamp01(held / HoldToSkip), 1f, 1f);
        if (held >= HoldToSkip) leaving = 0f;
        return true;
    }

    void DrawLine(float time)
    {
        var line = Array.Find(lines, l => time >= l.from && time < l.to);
        string text = line.text ?? "";
        int letters = Mathf.FloorToInt((time - line.from) * LettersPerSecond);
        foreach (var t in words)
        {
            if (t.text != text)
            {
                t.text = text;
                // Centred as a whole, typed from the left.
                t.rectTransform.sizeDelta = new Vector2(t.GetPreferredValues(text).x, 16f);
            }
            t.maxVisibleCharacters = letters;
        }
    }

    void OnDestroy()
    {
        if (player != null) { player.Stop(); player.targetTexture = null; }
        if (texture != null) { texture.Release(); Destroy(texture); }
    }

    static RectTransform New(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = at;
        r.sizeDelta = size;
        return r;
    }

    Image Cover(string name, Color color)
    {
        var r = New(name, transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        var image = r.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    static TMP_Text Text(RectTransform parent, TMP_FontAsset font, Vector2 anchor, Vector2 at, Color color, TextAlignmentOptions align)
    {
        var t = New("Text", parent, anchor, at, new Vector2(90f, 16f)).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = 16f;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.text = "";
        return t;
    }
}
