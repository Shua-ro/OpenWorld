using System;
using System.Collections.Generic;

/// <summary>
/// Global story flags (e.g. "MageDefendedCity"). Set by dialogue choices and,
/// later, by AI hero choices. Not saved yet: add to Save/Load when it exists.
/// </summary>
public static class StoryFlags
{
    static readonly HashSet<string> flags = new HashSet<string>();
    public static event Action<string> Changed;

    public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    public static void Set(string flag)
    {
        if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;
        Changed?.Invoke(flag);
    }

    public static void Clear(string flag) { if (flags.Remove(flag)) Changed?.Invoke(flag); }
}
