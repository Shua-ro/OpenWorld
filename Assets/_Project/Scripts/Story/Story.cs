using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Which part of the story is due. The list is text: Story/Resources/Story, one small file per chapter; how to write one: Tools/Story_System/RULES.md.
/// Everything is worked out from <see cref="StoryFlags"/> when somebody asks, like the quests: nothing of it is saved, and nothing here ever sets a flag.
/// </summary>
public static class Story
{
    static List<StoryPart> parts;
    static Dictionary<string, StoryPart> byId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Forget();

    /// <summary>Reads the files again when somebody asks: one was changed.</summary>
    public static void Forget() => parts = null;

    /// <summary>All parts, chapter by chapter in the order of the files.</summary>
    public static IReadOnlyList<StoryPart> Parts
    {
        get
        {
            if (parts != null) return parts;
            var problems = new List<string>();
            var read = StoryParser.Read(Resources.LoadAll<TextAsset>("Story").OrderBy(f => f.name, StringComparer.Ordinal).Select(f => (f.name, f.text)), problems);
            foreach (string p in problems) Debug.LogError("[Story] " + p);
            byId = read.GroupBy(p => p.id).ToDictionary(g => g.Key, g => g.First());
            return parts = read;
        }
    }

    /// <summary>Null, and an error in the Console, if it doesn't exist.</summary>
    public static StoryPart Find(string id)
    {
        if (Parts != null && byId.TryGetValue(id, out var part)) return part;
        Debug.LogError($"[Story] There is no part \"{id}\".");
        return null;
    }

    /// <summary>It is this part's turn: what comes before is over, its conditions hold, and it isn't over itself.</summary>
    public static bool IsDue(string id) => Find(id) is { } part && part.IsDue;

    /// <summary>It is over.</summary>
    public static bool IsDone(string id) => Find(id) is { } part && part.IsDone;

    /// <summary>The story holds the night: it is dark wherever he is and <see cref="DayClock"/> stands still.</summary>
    public static bool Night
    {
        get
        {
            foreach (var part in Parts) if (part.night && !StoryFlags.Has(part.nightUntil) && part.IsDue) return true;
            return false;
        }
    }
}

/// <summary>One entry of the list.</summary>
public class StoryPart
{
    public const string Start = "start"; // after: start = a new game

    public string id, words, file;
    public int source;                    // its line in the file, for messages
    public readonly List<string> after = new();  // one of them is enough
    public readonly List<StoryPart> before = new(); // the same, found
    public readonly List<Condition> when = new();   // all of them
    public string zone, fromZone;
    public Vector2 at, from;              // where Start From puts the hero; "from" if he comes from another zone
    public bool night, timed;             // timed: "time:" was written
    public string nightUntil;             // a flag that ends the night early
    public string plays, near;            // a scene script or the id of a talk; near: a QuestTarget where the talk begins
    public string done;                   // the flag that says it is over
    public readonly List<string> flags = new();  // others set on the way

    public bool PlaysTalk => plays != null && plays.Contains('_');
    public bool IsDone => StoryFlags.Has(done);

    public bool IsDue
    {
        get
        {
            if (IsDone) return false;
            foreach (var c in when) if (!c.Holds) return false;
            if (after.Contains(Start)) return true;
            foreach (var p in before) if (p.IsDone) return true;
            return false;
        }
    }
}
