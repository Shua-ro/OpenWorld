using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// What every scene that plays by itself needs: conversations that can be waited for, the hidden HUD, the camera moving in,
/// and <see cref="Running"/>, which takes walking, attacking, the bag, menus and altars away from the player.
/// </summary>
public abstract class StoryScene : MonoBehaviour
{
    /// <summary>A part that plays by itself: no bag, no menus, no control.</summary>
    public static bool Running { get; protected set; }

    /// <summary>Above 0 the player walks him, this many tiles a second, and can do nothing else: no sprint, dash, sword, bag or altar.
    /// The pause menu works.</summary>
    public static float Stroll { get; protected set; }

    /// <summary>The player has no control, or only walks.</summary>
    public static bool HandsOff => Running || Stroll > 0f;

    /// <summary>The townspeople go on walking although a scene plays.</summary>
    public static bool PeopleWalk { get; protected set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Running = PeopleWalk = false; Stroll = 0f; }

    protected static Player Hero => Player.Instance;

    readonly List<CanvasGroup> hud = new List<CanvasGroup>();
    Camera lens; // while it moves in
    PixelPerfectCamera pixels;
    float lensSize;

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

    /// <summary>onLine: told the number of each line when it comes, for poses that go with the words. who: a speaker without a face, for the bubble.</summary>
    protected static IEnumerator Say(DialogueData talk, Action<int> onLine = null, Transform who = null)
    {
        while (DialogueSystem.Instance.IsOpen) yield return null;
        DialogueSystem.Instance.StartDialogue(talk, "", null, who);
        for (int told = -1; DialogueSystem.Instance.IsOpen;)
        {
            if (told != DialogueSystem.Instance.Line) onLine?.Invoke(told = DialogueSystem.Instance.Line);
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
