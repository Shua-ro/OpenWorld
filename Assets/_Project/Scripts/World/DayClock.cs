using UnityEngine;

/// <summary>
/// The time of day: 20 real minutes for a whole day, 14 of day and 6 of night, with a minute of dusk and a minute of dawn.
/// It runs in every zone while the game is played, and stands still in menus, talks, story scenes and while travelling.
/// Until the hero has left Ashford after his first evening the story decides, and the clock waits in the morning.
/// Only looks depend on it: <see cref="Town"/> and <see cref="ClearingScene"/> read <see cref="Dark"/>. Zones adds this component.
/// </summary>
public class DayClock : MonoBehaviour
{
    public const float DayLength = 14f * 60f, NightLength = 6f * 60f, Whole = DayLength + NightLength;
    const float Change = 60f;
    /// <summary>Just after dawn: where new games and older saves start.</summary>
    public const float Morning = Change / 2f;

    static float seconds = Morning;

    /// <summary>Seconds since the middle of dawn. The middle of dusk is at <see cref="DayLength"/>.</summary>
    public static float Seconds { get => seconds; set => seconds = Mathf.Repeat(value, Whole); }

    /// <summary>0 = day, 1 = night, in between at dusk and dawn.</summary>
    public static float Dark
    {
        get
        {
            float dusk = (seconds - DayLength) / Change + 0.5f;
            float dawn = (seconds < Whole / 2f ? seconds : seconds - Whole) / Change + 0.5f;
            return seconds < Whole / 2f || dawn > 0f ? 1f - Mathf.SmoothStep(0f, 1f, dawn) : Mathf.SmoothStep(0f, 1f, dusk);
        }
    }

    // On the way to Ashford for the first time, and there until he leaves.
    static bool StoryDecides => StoryFlags.Has(Town.Evening) ? !StoryFlags.Has(Town.Day)
        : !StoryFlags.Has("Place_Village") && !StoryFlags.Has("Place_DGrade");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => seconds = Morning;

    void Awake() => seconds = Morning; // also after going back to the title

    void Update()
    {
        if (GamePause.IsPaused || Zones.Travelling || Zones.Current == null || StoryScene.Running || StoryDecides) return;
        Seconds += Time.deltaTime;
    }
}
