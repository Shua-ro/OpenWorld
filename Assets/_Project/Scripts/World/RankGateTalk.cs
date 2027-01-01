using System.Collections;
using UnityEngine;

/// <summary>
/// The voices heard in the E Rank dungeon while he clears it alone (card 75): subtitles with recordings, one section after another
/// as he gets further in, without stopping play. Lines of one conversation follow each other at once; a section that only carries on a conversation (GoesOn) follows without waiting for its room. Each section is heard once (a flag). Running ahead keeps the order. The boss fight
/// and dying cut the line, which is said again afterwards. All are due before the boss: after him comes RankAfterScene. Placed by Tools > OpenWorld > World Kit > 11. Build E Rank Dungeon.
/// </summary>
public class RankGateTalk : StoryScene
{
    // Breath and Reading are the silence after a line, as in DungeonStory: a recording brings 0.1 s of its own.
    const float Settle = 2f, BetweenSections = 6f, AfterClear = 4f, Breath = 0.15f, Reading = 0.5f;
    const string Heard = "Heard_";

    static readonly string[] Sections =
    {
        "RankUnconfirmed_Gate_Ask", "RankUnconfirmed_Gate_Again", "RankUnconfirmed_Gate_Entrance",
        "RankUnconfirmed_Gate_Halfway", "RankUnconfirmed_Gate_Deeper", "RankUnconfirmed_Gate_Clear", "RankUnconfirmed_Gate_Harder",
    };

    // Sections of the same conversation as the one before: Tilly's answer, and all that Bram says to him about the cap.
    static readonly string[] GoesOn =
    {
        "RankUnconfirmed_Gate_Again", "RankUnconfirmed_Gate_Halfway", "RankUnconfirmed_Gate_Deeper", "RankUnconfirmed_Gate_Clear",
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
        bool said = false; // the section before was said just now
        for (int s = 0; s < Sections.Length; s++)
        {
            if (StoryFlags.Has(Heard + Sections[s])) continue;
            bool goesOn = said && Carries(s); // no wait, no next room
            while (!goesOn && !Due(s)) yield return null;
            yield return Quiet(goesOn ? Breath : s == Sections.Length - 1 ? AfterClear : Settle); // "Harder" comes soon after his "...Pell."
            yield return Play(Talks.Get(Sections[s]));
            StoryFlags.Set(Heard + Sections[s]); // only now: left halfway, it is said again
            said = true;
            if (s < Sections.Length - 2 && !Carries(s + 1)) yield return Quiet(BetweenSections);
        }
    }

    static bool Carries(int section) => System.Array.IndexOf(GoesOn, Sections[section]) >= 0;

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
            yield return new WaitForSeconds(Sfx.Recording(talk.id, i) != null ? Breath : Reading);
        }
    }

    void OnDestroy() => Subtitle.Clear();
}
