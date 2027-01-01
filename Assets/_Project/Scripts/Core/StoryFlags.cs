using System;
using System.Collections.Generic;

/// <summary>
/// Global story flags (e.g. "MageDefendedCity"). Set by dialogue choices and,
/// later, by AI hero choices. Saved with the game.
/// </summary>
public static class StoryFlags
{
    static readonly HashSet<string> flags = new HashSet<string>();
    public static event Action<string> Changed;
    /// <summary>All of them were replaced at once: a game was loaded, or a new one begins.</summary>
    public static event Action Loaded;

    // Fresh flags every time Play starts (also when domain reload is off).
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { flags.Clear(); Early.Clear(); Changed = null; Loaded = null; }

    /// <summary>Every flag that is set, for the save file.</summary>
    public static List<string> All() => new List<string>(flags);

    /// <summary>Exactly these flags (a loaded game, or none for a new one). Changed is not raised for them, only Loaded: nothing happened, it is only known again.</summary>
    public static void Load(IEnumerable<string> saved)
    {
        flags.Clear();
        Early.Clear();
        if (saved != null) flags.UnionWith(saved);
        Loaded?.Invoke();
    }

    public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    /// <summary>While a scene plays: flags that count already for how people look (<see cref="Shown"/>), although they are only set at its end. Never saved.</summary>
    public static readonly HashSet<string> Early = new HashSet<string>();
    /// <summary>For pictures: it is set, or the scene that plays is about to set it.</summary>
    public static bool Shown(string flag) => Has(flag) || Early.Contains(flag);

    /// <summary>How many flags begin like this.</summary>
    public static int CountOf(string beginning)
    {
        int count = 0;
        foreach (string flag in flags) if (flag.StartsWith(beginning, StringComparison.Ordinal)) count++;
        return count;
    }

    public static void Set(string flag)
    {
        if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;
        Changed?.Invoke(flag);
    }

    public static void Clear(string flag) { if (flags.Remove(flag)) Changed?.Invoke(flag); }
}
