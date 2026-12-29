using System.Collections;
using UnityEngine;

/// <summary>
/// "Rank Unconfirmed" in town: Elda, Bram and Tilly wait before the closed Castle Gate. When he comes near, he walks to his place, they talk
/// (Talks/RankUnconfirmed/RankUnconfirmed_2), black, and they stand before the gate (zone AshfordGate). Also: who is in town at all.
/// </summary>
public class RankMeetScene : StoryScene
{
    public GameObject party, guard;
    [Tooltip("His root in the talk.")]
    public Vector2 heStands;
    [Tooltip("Above the group: from east of it he goes this way first.")]
    public Vector2 around;
    [Tooltip("When his feet are in here it begins.")]
    public Rect near;

    bool playing;

    static bool Due => Story.IsDue("RankUnconfirmed_Meet");

    void Awake()
    {
        if (StoryFlags.Has(RankStory.Met)) StoryFlags.Set(RankStory.Left); // back from the gate place
        guard.SetActive(!RankStory.GuardGone);
        party.SetActive(RankStory.InYard);
        if (Due) Talks.Prepare("RankUnconfirmed_2");
    }

    void Update()
    {
        if (playing || !Due || Running || !NothingElse || !near.Contains(Hero.transform.position + Vector3.down * (0.4375f * Hero.transform.localScale.y))) return;
        StartCoroutine(Meet());
    }

    IEnumerator Meet()
    {
        Running = playing = true;
        Hero.Movement.Lead(Vector2.zero);
        yield return Careful(Talk());
        StoryFlags.Set(RankStory.Met);
        yield return ScreenFade.To(1f, 0.6f);
        yield return Wait(0.4f);
        if (Zones.Travel("AshfordGate")) yield break; // gives control when this zone goes
        ScreenFade.Set(0f);
        playing = false;
        GiveControl();
    }

    IEnumerator Talk()
    {
        if (Hero.transform.position.x > around.x + 0.5f) yield return WalkHero(around, 2.4f);
        yield return WalkHero(heStands, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.right);
        yield return Wait(0.3f);
        yield return Say("RankUnconfirmed_2_Meet");
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDestroy()
    {
        if (!playing) return;
        playing = false;
        GiveControl();
    }
}
