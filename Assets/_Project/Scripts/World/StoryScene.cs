using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// What every scene that plays by itself needs: conversations that can be waited for, the hidden HUD, the camera moving in,
/// and <see cref="Running"/>, which takes walking, attacking, the bag, menus and altars away from the player.
/// </summary>
public abstract class StoryScene : MonoBehaviour
{
    /// <summary>A part that plays by itself: no bag, no menus, no control.</summary>
    public static bool Running { get; protected set; }

    /// <summary>Above 0 the player walks him, this many tiles a second, and can do nothing else: no dash, sword, bag or altar.
    /// The pause menu works.</summary>
    public static float Stroll { get; protected set; }

    /// <summary>The player has no control, or only walks.</summary>
    public static bool HandsOff => Running || Stroll > 0f || WaveLesson.Coming || WaveLesson.Frozen;

    /// <summary>The townspeople go on walking although a scene plays.</summary>
    public static bool PeopleWalk { get; protected set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Running = PeopleWalk = false; Stroll = 0f; }

    protected static Player Hero => Player.Instance;

    readonly List<CanvasGroup> hud = new List<CanvasGroup>();
    Camera lens; // while it moves in
    PixelPerfectCamera pixels;
    float lensSize;

    // ------------------------------------------------------------ beginning and end

    /// <summary>First thing in Start: waits until the zone is there and he is in it. whileBlack: done every frame until then, while the screen is still
    /// black, to put him where the scene begins.</summary>
    protected static IEnumerator Arrival(Action whileBlack = null)
    {
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null) whileBlack?.Invoke();
            yield return null;
        }
    }

    /// <summary>Nothing else is going on: no pause, death, talk or journey. Ask before something begins by itself or by a key.</summary>
    protected static bool NothingElse => Hero != null && DialogueSystem.Instance != null && !DialogueSystem.Instance.IsOpen && !GamePause.IsPaused
        && !RespawnManager.IsDying && !Zones.Travelling;

    /// <summary>Last thing of every scene, and in OnDestroy: he stands, the HUD is back and the player has control.</summary>
    protected void GiveControl()
    {
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Stroll = 0f;
        Running = false;
    }

    // ------------------------------------------------------------ waiting

    protected static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

    /// <summary>A silence that belongs to the story. A key doesn't skip it, but isn't lost either: at the most it makes it half as long.</summary>
    protected static IEnumerator Silence(float seconds)
    {
        bool pressed = false;
        yield return null; // the press that closed the box
        for (float t = 0f; t < (pressed ? seconds / 2f : seconds); t += Time.unscaledDeltaTime)
        {
            pressed |= GameInput.AdvancePressed || GameInput.ClickPressed;
            yield return null;
        }
    }

    /// <summary>Plays a talk (<see cref="Talks"/>) and waits for its end. onMark: told every @mark of the talk together with the line after it, for
    /// poses that go with the words. who: a speaker without a face, for the bubble.</summary>
    protected static IEnumerator Say(string id, Action<string> onMark = null, Transform who = null)
    {
        var box = DialogueSystem.Instance;
        while (box.IsOpen) yield return null;
        var talk = Talks.Pick(id);
        if (talk == null) { Debug.LogError($"[Talks] Nothing to play for \"{id}\"."); yield break; }
        box.StartDialogue(talk, who);
        for (int told = -1; box.IsOpen;)
        {
            if (told != box.Shown)
            {
                told = box.Shown;
                if (onMark != null) foreach (string mark in box.Marks.ToArray()) onMark(mark);
            }
            yield return null;
        }
    }

    protected static IEnumerator WalkHero(Vector2 to, float speed)
    {
        float left = Vector2.Distance(Hero.transform.position, to) / speed * 1.5f + 1f;
        while (true)
        {
            Vector2 d = to - (Vector2)Hero.transform.position;
            if (d.magnitude < 0.05f) yield break;
            if ((left -= Time.deltaTime) < 0f) { Waypoint.MovePlayer(to); yield break; } // something stands in his way: never stuck
            Hero.Movement.Lead(d / 0.12f, speed); // slower over the last bit
            yield return null;
        }
    }

    // Runs it to the end. An error inside stops only the part itself, so what comes after always happens.
    protected static IEnumerator Careful(IEnumerator part)
    {
        var inside = new Stack<IEnumerator>();
        inside.Push(part);
        while (inside.Count > 0)
        {
            bool more;
            try { more = inside.Peek().MoveNext(); }
            catch (Exception e) { Debug.LogException(e); yield break; }
            if (!more) inside.Pop();
            else if (inside.Peek().Current is IEnumerator deeper) inside.Push(deeper);
            else yield return inside.Peek().Current;
        }
    }

    // ------------------------------------------------------------ skipping

    /// <summary>The player left out the last Skippable part. The screen is black then: put everything where that part would have
    /// left it, and fade in again.</summary>
    protected bool Skipped { get; private set; }

    readonly List<Coroutine> beside = new List<Coroutine>();

    /// <summary>Like Careful, but Esc asks whether to skip it (<see cref="SkipBox"/>). summary: the id of the talk with what he misses, in two or three sentences.
    /// black: false = only the words are cut, the picture stays as it is. costs: whose affinity is lost by skipping (an <see cref="AffinityData"/> id).
    /// scene: its own name if it counts for itself, whatever he skipped before (<see cref="Affinity.SkippedFlag"/>).</summary>
    protected IEnumerator Skippable(IEnumerator part, string summary, bool black = true, string costs = null, string scene = null)
    {
        var person = costs == null ? null : Affinity.Find(costs);
        Skipped = false;
        beside.Clear();
        SkipBox.Offer(this, Talks.Words(summary), person, person != null && StoryFlags.Has(Affinity.SkippedFlag(person.id, scene)));
        var run = Held(part);
        while (!SkipBox.Accepted && run.MoveNext()) yield return run.Current;
        Skipped = SkipBox.Accepted;
        SkipBox.Withdraw();
        if (!Skipped) yield break;
        if (person != null) StoryFlags.Set(Affinity.SkippedFlag(person.id, scene));
        foreach (var one in beside) if (one != null) StopCoroutine(one);
        if (DialogueSystem.Instance.IsOpen) DialogueSystem.Instance.QuitDialogue();
        if (Hero != null) Hero.Movement.Lead(Vector2.zero);
        if (!black) yield break;
        yield return ScreenFade.To(1f, 0.35f);
        DialogueSystem.Instance.CloseNow();
        if (glimpse != null) Destroy(glimpse);
    }

    /// <summary>Something that happens at the same time in a Skippable part. Instead of StartCoroutine, or skipping would not stop it.</summary>
    protected void Beside(IEnumerator part) => beside.Add(StartCoroutine(Held(part)));

    // Stands still while the player is asked.
    static IEnumerator Held(IEnumerator part)
    {
        var run = Careful(part);
        while (true)
        {
            while (SkipBox.IsOpen) yield return null;
            if (SkipBox.Accepted || !run.MoveNext()) yield break;
            yield return run.Current;
        }
    }

    // ------------------------------------------------------------ a view of somewhere else

    GameObject glimpse;

    /// <summary>What he sees for a moment: a picture over the whole screen, softly in and out. seconds = how long it stands still.</summary>
    protected IEnumerator Glimpse(Sprite view, float seconds, float fade = 0.6f)
        => view == null ? Film(null, null, fade) : Film(new[] { view }, new[] { fade * 2f + seconds }, fade);

    /// <summary>Like <see cref="Glimpse"/>, with pictures that follow each other without a blend. seconds: how long each one stands,
    /// the fades included. No pictures: nothing happens.</summary>
    protected IEnumerator Film(Sprite[] frames, float[] seconds, float fade = 0.6f)
    {
        if (frames == null || frames.Length == 0) yield break;
        var canvas = new GameObject("Glimpse").AddComponent<Canvas>();
        glimpse = canvas.gameObject;
        canvas.transform.SetParent(transform, false); // gone with the scene, whatever happens
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300; // over the HUD, under the tips and the black of ScreenFade
        var picture = new GameObject("View").AddComponent<Image>();
        picture.transform.SetParent(canvas.transform, false);
        picture.sprite = frames[0];
        picture.raycastTarget = false;
        var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = frames[0].rect.width / frames[0].rect.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        float all = 0f;
        foreach (float one in seconds) all += one;
        int shown = 0;
        for (float t = 0f, next = seconds[0]; t < all; t += Time.unscaledDeltaTime)
        {
            while (t >= next && shown < frames.Length - 1)
            {
                picture.sprite = frames[++shown];
                next += seconds[shown];
            }
            picture.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Min(t, all - t) / fade));
            yield return null;
        }
        Destroy(canvas.gameObject);
    }

    // ------------------------------------------------------------ the HUD

    // Every frame: the conversation box brings the HUD back whenever it closes.
    protected void HideHud()
    {
        if (hud.Count == 0 && DialogueSystem.Instance != null) hud.AddRange(DialogueSystem.Instance.hideWhileTalking);
        foreach (var g in hud) if (g != null) { g.alpha = 0f; g.blocksRaycasts = false; }
    }

    protected void ShowHud()
    {
        foreach (var g in hud) if (g != null) { g.alpha = 1f; g.blocksRaycasts = true; }
        hud.Clear();
    }

    // ------------------------------------------------------------ the camera

    // It moves in a little on the hero. The pixel-perfect camera only knows whole steps, so it rests meanwhile.
    protected IEnumerator PushIn(float seconds, float to = 0.86f)
    {
        lens = Camera.main;
        if (lens == null) yield break;
        lensSize = lens.orthographicSize;
        pixels = lens.GetComponent<PixelPerfectCamera>();
        if (pixels != null) pixels.enabled = false;
        for (float t = 0f; t < seconds && lens != null; t += Time.unscaledDeltaTime)
        {
            lens.orthographicSize = lensSize * Mathf.Lerp(1f, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
    }

    protected void LetGoOfCamera()
    {
        if (lens == null) return;
        lens.orthographicSize = lensSize;
        if (pixels != null) pixels.enabled = true;
        lens = null;
    }
}
