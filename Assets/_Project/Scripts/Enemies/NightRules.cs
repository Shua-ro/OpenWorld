using UnityEngine;

/// <summary>
/// Every number behind the night, in one place. Outside (places ticked <see cref="PlaceData.wildAtNight"/>) enemies are harder and drop
/// better things after dark; not while the story holds the night. Also the one tip that says so.
/// </summary>
public static class NightRules
{
    public const float Life = 2.5f, Damage = 2f;
    /// <summary>The chance of every row that isn't a mana stone.</summary>
    public const float Materials = 2f;
    /// <summary><see cref="LootRules.Nothing"/> at night. Low, so that the F stones that fill up stay as many as by day.</summary>
    public const float Nothing = 6f;
    // Which stone, when an enemy drops one. Same shape as LootRules.Stones.
    public static readonly (Grade grade, float share)[] Stones =
    {
        (Grade.F, 82f), (Grade.E, 16.5f), (Grade.D, 1.5f),
    };

    const string Told = "Tip_Night", Words = "Night: monsters are stronger and drop better loot";
    const float TipSeconds = 6f;

    static int frame = -1;
    static bool held;
    static float told;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { frame = -1; told = 0f; }

    /// <summary>The night is on in this place: dark, outside, and not a night of the story.</summary>
    public static bool IsWild(string zone) => DayClock.Dark > 0.5f && WorldPlaces.Find(zone)?.wildAtNight == true && !StoryHolds;

    // Story.Night goes through every part of the story: every enemy asks, so once a frame is enough.
    static bool StoryHolds
    {
        get
        {
            if (!Application.isPlaying) return Story.Night;
            if (frame != Time.frameCount) (frame, held) = (Time.frameCount, Story.Night);
            return held;
        }
    }

    /// <summary>Every frame, from <see cref="DayClock"/>: the tip, once per save.</summary>
    public static void Tell()
    {
        bool free = !GamePause.IsPaused && !Zones.Travelling && !StoryScene.Running && !RespawnManager.IsDying && !GameMenu.IsOpen
            && (DialogueSystem.Instance == null || !DialogueSystem.Instance.IsOpen)
            && (TipBox.Current == null || TipBox.Current == Words); // never over another tip
        if (!free || Zones.Current == null || StoryFlags.Has(Told) || !IsWild(Zones.Current))
        {
            if (TipBox.Current == Words) TipBox.Hide();
            return;
        }
        TipBox.Show(null, Words);
        if ((told += Time.deltaTime) < TipSeconds) return;
        told = 0f;
        StoryFlags.Set(Told);
        TipBox.Hide();
    }
}
