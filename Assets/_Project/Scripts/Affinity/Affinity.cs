using System;
using System.Linq;
using UnityEngine;

/// <summary>
/// How close the hero is to each person, worked out from <see cref="StoryFlags"/> like the quests: nothing extra is saved and nothing
/// counts twice. Points never go down. New person or reward: only the <see cref="AffinityData"/> asset.
/// </summary>
public static class Affinity
{
    public const string Elda = "Elda";

    public static AffinityData[] All { get; private set; } = Array.Empty<AffinityData>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        All = Resources.LoadAll<AffinityData>("Affinity").OrderBy(a => a.id, StringComparer.Ordinal).ToArray();
        StoryFlags.Changed += OnFlag; // StoryFlags has emptied its list before this
        StoryFlags.Loaded += MarkSteps;
    }

    public static AffinityData Find(string id) => Array.Find(All, a => a.id == id);

    public static int Of(AffinityData person) => person.rewards.Where(r => StoryFlags.Has(r.flag)).Sum(r => r.points);
    public static int Of(string id) => Find(id) is { } person ? Of(person) : 0;

    /// <summary>The step he is on with that many points.</summary>
    public static int StepAt(AffinityData person, int points)
    {
        int step = 0;
        for (int i = 0; i < person.steps.Length; i++) if (points >= person.steps[i].points) step = i;
        return step;
    }

    /// <summary>He skipped a talk that counts: what those talks give is gone. scene: a later scene that counts for itself, like "Ride"; null = the first evening.</summary>
    public static string SkippedFlag(string id, string scene = null) => $"Affinity_{id}{(scene == null ? "" : "_" + scene)}_Skipped";
    /// <summary>He saw all the talks that count, of that evening or of that scene.</summary>
    public static string ListenedFlag(string id, string scene = null) => $"Affinity_{id}{(scene == null ? "" : "_" + scene)}_Listened";
    public static string StepFlag(string id, string step) => $"Affinity_{id}_{step}";

    static void OnFlag(string flag)
    {
        if (!StoryFlags.Has(flag)) return;
        foreach (var person in All)
        {
            int gained = person.rewards.Where(r => r.flag == flag).Sum(r => r.points);
            if (gained > 0) GainBox.Affinity(person, Of(person) - gained, gained);
        }
        MarkSteps();
    }

    static void MarkSteps()
    {
        foreach (var person in All)
        {
            int points = Of(person);
            foreach (var step in person.steps)
                if (step.points > 0 && points >= step.points) StoryFlags.Set(StepFlag(person.id, step.name));
        }
    }
}
