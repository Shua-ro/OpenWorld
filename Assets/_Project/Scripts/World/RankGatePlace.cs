using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The gate place. The arrival (Ride_To_The_Gate_Script.md): he is the last one in the saddle and gets down badly, Elda gives everybody a role
/// (Talks/RankUnconfirmed/RankUnconfirmed_4), Bram and Tilly go into the gate and she waits at its edge. ClosedGate lets him
/// into the dungeon behind it (zone ERankGate). After the boss there (<see cref="RankAfterScene"/>) the four come out again, Bram and Tilly ride off, then Elda
/// (After_The_Gate_Script.md, Talks/RankUnconfirmed/RankUnconfirmed_6), and "Rank Unconfirmed" is over. Elda and the horses are there until he has been back in town. The gate's cold light lies on his edge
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

    /// <summary>One of their horses, and how its rider gets to it and away.</summary>
    [Serializable] public class Steed
    {
        public Transform horse;
        public SpriteRenderer body, rider;
        public Sprite[] trot;
        [Tooltip("The rider's root on the way to the horse, then the horse's feet on the way out.")]
        public Vector2[] to, off;
    }

    /// <summary>What he took out of the gate and has no room for (<see cref="RankAfterScene"/>). It lies at <see cref="lootLies"/>.</summary>
    internal static readonly List<(Item item, int count)> Carried = new List<(Item, int)>();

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
    [Header("After the boss")]
    public Steed eldaRides;
    public Steed tillyRides, bramRides;
    [Tooltip("Elda in the saddle, looking back at him.")]
    public Sprite eldaLooksBack;
    [Tooltip("The middle of the view while they ride off, and where things lie that don't fit into his bag.")]
    public Vector2 farewell, lootLies;

    const float Speed = 1.9f, Steps = 7f;

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    bool playing, leaving;
    int riding; // on their way out
    Transform lens;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Carried.Clear();

    void Awake()
    {
        bool over = StoryFlags.Has(RankStory.Arrived);
        elda.idle.gameObject.SetActive(RankStory.EldaAtGate);
        horses.SetActive(RankStory.EldaAtGate);
        tilly.idle.gameObject.SetActive(!over);
        bram.idle.gameObject.SetActive(!over);
        if (over && !Story.IsDue("RankUnconfirmed_Leave")) Put(elda, edge);
        rider.enabled = hisRim.enabled = eldaRides.rider.enabled = tillyRides.rider.enabled = bramRides.rider.enabled = false;
        if (Story.IsDue("RankUnconfirmed_Leave"))
        {
            Running = playing = leaving = GainBox.Hold = true;
            horses.SetActive(true);
            foreach (var m in new[] { elda, tilly, bram })
            {
                m.idle.gameObject.SetActive(false);
                Passable(m);
            }
            Talks.Prepare("RankUnconfirmed_6");
            return;
        }
        if (!Story.IsDue("RankUnconfirmed_Arrive")) return;
        Running = playing = rider.enabled = true;
        Talks.Prepare("RankUnconfirmed_4");
    }

    IEnumerator Start()
    {
        if (leaving)
        {
            yield return Arrival(() => Waypoint.MovePlayer(before));
            Waypoint.MovePlayer(before);
            CameraFollow.SnapAll();
            PutDown();
            yield return Careful(Leave());
            FinishLeaving();
            yield break;
        }
        if (playing)
        {
            yield return Arrival(Mount);
            Mount();
            yield return Careful(Arrive());
            Finish();
            yield break;
        }
        bool rode = RankRideScene.RodeThere;
        RankRideScene.RodeThere = false;
        if (rode) { yield return Arrival(); Hero.Movement.Face(Vector2.up); yield break; }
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

    // ------------------------------------------------------------ after the boss

    IEnumerator Leave()
    {
        Hero.Movement.Face(Vector2.down);
        yield return Wait(0.4f);
        Vector2 tillyAt = tilly.idle.transform.position, bramAt = bram.idle.transform.position, eldaAt = elda.idle.transform.position;
        yield return WalkHero(hisPlace, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        StartCoroutine(ComeOut(tilly, tillyAt, 0f));
        StartCoroutine(ComeOut(bram, bramAt, 1f));
        Hero.Movement.Face(Vector2.up);
        yield return ComeOut(elda, eldaAt, 2f); // she ends looking at the gate
        Hero.Movement.Face(Vector2.right);
        yield return Wait(1f);
        yield return Say("RankUnconfirmed_6_Colour");
        elda.idle.Instead = eldaToHim;
        elda.noRim = true;
        yield return Wait(0.4f);
        Hero.Movement.Face(Vector2.left);
        yield return Say("RankUnconfirmed_6_Bones");
        Hero.Movement.Face(Vector2.right);
        yield return Say("RankUnconfirmed_6_Post");

        lens = new GameObject("CameraSpot").transform;
        lens.SetParent(transform, false);
        lens.position = farewell;
        Follow(lens);
        Hero.Movement.Face(Vector2.down);
        StartCoroutine(RideOff(tilly, tillyRides));
        StartCoroutine(RideOff(bram, bramRides));
        for (float t = 0f; (t += Time.unscaledDeltaTime) < 0.5f || riding > 0 && t < 20f;) yield return null;

        elda.idle.Instead = null;
        yield return MountUp(elda, eldaRides);
        Hero.Movement.Face(Vector2.right);
        yield return Wait(0.5f);
        var ahead = eldaRides.rider.sprite;
        eldaRides.rider.sprite = eldaLooksBack;
        yield return Wait(0.4f);
        yield return Say("RankUnconfirmed_6_Well");
        eldaRides.rider.sprite = ahead;
        yield return Wait(0.4f);
        yield return Trot(eldaRides);
        yield return Wait(0.5f);
    }

    // Also after an error halfway: the three and their horses are gone, his own stays.
    void FinishLeaving()
    {
        foreach (var m in new[] { elda, tilly, bram }) m.idle.gameObject.SetActive(false);
        foreach (var s in new[] { eldaRides, tillyRides, bramRides }) s.horse.gameObject.SetActive(false);
        StopAllCoroutines(); // this runs on to its end
        EndLeaving();
        StoryFlags.Set(RankStory.Done); // now, so that the finished quest and the new one are seen
        SaveGame.Instance.Soon();
    }

    void EndLeaving()
    {
        playing = leaving = GainBox.Hold = false;
        if (Hero != null) Follow(Hero.transform);
        GiveControl();
    }

    void PutDown()
    {
        for (int i = 0; i < Carried.Count; i++) ItemDropper.Spawn(Carried[i].item, lootLies + new Vector2(0.9f * (i % 4), -0.7f * (i / 4)), Carried[i].count);
        Carried.Clear();
    }

    IEnumerator ComeOut(Member m, Vector2 to, float after)
    {
        yield return Wait(after);
        Put(m, into);
        m.gone = 1f;
        m.idle.gameObject.SetActive(true);
        yield return Walk(m, before, -1);
        yield return Walk(m, to);
    }

    IEnumerator RideOff(Member m, Steed s)
    {
        riding++;
        yield return MountUp(m, s);
        yield return Wait(0.4f);
        yield return Trot(s);
        riding--;
    }

    static IEnumerator MountUp(Member m, Steed s)
    {
        foreach (var spot in s.to) yield return Walk(m, spot);
        yield return Wait(0.3f);
        m.idle.gameObject.SetActive(false);
        s.rider.enabled = true;
    }

    // Horse and rider together, as on the ride: the hooves don't slide. The pictures look to the right.
    static IEnumerator Trot(Steed s)
    {
        if (s.horse.TryGetComponent(out Collider2D solid)) solid.enabled = false;
        float time = 0f, pace = RankRideScene.PixelsASecond * RankRideScene.Pixel;
        foreach (Vector2 spot in s.off)
        {
            if (Mathf.Abs(spot.x - s.horse.position.x) > 0.3f) s.body.flipX = s.rider.flipX = spot.x < s.horse.position.x;
            while ((Vector2)s.horse.position != spot)
            {
                time += Time.deltaTime;
                int frame = (int)(time / RankRideScene.Frame) % s.trot.Length;
                s.body.sprite = s.trot[frame];
                s.body.transform.localPosition = s.rider.transform.localPosition = Vector3.up * (RankRideScene.Lift[frame] * RankRideScene.Pixel);
                Vector2 at = Vector2.MoveTowards(s.horse.position, spot, pace * Time.deltaTime);
                s.horse.position = new Vector3(at.x, at.y, s.horse.position.z);
                yield return null;
            }
        }
        s.horse.gameObject.SetActive(false);
    }

    static void Follow(Transform target)
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow follow)) follow.target = target;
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

    /// <summary>In a scene they walk past him and must not push him.</summary>
    internal static void Passable(Member m)
    {
        if (m.idle.TryGetComponent(out Collider2D solid)) solid.enabled = false;
    }

    internal static void Put(Member m, Vector2 at)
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
        yield return Walk(m, into, 1);
        m.idle.gameObject.SetActive(false);
    }

    // Ends standing as before, with the edge light. fading: 1 = the gate swallows him on the way, -1 = he comes out of it.
    internal static IEnumerator Walk(Member m, Vector2 to, int fading = 0)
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
            if (fading != 0) m.gone = fading > 0 ? t / seconds : 1f - t / seconds;
            yield return null;
        }
        Put(m, to);
        if (fading > 0) { m.gone = 1f; yield break; }
        m.gone = 0f;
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
        if (leaving) { EndLeaving(); return; }
        if (!playing) return;
        playing = false;
        Waypoint.Show(hidden);
        GiveControl();
    }
}
