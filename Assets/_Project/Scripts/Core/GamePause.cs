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

    public static void Request(object owner)
    {
        requests.Add(owner);
        Apply();
    }

    public static void Release(object owner)
    {
        requests.Remove(owner);
        Apply();
    }

    /// <summary>Drop every pause request, e.g. right before loading another scene.</summary>
    public static void ReleaseAll()
    {
        requests.Clear();
        Apply();
    }

    static void Apply()
    {
        Time.timeScale = IsPaused ? 0f : 1f;
    }

    // Static fields survive between Play sessions when domain reload is off; start clean.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        requests.Clear();
    }
}
