using System.Linq;
using UnityEngine;

/// <summary>
/// The name the player gave the hero. Asked by a dialogue line with askName, saved per slot.
/// Only plain letters, so it can never break a text (no TextMeshPro tags) and the pixel font has them all.
/// </summary>
public static class HeroName
{
    public const int MaxLength = 12;

    /// <summary>Empty until he has said it, and in saves from before there were names.</summary>
    public static string Value { get; private set; } = "";
    public static bool Known => Value != "";

    /// <summary>The name above his lines.</summary>
    public static string Speaker => Known ? Value : "You";

    public static bool CanUse(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

    /// <summary>What is left of a name that may come from an edited or older save file.</summary>
    public static string Clean(string name) => new string((name ?? "").Where(CanUse).Take(MaxLength).ToArray());

    public static void Set(string name) => Value = Clean(name);

    /// <summary>Puts his name where a line says {name}.</summary>
    public static string Fill(string text) => text?.Replace("{name}", Known ? Value : "Swordsman");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Value = "";
}
