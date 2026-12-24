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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Running = false;

    protected static Player Hero => Player.Instance;

    readonly List<CanvasGroup> hud = new List<CanvasGroup>();
    Camera lens; // while it moves in
    PixelPerfectCamera pixels;
    float lensSize;

    // ------------------------------------------------------------ waiting

    protected static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

    protected static IEnumerator Say(DialogueData talk)
    {
        while (DialogueSystem.Instance.IsOpen) yield return null;
        DialogueSystem.Instance.StartDialogue(talk, "", null);
        while (DialogueSystem.Instance.IsOpen) yield return null;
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
