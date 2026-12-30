using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Which quests the player has and how far he is, worked out from <see cref="StoryFlags"/> every time one is set.
/// Nothing of it is saved: the flags are, so an old save is on the right step by itself and nothing is ever done twice.
/// The events are for what happens NOW. Loading a game raises only <see cref="Loaded"/>, so a reward or sound can hang on the others.
/// </summary>
public static class Quests
{
    public class Progress
    {
        public QuestData quest;
        public int step;  // the one he is on
        public int done;  // goals of it that are done
        public QuestData.Step Step => quest.steps[step];
    }

    public static event Action<QuestData> Started, Finished;
    /// <summary>A goal of this step is done; it may have been the last one.</summary>
    public static event Action<QuestData, int> GoalDone;
    public static event Action<QuestData, int> StepDone;
    /// <summary>A game was loaded, or a new one begins.</summary>
    public static event Action Loaded;
    /// <summary>Another quest is followed, or none.</summary>
    public static event Action FollowChanged;

    static QuestData[] all = Array.Empty<QuestData>();
    static List<Progress> active = new List<Progress>();
    static readonly HashSet<QuestData> unseen = new HashSet<QuestData>();

    static string followed = "";

    /// <summary>The one quest he follows, or null. Its id is in the save file.</summary>
    public static Progress Followed => followed == "" ? null : active.Find(p => p.quest.id == followed);
    public static string FollowedId => followed;

    /// <summary>Follow this one; null = follow none.</summary>
    public static void Follow(QuestData quest)
    {
        string id = quest != null && Find(quest) != null ? quest.id : "";
        if (id == followed) return;
        followed = id;
        FollowChanged?.Invoke();
        SaveGame.Instance?.Soon();
    }

    /// <summary>From the save file, after the flags. An id that is unknown or no longer open counts as none.</summary>
    public static void LoadFollowed(string id)
    {
        followed = active.Exists(p => p.quest.id == id) ? id : "";
        FollowChanged?.Invoke();
    }

    /// <summary>Those he is done with, or that the story took off after he had done something of them. The later in the story first, main before sub.</summary>
    public static IEnumerable<QuestData> Over => all.Where(q => HasStarted(q) && Find(q) == null && StepOf(q) > 0)
        .OrderBy(q => q.kind).ThenByDescending(q => q.order);

    /// <summary>How many steps of it are done.</summary>
    public static int StepsDone(QuestData quest) => StepOf(quest);

    /// <summary>What he has to do now, the most important first.</summary>
    public static IReadOnlyList<Progress> Active => active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        Started = Finished = null;
        GoalDone = StepDone = null;
        Loaded = null;
        FollowChanged = null;
        doorsOf = null;
        Watch();
        QuestTracker.Make();
    }

    /// <summary>Reads the quests and follows the story flags from here on. The game does it by itself; the tests call it.</summary>
    public static void Watch()
    {
        unseen.Clear();
        followed = "";
        all = Resources.LoadAll<QuestData>("Quests").Where(q => q.steps.Length > 0)
            .OrderBy(q => q.kind).ThenBy(q => q.order).ThenBy(q => q.id, StringComparer.Ordinal).ToArray();
        active = Work();
        StoryFlags.Changed -= OnFlag;
        StoryFlags.Changed += OnFlag;
        StoryFlags.Loaded -= OnLoaded;
        StoryFlags.Loaded += OnLoaded;
    }

    /// <summary>It started during play and he has not been shown that yet. Never one that came with a loaded game, and not a next step.</summary>
    public static bool IsNew(QuestData quest) => unseen.Contains(quest);

    /// <summary>He has seen it come (the glint of the list has run).</summary>
    public static void Seen(QuestData quest) => unseen.Remove(quest);

    public static Progress Find(QuestData quest) => active.Find(p => p.quest == quest);

    public static bool HasStarted(QuestData quest) => quest.startsWith.All(StoryFlags.Has);

    public static bool IsFinished(QuestData quest) => HasStarted(quest) && StepOf(quest) == quest.steps.Length;

    static bool IsDone(QuestData.Step step) => step.goals.Length > 0 && step.goals.All(g => StoryFlags.Has(g.flag));

    // The one after the last that is done. So a step that came into a quest later never sends an old save back.
    static int StepOf(QuestData quest)
    {
        for (int i = quest.steps.Length; i > 0; i--)
            if (IsDone(quest.steps[i - 1])) return i;
        return 0;
    }

    static List<Progress> Work()
    {
        var now = new List<Progress>();
        foreach (var q in all)
        {
            if (!HasStarted(q) || q.endsWith.Any(StoryFlags.Has)) continue;
            int step = StepOf(q);
            if (step < q.steps.Length) now.Add(new Progress { quest = q, step = step, done = DoneOf(q.steps[step]) });
        }
        return now;
    }

    static int DoneOf(QuestData.Step step) => step.goals.Length == 1 && step.goals[0].count > 1
        ? Counted(step.goals[0]) : step.goals.Count(g => StoryFlags.Has(g.flag));

    // Kept as flags "flag#1", "flag#2"..., the last one is the flag itself: so it is saved like everything else.
    static int Counted(QuestData.Goal goal)
    {
        if (StoryFlags.Has(goal.flag)) return goal.count;
        int n = 0;
        while (n + 1 < goal.count && StoryFlags.Has($"{goal.flag}#{n + 1}")) n++;
        return n;
    }

    /// <summary>One more of a goal that counts. Only while its step is the one he is on.</summary>
    public static void Count(string flag)
    {
        var goal = active.SelectMany(p => p.Step.goals).FirstOrDefault(g => g.flag == flag && g.count > 1);
        if (goal == null || StoryFlags.Has(flag)) return;
        int n = Counted(goal) + 1;
        StoryFlags.Set(n >= goal.count ? flag : $"{flag}#{n}");
    }

    static void OnLoaded()
    {
        active = Work();
        followed = ""; // the save file says which, see LoadFollowed
        unseen.Clear();
        Loaded?.Invoke();
    }

    static void OnFlag(string flag)
    {
        var before = active;
        active = Work(); // first, so whoever is told sees how things are now
        unseen.RemoveWhere(q => Find(q) == null);
        if (followed != "" && Followed == null) followed = ""; // finished, or the story took it off
        foreach (var now in active)
            if (!before.Exists(p => p.quest == now.quest)) unseen.Add(now.quest);
        foreach (var was in before)
        {
            var now = Find(was.quest);
            bool finished = now == null && IsFinished(was.quest);
            if (now == null && !finished) continue; // the story has moved on
            int step = finished ? was.quest.steps.Length : now.step;
            if (step > was.step || (step == was.step && now.done > was.done)) GoalDone?.Invoke(was.quest, was.step);
            for (int i = was.step; i < step; i++) StepDone?.Invoke(was.quest, i);
            if (finished) Finished?.Invoke(was.quest);
        }
        foreach (var now in active)
            if (!before.Exists(p => p.quest == now.quest)) Started?.Invoke(now.quest);
    }

    // ------------------------------------------------------------ where to go

    static readonly List<Door> doors = new List<Door>();
    static string doorsOf;

    /// <summary>Where the arrow for this goal points now, or nothing.</summary>
    public static Vector2? PlaceOf(QuestData.Goal goal)
    {
        if (string.IsNullOrEmpty(goal.target) || Zones.Current == null) return null;
        if (string.IsNullOrEmpty(goal.scene) || goal.scene == Zones.Current)
        {
            var target = QuestTarget.Find(goal.target);
            return target != null ? target.Tip : null;
        }
        if (doorsOf != Zones.Current || doors.Exists(d => d == null))
        {
            doorsOf = Zones.Current;
            doors.Clear();
            doors.AddRange(UnityEngine.Object.FindObjectsByType<Door>());
        }
        foreach (var d in doors)
            if (d.zone == goal.scene && !d.IsShut) return d.Tip;
        return null;
    }
}
