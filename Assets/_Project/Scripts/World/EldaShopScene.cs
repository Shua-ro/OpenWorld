using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parts 5 to 8 of Ashford_Script.md in Elda's shop: she locks the door, grabs him by the collar, punches him, slams the counter
/// and hears about the slimes (then the flag <see cref="Over"/> is set), takes her sword and drags him out by his hood
/// (<see cref="GateScene.Dragged"/>); <see cref="GateScene"/> goes on in the square. Parts 5 to 7 play once, right after <see cref="AshfordScene"/>.
/// Closed halfway in parts 5 to 7, it starts from part 5 as soon as he is in the shop. Part 8 (<see cref="BeginPartEight"/>) begins when
/// he talks to her at the counter: after closing halfway, and in saves that ended after part 7. Now part 7 also runs straight into it.
/// Afterwards she is at the gate and the shop is empty. The words are in Dialogue/Ashford_5 to 8; AshfordStoryBuilder places everything.
///
/// Her pictures (Tools/Redesign/Elda_Actions/PROGRESS.md) have the times that belong to them: change both or neither.
/// </summary>
public class EldaShopScene : StoryScene
{
    /// <summary>Parts 5 to 7 are over. Part 8 starts from here.</summary>
    public const string Over = "Ashford_ShopTalk";

    public ShopRoom room;
    [Tooltip("How big people are in this room (EldaShopBuilder.People). Every distance in pixels of the pictures and every speed grows with it.")]
    public float people = 1f;

    [Header("Elda. All spots are where the feet stand.")]
    public NpcSprite elda;
    public Transform herShadow;       // the poses have none
    [Tooltip("Four rows of six steps: down, left, right, up.")]
    public Sprite[] steps;
    public Sprite[] door, slamBody, slamArms;
    public SpriteRenderer arms;       // above the counter
    public Vector2 lockSpot, punchSpot, counterSpot;
    public Vector2[] toCounter;       // round its left end

    [Header("Both of them in one picture")]
    public GameObject both;           // the picture and a shadow for each
    public SpriteRenderer pair;
    public Sprite[] pairCells;
    public Transform hisShadow;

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

    [Header("Words")]
    public DialogueData shopTalk;
    public DialogueData grabTalk, looseTalk, punchTalk, truthTalk, notLyingTalk, gateTalk, gradesTalk, slamTalk, slimesTalk, doubtTalk, swordTalk, hoodTalk;

    const float Pixel = 1f / 48f;
    const float Calm = 0.11f, Angry = 0.09f;      // seconds a step picture
    const float Stride = 28f / 48f;               // ground in one round of six

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    Vector3 pairAt, hisShadowAt;
    bool tipOn;

    float HisPace => 1.6f * people;

    Transform Her => elda.transform;

    static bool TalkDue => StoryFlags.Has(AshfordScene.Met) && !StoryFlags.Has(Over);
    static bool SwordDue => StoryFlags.Has(Over) && !StoryFlags.Has(GateScene.Dragged);

    void Awake()
    {
        pairAt = pair.transform.localPosition;
        hisShadowAt = hisShadow.localPosition;
        Rest();
        Running = TalkDue; // before the screen fades in
        if (!TalkDue) return;
        room.DoorIsOpen = true;
        Her.position = lockSpot;
        Pose(door[0]);
    }

    IEnumerator Start()
    {
        if (!Running) yield break;
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null) Waypoint.MovePlayer(heStarts);
            yield return null;
        }
        yield return Careful(Play());
        Rest();
        StoryFlags.Set(Over); // only now: a save made before starts from part 5
        GiveBack();
        BeginPartEight(); // without this line he is free here, and part 8 waits until he talks to her
    }

    /// <summary>From anywhere in the room, once parts 5 to 7 are over.</summary>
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
    }

    // ------------------------------------------------------------ the scene

    IEnumerator Play()
    {
        while (GamePause.IsPaused) yield return null;

        // 5. She shuts the door and locks it, he looks round.
        StartCoroutine(HeComesIn());
        yield return Wait(0.7f);
        room.DoorIsOpen = false;
        Sfx.Play(Sound.Door);
        yield return Wait(0.5f);
        Pose(door[1]);
        yield return Wait(0.9f);
        yield return AtTheDoor(0.13f, 0.09f);
        Pose(door[2]);
        yield return AtTheDoor(0.25f, 0.5f);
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

        // 6. She lets go, and asks on her way round the counter.
        Together(0);
        yield return Wait(0.3f);
        yield return Say(notLyingTalk);
        Apart();
        bool there = false;
        StartCoroutine(ToTheCounter(() => there = true));
        yield return Wait(0.5f);
        yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        yield return Wait(0.3f);
        yield return Say(gateTalk);
        while (!there) yield return null;
        yield return Wait(0.3f);
        yield return Say(gradesTalk);

        Slam(1);
        yield return Wait(0.09f);
        Slam(2);
        yield return Wait(0.26f);
        Slam(3);
        Sfx.Play(Sound.Slam);
        StartCoroutine(room.Shake());
        yield return Wait(0.45f);
        yield return Say(slamTalk, line => Slam(new[] { 3, 5, 4, 5, 5, 6 }[line]));

        // 7. Slimes
        Slam(0);
        yield return Wait(0.4f);
        yield return Say(slimesTalk);
        yield return Wait(0.2f);
    }

    // 8. The sword, and his hood
    IEnumerator TakeTheSword()
    {
        while (GamePause.IsPaused) yield return null;
        yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        elda.look = Vector2.down;
        yield return Wait(0.3f);
        yield return Say(doubtTalk);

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
            foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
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
