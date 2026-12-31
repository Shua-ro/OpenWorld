using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The gate place. The arrival (Ride_To_The_Gate_Script.md): he is the last one in the saddle and gets down badly, Elda gives everybody a role
/// (Talks/RankUnconfirmed/RankUnconfirmed_4), Bram and Tilly go into the gate and she waits at its edge. There "Rank Unconfirmed" ends for now:
/// ClosedGate lets him into the dungeon behind it (zone ERankGate), where no story waits yet. Elda and the horses are there until he has been back in town. The gate's cold light lies on his edge
/// while he stands at his place.
/// </summary>
[DefaultExecutionOrder(50)] // after GateAura, which colours the three every frame
public class RankGatePlace : StoryScene
{
    /// <summary>One of the three. walk: 4 steps for each of down, left, right, up. pose: tightening the strap and the like, may be empty.</summary>
    [Serializable] public class Member
    {
        public GuardIdle idle;
        public SpriteRenderer rim;
        public Sprite[] walk;
        public Sprite pose;
        [NonSerialized] public float gone;    // 1 = the gate has swallowed him
        [NonSerialized] public bool noRim;    // the light on the edge only fits the first pose
    }

    public Member elda, tilly, bram;
    [Tooltip("Her root at the edge of the gate, where Bram and Tilly go in, and a spot before it.")]
    public Vector2 edge, into, before;
    [Tooltip("Elda turned to him: standing, breathing, eyes closed.")]
    public Sprite[] eldaToHim;
    public GameObject horses;
    [Tooltip("He on his horse.")]
    public SpriteRenderer rider;
    public Sprite gettingDown;
    [Tooltip("His root beside the horse, then his way to the others.")]
    public Vector2 beside;
    public Vector2[] way;
    public SpriteRenderer hisRim;
    [Tooltip("His root when the four stand before the gate.")]
    public Vector2 hisPlace;

    const float Speed = 1.9f, Steps = 7f;

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    bool playing;

    void Awake()
    {
        bool over = StoryFlags.Has(RankStory.Arrived);
        elda.idle.gameObject.SetActive(RankStory.EldaAtGate);
        horses.SetActive(RankStory.EldaAtGate);
        tilly.idle.gameObject.SetActive(!over);
        bram.idle.gameObject.SetActive(!over);
        if (over) Put(elda, edge);
        rider.enabled = hisRim.enabled = false;
        if (!Story.IsDue("RankUnconfirmed_Arrive")) return;
        Running = playing = rider.enabled = true;
        Talks.Prepare("RankUnconfirmed_4");
    }

    IEnumerator Start()
    {
        if (playing)
        {
            yield return Arrival(Mount);
            Mount();
            yield return Careful(Arrive());
            Finish();
            yield break;
        }
        if (!RankStory.EldaAtGate) yield break;
        yield return Arrival();
        if (Story.IsDue("RankUnconfirmed_Ride")) { Zones.Travel("AshfordRide"); yield break; } // a game saved here before there was a ride
        if (Vector2.Distance(Hero.transform.position, hisPlace) < 0.1f) Hero.Movement.Face(Vector2.up);
    }

    IEnumerator Arrive()
    {
        yield return Wait(1.1f);
        yield return Say("RankUnconfirmed_4_Here");
        // Which leg goes first?
        yield return Silence(0.6f);
        rider.sprite = gettingDown;
        yield return Wait(1.1f);
        Dismount();
        yield return Wait(0.5f);
        foreach (var spot in way) yield return WalkHero(spot, 2.4f);
        yield return WalkHero(hisPlace, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        yield return Wait(0.6f);

        yield return Say("RankUnconfirmed_4_Colour");
        yield return Silence(1.5f); // nobody answers
        yield return Say("RankUnconfirmed_4_Roles");
        yield return Say(RankStory.WearsArmour ? "RankUnconfirmed_4_Vest" : "RankUnconfirmed_4_Bare");
        yield return Say("RankUnconfirmed_4_Rear");

        yield return Wait(0.3f);
        Pose(bram, bram.pose);
        yield return Wait(0.7f);
        Pose(tilly, tilly.pose);
        yield return Wait(0.9f);
        yield return Say("RankUnconfirmed_4_Stones");
        Pose(tilly, null);
        StartCoroutine(GoIn(bram));
        yield return Wait(1.3f);
        yield return GoIn(tilly);
        yield return Wait(0.4f);

        yield return Walk(elda, edge);
        yield return Wait(0.5f);
        elda.idle.Instead = eldaToHim;
        elda.noRim = true;
        yield return Wait(0.3f);
        yield return Say("RankUnconfirmed_4_Edge");
        yield return Wait(0.4f);
    }

    // Also after an error halfway: everything is where the scene leaves it.
    void Finish()
    {
        Dismount();
        tilly.idle.gameObject.SetActive(false);
        bram.idle.gameObject.SetActive(false);
        elda.idle.enabled = true;
        elda.idle.Instead = null;
        elda.noRim = false;
        Put(elda, edge);
        StoryFlags.Set(RankStory.Arrived);
        if (!StoryFlags.Has(Affinity.SkippedFlag(Affinity.Elda, RankStory.RideCounts))) StoryFlags.Set(Affinity.ListenedFlag(Affinity.Elda, RankStory.RideCounts)); // shown now, not over the talk
        playing = false;
        GiveControl();
        SaveGame.Instance.Soon();
    }

    // ------------------------------------------------------------ he

    void Mount()
    {
        Waypoint.MovePlayer(beside);
        foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; if (!hidden.Contains(r)) hidden.Add(r); }
    }

    void Dismount()
    {
        if (!rider.enabled) return;
        rider.enabled = false;
        Waypoint.Show(hidden);
        hidden.Clear();
        Hero.Movement.Face(Vector2.down);
    }

    // ------------------------------------------------------------ the three

    static void Put(Member m, Vector2 at)
    {
        var t = m.idle.transform;
        t.position = new Vector3(at.x, at.y, t.position.z);
    }

    static void Pose(Member m, Sprite pose)
    {
        m.idle.Instead = pose == null ? null : new[] { pose, pose, pose };
        m.noRim = pose != null;
    }

    IEnumerator GoIn(Member m)
    {
        yield return Walk(m, before);
        yield return Walk(m, into, true);
        m.idle.gameObject.SetActive(false);
    }

    // Ends standing as before, with the edge light. fading: the gate swallows him on the way.
    static IEnumerator Walk(Member m, Vector2 to, bool fading = false)
    {
        m.idle.enabled = false;
        m.noRim = true;
        Vector2 from = m.idle.transform.position, d = to - from;
        int row = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? d.x < 0f ? 1 : 2 : d.y < 0f ? 0 : 3;
        float seconds = d.magnitude / Speed;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Put(m, Vector2.Lerp(from, to, t / seconds));
            m.idle.body.sprite = m.walk[row * 4 + (int)(t * Steps) % 4];
            if (fading) m.gone = t / seconds;
            yield return null;
        }
        Put(m, to);
        if (fading) { m.gone = 1f; yield break; }
        m.idle.enabled = true;
        m.noRim = false;
    }

    void LateUpdate()
    {
        if (playing)
        {
            HideHud();
            foreach (var m in new[] { elda, tilly, bram })
            {
                if (m.noRim) m.rim.enabled = false;
                if (m.gone <= 0f) continue;
                var c = m.idle.body.color;
                c.a = 1f - m.gone;
                m.idle.body.color = c;
            }
        }
        if (Hero == null) return;
        if (hisRim.transform.parent != Hero.transform)
        {
            hisRim.transform.SetParent(Hero.transform, false); // drawn with him, over his body
            hisRim.transform.localPosition = Vector3.zero;
            hisRim.transform.localScale = Vector3.one;
        }
        hisRim.enabled = !Zones.Travelling && GameSettings.HighGraphics && Hero.Movement.lastDirection == Vector2.up
            && Vector2.Distance(Hero.transform.position, hisPlace) < 0.05f;
    }

    void OnDestroy()
    {
        if (hisRim != null) Destroy(hisRim.gameObject); // it rides on the hero, who stays
        if (!playing) return;
        playing = false;
        Waypoint.Show(hidden);
        GiveControl();
    }
}
