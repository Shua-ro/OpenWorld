using System.Collections;
using UnityEngine;

/// <summary>
/// Right after the win over the Necromancer (After_The_Gate_Script.md): steps at the door, Elda, Bram and Tilly come in, she looks him over twice,
/// they talk (Talks/RankUnconfirmed/RankUnconfirmed_5). Then they leave the gate, and <see cref="RankGatePlace"/> goes on outside. He has no control in
/// between, so what the boss left comes along. Closed halfway, it starts again when the game is loaded.
/// Placed by Tools > OpenWorld > Ashford > Build After The Gate.
/// </summary>
public class RankAfterScene : StoryScene
{
    public BossRoom room;
    public RankGatePlace.Member elda, tilly, bram;
    [Tooltip("All twelve of Elda standing: down, left, right, up, three each.")]
    public Sprite[] eldaStands;
    [Tooltip("Their roots: in the doorway, then where they stop.")]
    public Vector2 inDoor, eldaStops, tillyStops, bramStops;
    [Tooltip("Elda's way round him: below him, then his other side.")]
    public Vector2 below, otherSide;
    [Tooltip("His root while they talk.")]
    public Vector2 heStands;
    [Tooltip("The middle of the view: all four stand clear of the talk box.")]
    public Vector2 view;

    const float HisPace = 2.4f;
    const int Left = 1, Right = 2, Up = 3;

    Transform lens;
    bool playing; // Running is for all story scenes

    void Awake()
    {
        foreach (var m in new[] { elda, tilly, bram })
        {
            m.idle.gameObject.SetActive(false);
            RankGatePlace.Passable(m);
        }
        if (Story.IsDone("RankUnconfirmed_After")) return;
        StoryFlags.Set(RankStory.Entered);
        Talks.Prepare("RankUnconfirmed_5");
        room.Beaten += OnBeaten;
        if (Story.IsDue("RankUnconfirmed_After") && room.IsBeaten) Begin(); // before the screen fades in
    }

    void Begin()
    {
        Running = playing = true;
        GainBox.Hold = true; // what he has earned is shown when all is over
    }

    IEnumerator Start()
    {
        if (!playing) yield break;
        yield return Arrival(() => Waypoint.MovePlayer(heStands));
        Waypoint.MovePlayer(heStands);
        CameraFollow.SnapAll();
        yield return Careful(Play(1.2f));
        yield return Leave();
    }

    void OnBeaten()
    {
        if (playing || !Story.IsDue("RankUnconfirmed_After")) return;
        Begin();
        StartCoroutine(FromTheWin());
    }

    IEnumerator FromTheWin()
    {
        yield return Careful(Play(4f)); // he falls apart, the loot lands, and then nothing
        yield return Leave();
    }

    IEnumerator Play(float quiet)
    {
        Hero.Movement.Lead(Vector2.zero);
        yield return Wait(quiet);
        for (int i = 0; i < 4; i++) // before anybody is seen
        {
            Sfx.Play(Zones.StepSound, 0.4f + 0.15f * i);
            if (i == 1) Hero.Movement.Face(inDoor - (Vector2)Hero.transform.position);
            yield return Wait(0.3f);
        }
        lens = new GameObject("CameraSpot").transform;
        lens.SetParent(transform, false);
        lens.position = view;
        Follow(lens);

        StartCoroutine(ComeIn(bram, bramStops, 0.7f));
        var last = StartCoroutine(ComeIn(tilly, tillyStops, 1.4f));
        var he = StartCoroutine(WalkHero(heStands, HisPace));
        yield return ComeIn(elda, eldaStops, 0f);
        yield return he;
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.left);
        yield return last; // a talk would stop her on the way
        yield return Wait(0.4f);
        yield return Say("RankUnconfirmed_5_Found");

        // She looks for cuts, finds none, and looks again from the other side.
        yield return Wait(0.9f);
        yield return RankGatePlace.Walk(elda, below);
        Look(Up);
        yield return Wait(0.5f);
        yield return RankGatePlace.Walk(elda, otherSide);
        Look(Left);
        Hero.Movement.Face(Vector2.right);
        yield return Wait(0.9f);
        yield return RankGatePlace.Walk(elda, below);
        yield return RankGatePlace.Walk(elda, eldaStops);
        Look(Right);
        Hero.Movement.Face(Vector2.left);
        yield return Wait(0.7f);

        Hero.Movement.Face(Vector2.down);
        yield return Say("RankUnconfirmed_5_Alone");
        yield return Silence(1.8f);
        yield return Say("RankUnconfirmed_5_Bones");
        yield return Wait(0.6f);
    }

    IEnumerator ComeIn(RankGatePlace.Member who, Vector2 to, float after)
    {
        yield return Wait(after);
        RankGatePlace.Put(who, inDoor);
        who.idle.gameObject.SetActive(true);
        yield return RankGatePlace.Walk(who, new Vector2(inDoor.x, to.y));
        yield return RankGatePlace.Walk(who, to);
    }

    void Look(int row) => elda.idle.Instead = new[] { eldaStands[row * 3], eldaStands[row * 3 + 1], eldaStands[row * 3 + 2] };

    // Also after an error halfway.
    IEnumerator Leave()
    {
        yield return ScreenFade.To(1f, 0.8f);
        TakeLoot();
        yield return Wait(0.3f);
        StoryFlags.Set(RankStory.Found);
        Sfx.Play(Sound.Travel);
        if (Zones.Travel(RankStory.GateZone)) yield break; // control comes back when this zone goes
        ScreenFade.Set(0f);
        GiveBack();
    }

    // Leaving ends the visit, and with it what lies here. What doesn't fit into the bag lies before the gate.
    void TakeLoot()
    {
        foreach (var pickup in FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
        {
            if (!pickup.Dropped || pickup.IsTaken || pickup.item == null || !room.floor.Contains(pickup.Home)) continue;
            PlayerInteractor.Take(pickup);
            if (!pickup.IsTaken) RankGatePlace.Carried.Add((pickup.item, pickup.count));
        }
    }

    static void Follow(Transform target)
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow follow)) follow.target = target;
    }

    void GiveBack()
    {
        playing = false;
        if (Hero != null) Follow(Hero.transform);
        GainBox.Hold = false;
        GiveControl();
    }

    void LateUpdate()
    {
        if (!playing) return;
        HideHud();
        if (Hero != null) Hero.Health.MakeInvulnerable(0.3f); // the world goes on between the talks, and the door is open
    }

    void OnDestroy()
    {
        room.Beaten -= OnBeaten;
        if (playing) GiveBack();
    }
}
