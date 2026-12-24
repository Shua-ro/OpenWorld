using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parts 5 to 7 of Ashford_Script.md in Elda's shop: she locks the door, grabs him by the collar, punches him, slams the counter
/// and hears about the slimes. It plays once, right after <see cref="AshfordScene"/>; the flag <see cref="Over"/> is set at its end.
/// Closed halfway, or in a save from before this existed, it starts from part 5 as soon as he is in the shop.
/// Afterwards she stands behind the counter. The words are in Dialogue/Ashford_5 to 7; AshfordStoryBuilder places everything.
///
/// Her pictures (Tools/Redesign/Elda_Actions/PROGRESS.md) have the times that belong to them: change both or neither.
/// PART 8 (the sword, the drag to the gate) starts where <see cref="Over"/> is set.
/// </summary>
public class EldaShopScene : StoryScene
{
    /// <summary>Parts 5 to 7 are over. Part 8 starts from here.</summary>
    public const string Over = "Ashford_ShopTalk";

    public ShopRoom room;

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

    [Header("Where he goes (his root)")]
    public Vector2 heStarts;
    public Vector2 hePunched, heTalks;

    [Header("Words")]
    public DialogueData shopTalk;
    public DialogueData grabTalk, looseTalk, punchTalk, truthTalk, notLyingTalk, gateTalk, gradesTalk, slamTalk, slimesTalk;

    const float Pixel = 1f / 48f;
    const float Calm = 0.11f, Angry = 0.09f;      // seconds a step picture
    const float Stride = 28f / 48f;               // ground in one round of six

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    Vector3 pairAt, hisShadowAt;

    Transform Her => elda.transform;

    static bool Due => StoryFlags.Has(AshfordScene.Met) && !StoryFlags.Has(Over);

    void Awake()
    {
        pairAt = pair.transform.localPosition;
        hisShadowAt = hisShadow.localPosition;
        Rest();
        Running = Due; // before the screen fades in
        if (!Running) return;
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
        Finish();
    }

    void OnDestroy() { if (Running) GiveBack(); }

    void LateUpdate() { if (Running) HideHud(); }

    void Finish()
    {
        StopAllCoroutines(); // she may still be on her way if something went wrong
        Rest();
        StoryFlags.Set(Over); // only now: a save made before starts from part 5
        GiveBack();
    }

    void GiveBack()
    {
        ShowHero();
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Running = false;
    }

    // As the room is when nothing happens: she stands behind the counter and looks at him.
    void Rest()
    {
        room.DoorIsOpen = false;
        elda.gameObject.SetActive(true);
        elda.look = Vector2.zero;
        Pose(null);
        Her.position = counterSpot;
        arms.enabled = false;
        both.SetActive(false);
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
        yield return WalkHero(heTalks, 1.6f);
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

    IEnumerator HeComesIn()
    {
        yield return WalkHero(hePunched, 1.6f);
        Hero.Movement.Lead(Vector2.zero);
        yield return Wait(0.3f);
        Hero.Movement.Face(Vector2.down); // to the sound of the door
    }

    // She stands this much closer to it.
    IEnumerator AtTheDoor(float down, float seconds)
    {
        Her.position = lockSpot + Vector2.down * down;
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
            Her.position = Vector2.MoveTowards(Her.position, to, Stride / (6f * step) * Time.unscaledDeltaTime);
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
