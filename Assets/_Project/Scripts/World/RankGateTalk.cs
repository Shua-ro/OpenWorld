using System.Collections;
using UnityEngine;

/// <summary>
/// The voices heard in the E Rank dungeon while he clears it alone (card 75): subtitles with recordings, one section after another
/// as he gets further in, without stopping play. Each section is heard once (a flag). Running ahead keeps the order. The boss fight
/// and dying cut the line, which is said again afterwards. All are due before the boss: after him comes RankAfterScene. Placed by Tools > OpenWorld > World Kit > 11. Build E Rank Dungeon.
/// </summary>
public class RankGateTalk : StoryScene
{
    const float Settle = 2f, BetweenSections = 6f, AfterClear = 4f, Breath = 0.7f, Beat = 1.3f;
    const string Heard = "Heard_";

    static readonly string[] Sections =
    {
        "RankUnconfirmed_Gate_Ask", "RankUnconfirmed_Gate_Again", "RankUnconfirmed_Gate_Entrance",
        "RankUnconfirmed_Gate_Halfway", "RankUnconfirmed_Gate_Deeper", "RankUnconfirmed_Gate_Clear", "RankUnconfirmed_Gate_Harder",
    };

    [Tooltip("For each section the room whose entry makes it due.")]
    public RectInt[] from = new RectInt[0];

    int reached; // the furthest of these rooms he has stepped into, plus one

    static bool Cut => BossRoom.Fight != null || RespawnManager.IsDying || Running;
    static bool Free => NothingElse && !Cut && !Subtitle.Showing;

    void Update()
    {
        if (Hero == null || Zones.Travelling) return;
        var feet = Vector2Int.FloorToInt((Vector2)Hero.transform.position + Vector2.down * 0.4375f);
        for (int i = from.Length - 1; i >= reached; i--)
            if (from[i].Contains(feet)) reached = i + 1;
    }

    bool Due(int section) => section < reached;

    IEnumerator Start()
    {
        if (StoryFlags.Has(RankStory.Found)) yield break; // the others are no longer in here
        Talks.Prepare("RankUnconfirmed_Gate");
        for (int s = 0; s < Sections.Length; s++)
        {
            if (StoryFlags.Has(Heard + Sections[s])) continue;
            while (!Due(s)) yield return null;
            yield return Quiet(s == Sections.Length - 1 ? AfterClear : Settle); // "Harder" comes soon after his "...Pell."
            yield return Play(Talks.Get(Sections[s]));
            StoryFlags.Set(Heard + Sections[s]); // only now: left halfway, it is said again
            if (s < Sections.Length - 2) yield return Quiet(BetweenSections);
        }
    }

    // So long with nothing else going on.
    IEnumerator Quiet(float seconds)
    {
        for (float t = 0f; t < seconds; t = Free ? t + Time.deltaTime : 0f) yield return null;
    }

    IEnumerator Play(Talk talk)
    {
        for (int i = 0; i < talk?.lines.Count; i++)
        {
            while (!Free) yield return null;
            Subtitle.Say(talk, i);
            bool cut = false;
            while (Subtitle.Showing && !(cut = Cut)) yield return null;
            if (cut)
            {
                Subtitle.Clear();
                yield return Quiet(Settle);
                i--;
                continue;
            }
            bool silence = talk.lines[i].text == "..." || (i + 1 < talk.lines.Count && talk.lines[i + 1].text.StartsWith("..."));
            yield return new WaitForSeconds(silence ? Beat : Breath);
        }
    }

    void OnDestroy() => Subtitle.Clear();
}
