using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parts 5 to 8 of Ashford_Script.md in Elda's shop. The evening: she locks the door, grabs him by the collar and punches him; the crooked
/// lamp outside goes out as he said (<see cref="LampOut"/>); she slams the counter and hears about the slimes (<see cref="Over"/>).
/// The night: she puts out the lamps, he lies by the wall, they talk in the dark (<see cref="Slept"/>). The morning: a blanket lies
/// over him (<see cref="Woke"/>). Then the player is free, in here and in town, until he talks to her at the counter: she takes her sword
/// and drags him out by his hood (<see cref="GateScene.Dragged"/>), and <see cref="GateScene"/> goes on in the square.
/// Closed halfway, it goes on from the last of these flags. Saves that ended after the old part 7 get the night as long as it is
/// the first evening; those that have left the town since don't, and part 8 waits for them.
/// The words are in Dialogue/Ashford_5 to 8; AshfordStoryBuilder places everything.
///
/// Her pictures (Tools/Redesign/Elda_Actions/PROGRESS.md) have the times that belong to them: change both or neither.
/// </summary>
public class EldaShopScene : StoryScene
{
    /// <summary>Part 5 is over: the crooked lamp is out, for good.</summary>
    public const string LampOut = "Ashford_LampOut";
    /// <summary>Parts 5 to 7 are over. The night comes next.</summary>
    public const string Over = "Ashford_ShopTalk";
    /// <summary>The night is over: he wakes up in the morning.</summary>
    public const string Slept = "Ashford_Slept";
    /// <summary>He is up and free. Part 8 waits until he talks to her.</summary>
    public const string Woke = "Ashford_Morning";

    /// <summary>Also in saves that ended after part 7 before the lamp was part of the story.</summary>
    public static bool LampIsOut => StoryFlags.Has(LampOut) || StoryFlags.Has(Over);

    public ShopRoom room;
    [Tooltip("How big people are in this room (EldaShopBuilder.People). Every distance in pixels of the pictures and every speed grows with it.")]
    public float people = 1f;

    [Header("Elda. All spots are where the feet stand.")]
    public NpcSprite elda;
    public Transform herShadow;       // the poses have none
    [Tooltip("Four rows of six steps: down, left, right, up.")]
    public Sprite[] steps;
    public Sprite[] door, slamBody, slamArms;
    [Tooltip("The door poses 0 to 3 with a smile, and both of them with one (cell 3 of Pair_Collar).")]
    public Sprite[] smile;
    public SpriteRenderer arms;       // above the counter
    public Vector2 lockSpot, punchSpot, counterSpot;
    public Vector2[] toCounter;       // round its left end

    [Header("Both of them in one picture")]
    public GameObject both;           // the picture and a shadow for each
    public SpriteRenderer pair;
    public Sprite[] pairCells;
    public Transform hisShadow;

    [Header("The night and the morning")]
    public Transform stone;           // on the counter: she straightens it
    [Tooltip("Where she puts out the lamps: on the counter, right and left on the panel, chandelier.")]
    public Vector2[] atLamps;
    public Vector2[] toChair;         // the last is where she stays
    public Vector2[] toBed;           // his root; the last is where he lies
    public SpriteRenderer sleeper;    // him, lying
    public Sprite[] sleeperFrames;    // 0 asleep, 1 eyes open, 2 rising, 3 looks right, 4 blink, 5 looks left, 6 crouching up, 7 side, 8 front
    public SpriteRenderer blanket, heap;

    [Header("Part 8")]
    public Sprite[] sword;            // 0 stands, 1 bends down, 2 deep under the counter, 3 sword upright, 4 from the side
    public DragPair drag;
    public Vector2[] toHim;           // round the counter to his left side; the last is her place when she has his hood
    public float dragLeft = 1.4f;     // at size 1
    [Tooltip("While she waits for him to talk to her: nobody walks through her.")]
    public Collider2D herPlace;
    [Tooltip("His root must be in this oval around where he talks.")]
    public Vector2 talkReach = new Vector2(1.5f, 1f);
    public string talkPrompt = "Talk";

    [Header("Where he goes (his root)")]
    public Vector2 heStarts;
    public Vector2 hePunched, heTalks;

    [Header("Part 6: the gate in the square, as he sees it through the window")]
    public Sprite gateView;

    [Header("Words")]
    public DialogueData shopTalk;
    public DialogueData grabTalk, looseTalk, punchTalk, truthTalk, proveTalk, whatTalk, caseTalk, gateTalk, slamTalk, quietTalk, slimesTalk;
    public DialogueData colourTalk, eightTalk, stayTalk;
    [Tooltip("In the dark, with a silence between them.")]
    public DialogueData[] darkTalks;
    public DialogueData wokeTalk, swordTalk, hoodTalk;

    const float Pixel = 1f / 48f;
    const float Calm = 0.13f, Angry = 0.09f;      // seconds a step picture
    const float Stride = 28f / 48f;               // ground in one round of six

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    Vector3 pairAt, hisShadowAt;
    bool tipOn;
    SpriteRenderer her;

    float HisPace => 1.6f * people;

    Transform Her => elda.transform;

    static bool TalkDue => StoryFlags.Has(AshfordScene.Met) && !StoryFlags.Has(Over);
    static bool NightDue => StoryFlags.Has(Over) && !StoryFlags.Has(Slept) && !StoryFlags.Has(GateScene.Dragged) && Town.IsFirstEvening;
    static bool MorningDue => StoryFlags.Has(Slept) && !StoryFlags.Has(Woke) && !StoryFlags.Has(GateScene.Dragged);
    static bool SwordDue => StoryFlags.Has(Over) && !StoryFlags.Has(GateScene.Dragged) && !NightDue && !MorningDue;

    void Awake()
    {
        pairAt = pair.transform.localPosition;
        hisShadowAt = hisShadow.localPosition;
        her = elda.GetComponent<SpriteRenderer>();
        Rest();
        Running = TalkDue || NightDue || MorningDue; // before the screen fades in
        if (!TalkDue) return;
        if (LampIsOut) { Her.position = punchSpot; elda.look = Vector2.right; return; }
        room.DoorIsOpen = true;
        Her.position = lockSpot;
        Pose(smile[0]);
    }

    IEnumerator Start()
    {
        if (!Running) yield break;
        // While the screen is still black: where the part that comes begins.
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null)
            {
                if (TalkDue) Waypoint.MovePlayer(LampIsOut ? hePunched : heStarts);
                else if (MorningDue) LieDown(true);
                else if (Vector2.Distance(Hero.transform.position, heStarts) > 1.5f) Waypoint.MovePlayer(heTalks); // not through the door
            }
            yield return null;
        }
        while (GamePause.IsPaused) yield return null;

        if (TalkDue)
        {
            if (!LampIsOut)
            {
                yield return Careful(PartFive());
                room.outside = 0f;
                StoryFlags.Set(LampOut); // every flag only now: a save made before starts the part again
            }
            yield return Careful(PartsSixAndSeven());
            Rest();
            ShowHero();
            StoryFlags.Set(Over);
        }
        if (NightDue)
        {
            yield return Careful(Night());
            yield return ScreenFade.To(1f, 1.8f);
            LieDown(true); // the save keeps this place
            StoryFlags.Set(Slept);
            yield return Wait(1.6f);
        }
        if (MorningDue)
        {
            yield return Careful(Morning());
            ScreenFade.Set(0f);
            StoryFlags.Set(Woke);
        }
        Rest();
        GiveBack();
    }

    /// <summary>From anywhere in the room, once it is morning.</summary>
    void BeginPartEight()
    {
        Running = true;
        StartCoroutine(PartEight());
    }

    IEnumerator PartEight()
    {
        yield return Careful(TakeTheSword());
        yield return ScreenFade.To(1f, 0.6f);
        Leave();
    }

    // F at the counter, while part 8 is still to come.
    void Update()
    {
        herPlace.enabled = SwordDue && !Running;
        bool here = herPlace.enabled && Hero != null && !GamePause.IsPaused && !Zones.Travelling && !RespawnManager.IsDying
            && (((Vector2)Hero.transform.position - heTalks) / talkReach).sqrMagnitude < 1f;
        if (here) TipBox.Show(new[] { GameInput.InteractKey }, talkPrompt);
        else if (tipOn) TipBox.Hide();
        tipOn = here;
        if (here && GameInput.InteractPressed && PlayerInteractor.KeyTarget == null && DialogueSystem.Instance.ClosedFrame != Time.frameCount) BeginPartEight();
    }

    void OnDisable() { if (tipOn) TipBox.Hide(); }

    void OnDestroy() { if (Running) GiveBack(); }

    void LateUpdate() { if (Running) HideHud(); }

    // The flag is set in the same moment, so no save falls in between: before it part 8 starts here again, after it in the square.
    void Leave()
    {
        StopAllCoroutines(); // she may still be on her way if something went wrong
        StoryFlags.Set(GateScene.Dragged);
        Sfx.Play(Sound.Door);
        if (Zones.Travel("Village", "Door_EldaShop")) return; // OnDestroy gives everything back
        Rest();
        GiveBack();
        ScreenFade.Set(0f);
    }

    void GiveBack()
    {
        ShowHero();
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Running = false;
    }

    // As the room is when nothing happens: she stands behind the counter and looks at him, until she has gone to the gate.
    void Rest()
    {
        room.DoorIsOpen = false;
        elda.gameObject.SetActive(!StoryFlags.Has(GateScene.Dragged));
        elda.look = Vector2.zero;
        Pose(null);
        Her.position = counterSpot;
        arms.enabled = false;
        both.SetActive(false);
        drag.End();
        her.color = Color.white;
        room.lampsOut = 0f;
        sleeper.enabled = blanket.enabled = false;
        heap.enabled = StoryFlags.Has(Slept); // it stays where he left it
        heap.sortingLayerName = "Default"; // he walks over it
        heap.sortingOrder = -80;
    }

    // ------------------------------------------------------------ the scene

    IEnumerator PartFive()
    {
        // 5. She shuts the door and locks it, still smiling as outside; he looks round. With the click the smile is gone.
        StartCoroutine(HeComesIn());
        yield return Wait(0.7f);
        room.DoorIsOpen = false;
        Sfx.Play(Sound.Door);
        yield return Wait(0.5f);
        Pose(smile[1]);
        yield return Wait(0.9f);
        yield return AtTheDoor(0.13f, 0.09f);
        Pose(smile[2]);
        yield return AtTheDoor(0.25f, 0.5f);
        Pose(smile[3]);
        yield return Wait(0.2f);
        Pose(door[3]);
        Sfx.Play(Sound.Lock);
        yield return Wait(0.26f);
        Pose(door[2]);
        yield return Wait(0.45f);
        yield return AtTheDoor(0.13f, 0.09f);
        Pose(door[0]);
        yield return AtTheDoor(0f, 0.35f);

        // Up to him. The words come here and not at the door: the box would cover her there.
        yield return Walk(new Vector2(lockSpot.x, punchSpot.y), Angry);
        yield return Walk(punchSpot, Angry);
        elda.look = Vector2.right;
        Pose(null);
        Hero.Movement.Face(Vector2.left);
        yield return Wait(0.25f);
        Together(0);
        yield return Say(shopTalk);

        Sfx.Play(Sound.Dash, 0.6f);
        yield return Hold(1, 0.06f);
        Together(2);
        yield return ShakePair(2, -1);
        yield return Say(grabTalk);
        Together(3);
        yield return Wait(0.3f);
        yield return Say(looseTalk);

        // The same smile as in the square. Then her grip tightens.
        yield return Wait(0.35f);
        pair.sprite = smile[4];
        yield return Wait(1.1f);
        yield return Hold(2, 0.35f);
        yield return Hold(4, 0.38f);
        Together(5);
        Sfx.Play(Sound.Punch);
        yield return ShakePair(2, -2, 2);
        yield return Hold(6, 0.22f);
        yield return Hold(7, 0.18f);
        Together(8);
        yield return Wait(0.35f);
        yield return Say(punchTalk);
        for (int i = 0; i < 2; i++) { yield return Hold(9, 0.42f); yield return Hold(10, 0.42f); }
        Together(11);
        yield return Wait(0.3f);
        yield return Say(truthTalk);

        // 5b. The lamp outside. She still has him by the collar.
        yield return Wait(0.4f);
        yield return Say(proveTalk);
        yield return Wait(0.5f);
        yield return Outside(0.05f, 0.05f);
        yield return Wait(0.1f);
        yield return Outside(1f, 0.05f);
        yield return Silence(0.9f);
        yield return Outside(0.05f, 0.05f);
        yield return Wait(0.1f);
        yield return Outside(1f, 0.05f);
        yield return Silence(1.2f);
        yield return Outside(0f, 0.18f);
        yield return Silence(1.3f);
        yield return Hold(12, 0.16f); // her hand slips from his collar
        Together(0);
        yield return Silence(1.1f);
        Apart();
        elda.look = Vector2.up; // to the window
        yield return Silence(1.8f);
        elda.look = Vector2.right;
        yield return Wait(0.6f);
        yield return Say(whatTalk);
        elda.look = Vector2.up; // the dark lamp, a moment too long
        yield return Silence(2f);
        elda.look = Vector2.right;
        yield return Wait(0.5f);
        yield return Say(caseTalk);
        yield return Wait(0.6f);
    }

    IEnumerator Outside(float to, float seconds)
    {
        float from = room.outside;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            room.outside = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        room.outside = to;
    }

    IEnumerator PartsSixAndSeven()
    {
        // As part 5 leaves them, also if something went wrong in it or the game was closed after it.
        room.DoorIsOpen = false;
        both.SetActive(false);
        elda.gameObject.SetActive(true);
        ShowHero();
        Pose(null);
        Her.position = punchSpot;
        elda.look = Vector2.right;
        Hero.Movement.Face(Vector2.left);
        yield return Wait(0.3f);

        // 6. She goes behind the counter, he to its front.
        bool there = false;
        StartCoroutine(ToTheCounter(() => there = true));
        yield return Wait(0.8f);
        yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        while (!there) yield return null;
        yield return Wait(0.6f);
        elda.look = Vector2.up; // both of them, to the window
        yield return Wait(0.5f);
        yield return Glimpse(gateView, 2f);
        elda.look = Vector2.down;
        yield return Wait(0.3f);
        yield return Say(gateTalk);

        Slam(1);
        yield return Wait(0.09f);
        Slam(2);
        yield return Wait(0.26f);
        Slam(3);
        Sfx.Play(Sound.Slam);
        StartCoroutine(room.Shake());
        yield return Wait(0.45f);
        yield return Say(slamTalk, line => Slam(new[] { 3, 5, 4, 4 }[line]));

        // She hears herself. One hand comes off the counter, then the other, and her voice drops.
        Slam(5);
        yield return Silence(1.1f);
        Slam(6);
        yield return Silence(0.9f);
        Slam(0);
        yield return Wait(0.5f);
        yield return Say(quietTalk);

        // 7. Slimes
        yield return Silence(1f);
        yield return Say(slimesTalk);
    }

    // 7b. The night
    IEnumerator Night()
    {
        elda.look = Vector2.down;
        if (Vector2.Distance(Hero.transform.position, heTalks) > 0.1f) yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        yield return Silence(2f);

        // A stone that was already straight.
        Vector3 straight = stone.localPosition;
        Slam(6);
        yield return Wait(0.6f);
        stone.localPosition = straight + Vector3.right * (Pixel * people);
        yield return Wait(0.6f);
        stone.localPosition = straight;
        yield return Wait(0.6f);
        Slam(0);
        yield return Silence(0.9f);
        yield return Say(colourTalk);
        yield return Silence(2.4f);
        yield return Say(eightTalk);
        yield return Wait(0.3f);
        elda.look = Vector2.right; // she looks away first
        yield return Silence(2f);
        yield return Say(stayTalk, line => { if (line == 3) elda.look = Vector2.down; });
        yield return Wait(0.6f);

        // She puts out the lamps, one by one, and he lies down.
        bool lies = false;
        StartCoroutine(HeLiesDown(() => lies = true));
        for (int i = 0; i < atLamps.Length; i++)
        {
            if ((Vector2)Her.position != atLamps[i]) yield return Walk(atLamps[i], Calm);
            elda.look = i == 0 ? Vector2.down : Vector2.up;
            Pose(null);
            yield return Wait(0.6f);
            bool last = i == atLamps.Length - 1;
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                room.lampsOut = i + Mathf.Max(0.01f, t / 0.25f);
                if (last) her.color = Color.Lerp(Color.white, InTheDark, t / 0.25f);
                yield return null;
            }
            room.lampsOut = i + 1;
            if (last) her.color = InTheDark;
            yield return Wait(0.7f);
        }
        foreach (var to in toChair) yield return Walk(to, Calm);
        elda.look = Vector2.left;
        Pose(null);
        while (!lies) yield return null;

        // Awake, both of them.
        for (int i = 0; i < darkTalks.Length; i++)
        {
            yield return Silence(DarkSilences[i]);
            yield return Say(darkTalks[i]);
        }
        yield return Silence(1.8f);
        sleeper.sprite = sleeperFrames[0];
        yield return Silence(1.8f);
        Vector3 lying = sleeper.transform.localPosition;
        for (int i = 0; i < 3; i++) // he shivers
        {
            foreach (int x in new[] { 1, 0, 1, 0 })
            {
                sleeper.transform.localPosition = lying + Vector3.right * (x * Pixel * people);
                yield return Wait(0.07f);
            }
            yield return Wait(0.75f);
        }
        yield return Silence(1f);
    }

    static readonly Color InTheDark = new Color(0.07f, 0.07f, 0.12f); // only a shape
    static readonly float[] DarkSilences = { 3f, 3.6f, 3.2f, 3.8f };

    IEnumerator HeLiesDown(System.Action done)
    {
        yield return Wait(0.8f);
        foreach (var to in toBed) yield return WalkHero(to, HisPace * 0.8f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.down);
        yield return Wait(0.8f);
        LieDown(false);
        yield return Frames((8, 0.15f), (7, 0.25f), (6, 0.35f), (3, 0.9f), (2, 0.3f), (1, 0f));
        done();
    }

    // His picture lying down instead of the real one, which stands in the same place.
    void LieDown(bool asleep)
    {
        Hero.Movement.Lead(Vector2.zero);
        Waypoint.MovePlayer(toBed[^1]);
        HideHero();
        sleeper.enabled = true;
        blanket.enabled = asleep;
        heap.enabled = false;
        if (asleep) sleeper.sprite = sleeperFrames[0];
    }

    IEnumerator Frames(params (int frame, float seconds)[] frames)
    {
        foreach (var (frame, seconds) in frames)
        {
            sleeper.sprite = sleeperFrames[frame];
            yield return Wait(seconds);
        }
    }

    // Light, a blanket that wasn't there, and she is behind the counter already. The clock starts here.
    IEnumerator Morning()
    {
        StoryFlags.Set(Town.Day);
        DayClock.Seconds = DayClock.Morning;
        Rest();
        LieDown(true);
        elda.look = Vector2.down;
        yield return Wait(0.3f);
        yield return ScreenFade.To(0f, 2.2f); // a loaded game is there already
        yield return Silence(2f);
        yield return Frames((1, 1f), (0, 0.15f), (1, 1.2f));
        blanket.enabled = false;
        heap.enabled = true;
        heap.sortingLayerName = sleeper.sortingLayerName; // over his legs
        heap.sortingOrder = sleeper.sortingOrder + 1;
        yield return Frames((2, 0.3f), (3, 0.9f), (4, 0.12f), (3, 0.9f));
        yield return Say(wokeTalk);
        elda.look = Vector2.left; // she has things to do
        yield return Silence(1.2f);
        yield return Frames((5, 0.9f), (3, 0.5f), (6, 0.3f));
        heap.sortingLayerName = "Default";
        heap.sortingOrder = -80;
        yield return Frames((7, 0.25f), (8, 0.4f));
        ShowHero();
        sleeper.enabled = false;
        Hero.Movement.Face(Vector2.down);
    }

    // 8. The sword, and his hood
    IEnumerator TakeTheSword()
    {
        while (GamePause.IsPaused) yield return null;
        if (tipOn) { TipBox.Hide(); tipOn = false; }
        yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        elda.look = Vector2.down;
        yield return Wait(0.3f);
        yield return AtCounter(1, 0.14f);
        Sfx.Play(Sound.Rummage);
        yield return AtCounter(2, 0.7f);
        yield return AtCounter(1, 0.11f);
        Sfx.Play(Sound.Steel);
        yield return AtCounter(3, 0.7f);
        yield return Say(swordTalk);

        // Behind the counter nobody sees the sword; from its end on she holds it low. That picture has no steps: her skirt hides the feet.
        yield return Walk(toHim[0], Angry);
        elda.look = Vector2.right;
        for (int i = 1; i < toHim.Length; i++)
        {
            bool last = i == toHim.Length - 1; // she stops short of him, or the sword would go through him, and jumps the rest
            if (last) Hero.Movement.Face(Vector2.left); // he hears her coming
            yield return WalkWithSword(toHim[i] + (last ? Vector2.left * (0.45f * people) : Vector2.zero));
        }
        yield return Wait(0.15f);
        Sfx.Play(Sound.Dash, 0.6f);
        elda.gameObject.SetActive(false);
        drag.Show(0);
        drag.Put(toHim[toHim.Length - 1]);
        yield return Wait(0.35f);
        yield return Say(hoodTalk, line => drag.Show(line));
        StartCoroutine(drag.Drag((Vector2)drag.transform.position + Vector2.left * (dragLeft * people), 1, 4)); // and the screen goes black
        yield return Wait(0.6f);
    }

    IEnumerator AtCounter(int cell, float seconds)
    {
        Pose(sword[cell]);
        herShadow.gameObject.SetActive(false); // the counter hides it
        yield return Wait(seconds);
    }

    IEnumerator WalkWithSword(Vector2 to)
    {
        Pose(sword[4]);
        Vector2 at = Her.position;
        int heard = 0;
        for (float t = 0f; at != to; t += Time.unscaledDeltaTime)
        {
            int n = (int)(t / (3f * Angry));
            if (n > heard) { heard = n; Sfx.Play(Zones.StepSound, 0.5f); }
            at = Vector2.MoveTowards(at, to, Stride * people / (6f * Angry) * Time.unscaledDeltaTime);
            Her.position = at + Vector2.up * (n % 2 * Pixel * people);
            yield return null;
        }
        Her.position = to;
    }

    IEnumerator HeComesIn()
    {
        yield return WalkHero(hePunched, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        yield return Wait(0.3f);
        Hero.Movement.Face(Vector2.down); // to the sound of the door
    }

    // She stands this much closer to it (at size 1).
    IEnumerator AtTheDoor(float down, float seconds)
    {
        Her.position = lockSpot + Vector2.down * (down * people);
        yield return Wait(seconds);
    }

    IEnumerator ToTheCounter(System.Action done)
    {
        foreach (var to in toCounter) yield return Walk(to, Angry);
        yield return Walk(counterSpot, Angry);
        elda.look = Vector2.down;
        Pose(null);
        done();
    }

    // ------------------------------------------------------------ her pictures

    void Pose(Sprite cell)
    {
        elda.pose = cell;
        herShadow.gameObject.SetActive(cell != null && System.Array.IndexOf(steps, cell) < 0); // only those have their own
        if (cell != null) elda.GetComponent<SpriteRenderer>().sprite = cell;
    }

    // Speed and pictures belong together, or her feet slide.
    IEnumerator Walk(Vector2 to, float step)
    {
        Vector2 way = to - (Vector2)Her.position;
        int row = Mathf.Abs(way.x) > Mathf.Abs(way.y) ? (way.x < 0f ? 1 : 2) : way.y < 0f ? 0 : 3;
        elda.look = way;
        int heard = 0;
        for (float t = 0f; (Vector2)Her.position != to; t += Time.unscaledDeltaTime)
        {
            int n = (int)(t / step);
            Pose(steps[row * 6 + n % 6]);
            if (n / 3 > heard) { heard = n / 3; Sfx.Play(Zones.StepSound, 0.5f); }
            Her.position = Vector2.MoveTowards(Her.position, to, Stride * people / (6f * step) * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    // From behind the counter: her body stays behind it, her arms lie on it.
    void Slam(int cell)
    {
        Pose(cell == 0 ? null : slamBody[cell]);
        herShadow.gameObject.SetActive(false); // the counter hides it
        arms.enabled = cell > 2;
        arms.sprite = slamArms[cell];
    }

    // ------------------------------------------------------------ both in one picture

    void Together(int cell)
    {
        if (!both.activeSelf)
        {
            Hero.Movement.Lead(Vector2.zero);
            Waypoint.MovePlayer(hePunched);
            HideHero();
            elda.gameObject.SetActive(false);
            both.SetActive(true);
        }
        pair.sprite = pairCells[cell];
        hisShadow.localPosition = hisShadowAt + Vector3.right * (cell >= 7 && cell <= 10 ? 9f * Pixel : cell == 6 ? 5f * Pixel : 0f);
    }

    void Apart()
    {
        both.SetActive(false);
        elda.gameObject.SetActive(true);
        ShowHero();
        Hero.Movement.Face(Vector2.left);
    }

    void HideHero()
    {
        foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
    }

    void ShowHero()
    {
        Waypoint.Show(hidden);
        hidden.Clear();
    }

    IEnumerator Hold(int cell, float seconds)
    {
        Together(cell);
        yield return Wait(seconds);
    }

    IEnumerator ShakePair(params int[] pixels)
    {
        foreach (int x in pixels)
        {
            pair.transform.localPosition = pairAt + Vector3.right * (x * Pixel);
            yield return Wait(0.04f);
        }
        pair.transform.localPosition = pairAt;
    }
}
