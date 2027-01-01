using System;
using UnityEngine;

/// <summary>
/// The time and the date: 30 real minutes for a whole day. It is light from about 5:30 to 20:30, with an hour of dawn and of dusk (75 real seconds each).
/// It runs in every zone while the game is played, and stands still in menus, talks, story scenes and while travelling.
/// While a part of the story holds the night ("time: night" in its list, <see cref="Story.Night"/>) the clock waits; if it was still day, it goes to 21:00 first.
/// <see cref="Town"/>, <see cref="ClearingScene"/> and the rooms read <see cref="Dark"/>, the screen shows it in <see cref="DateBox"/>. What waits for a date
/// (a choice of a hero, a part of the story, a talk) asks <see cref="Today"/> or hears <see cref="DayStarted"/>; in the text files: "when: date >= Jan 29". Zones adds this component.
/// </summary>
public class DayClock : MonoBehaviour
{
    public const float WholeDay = 24f * 60f; // game minutes
    public const float RealSeconds = 30f * 60f; // for a whole day
    const float Dawn = 5.5f * 60f, Dusk = 20.5f * 60f, Change = 60f; // the middle of each, and how long it takes
    /// <summary>When he gets up.</summary>
    public const float Morning = 6f * 60f;
    /// <summary>Where the clock waits while the story holds the night.</summary>
    public const float Evening = 21f * 60f;

    /// <summary>A new game: he wakes in the clearing on January 4, in the evening.</summary>
    public static readonly GameDate FirstDay = new GameDate(1, 1, 4);

    /// <summary>A new day has begun: midnight went by, or he slept past it. Every day comes exactly once. Not raised when a game is loaded.</summary>
    public static event Action<GameDate> DayStarted;

    public static GameDate Today { get; private set; } = FirstDay;
    /// <summary>Game minutes since midnight, 0 to 1440.</summary>
    public static float Minute { get; private set; } = Evening;
    /// <summary>0 to 23.</summary>
    public static int Hour => (int)(Minute / 60f);

    /// <summary>0 = day, 1 = night, in between at dusk and dawn.</summary>
    public static float Dark => Minute < WholeDay / 2f
        ? 1f - Mathf.SmoothStep(0f, 1f, (Minute - Dawn) / Change + 0.5f)
        : Mathf.SmoothStep(0f, 1f, (Minute - Dusk) / Change + 0.5f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { DayStarted = null; Set(FirstDay, Evening); }

    /// <summary>A loaded game, or the start of a new one.</summary>
    public static void Set(GameDate day, float minute)
    {
        Today = day;
        Minute = Mathf.Repeat(minute, WholeDay);
    }

    /// <summary>Game minutes go by.</summary>
    public static void Pass(float minutes)
    {
        Minute += minutes;
        while (Minute >= WholeDay)
        {
            Minute -= WholeDay;
            Today = Today.Next();
            DayStarted?.Invoke(Today);
        }
    }

    /// <summary>On to the next 6:00: after midnight that is the same day.</summary>
    public static void Sleep()
    {
        Pass(Minute < Morning ? Morning - Minute : WholeDay - Minute + Morning);
        Minute = Morning; // exactly
    }

    void Awake() => Set(FirstDay, Evening); // also after going back to the title

    void Update()
    {
        NightRules.Tell();
        if (GamePause.IsPaused || Zones.Travelling || Zones.Current == null || StoryScene.Running) return;
        if (!Story.Night) Pass(Time.deltaTime * WholeDay / RealSeconds);
        else if (Dark < 1f) Pass(Mathf.Repeat(Evening - Minute, WholeDay));
    }
}
