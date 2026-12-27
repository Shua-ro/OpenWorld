using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The one place that pauses and unpauses the game (Time.timeScale).
///
/// Anything that wants the game paused (a dialogue, the respawn screen, a menu)
/// calls Request(this), and Release(this) when it closes. The game only resumes
/// once nobody is asking for a pause any more, so closing one window can't
/// accidentally unpause another one that is still open.
/// </summary>
public static class GamePause
{
    static readonly HashSet<object> requests = new HashSet<object>();

    public static bool IsPaused => requests.Count > 0;

    static int endedFrame = -1;
    /// <summary>A pause ended this very frame: the key or click that closed the window must not do something in the world as well.</summary>
    public static bool JustEnded => endedFrame == Time.frameCount;

    static bool hitStop;

    /// <summary>A few frozen frames on a crit. Doesn't count as paused (input still buffers),
    /// and ending it never unpauses something that asked for a pause.</summary>
    public static void SetHitStop(bool on)
    {
        hitStop = on;
        Apply();
    }

    public static void Request(object owner)
    {
        requests.Add(owner);
        Apply();
    }

    public static void Release(object owner)
    {
        if (requests.Remove(owner) && requests.Count == 0) endedFrame = Time.frameCount;
        Apply();
    }

    /// <summary>Drop every pause request, e.g. right before loading another scene.</summary>
    public static void ReleaseAll()
    {
        requests.Clear();
        hitStop = false;
        Apply();
    }

    static void Apply()
    {
        Time.timeScale = IsPaused || hitStop ? 0f : 1f;
    }

    // Static fields survive between Play sessions when domain reload is off; start clean.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        requests.Clear();
        hitStop = false;
        endedFrame = -1;
    }
}
