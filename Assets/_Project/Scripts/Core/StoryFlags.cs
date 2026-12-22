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

    // Fresh flags every time Play starts (also when domain reload is off).
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { flags.Clear(); Changed = null; }

    /// <summary>Every flag that is set, for the save file.</summary>
    public static List<string> All() => new List<string>(flags);

    /// <summary>Exactly these flags (a loaded game, or none for a new one). Tells nobody: no zone is loaded yet.</summary>
    public static void Load(IEnumerable<string> saved)
    {
        flags.Clear();
        if (saved != null) flags.UnionWith(saved);
    }

    public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    public static void Set(string flag)
    {
        if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;
        Changed?.Invoke(flag);
    }

    public static void Clear(string flag) { if (flags.Remove(flag)) Changed?.Invoke(flag); }
}
