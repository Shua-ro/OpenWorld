using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parts 3 to 8 of Ashford_Script.md in Elda's shop. The evening: she turns the key behind his back without a sound, gives him tea and
/// writes in her ledger; the crooked lamp outside goes out as he said (<see cref="LampOut"/>). She stands at the window and the player is
/// free in the room until he reads the notice on the wall (<see cref="ReadNotice"/>); the gate, the bread, she takes the notice down for
/// good and keeps him for the night (<see cref="Over"/>). The night: she puts out the lamps, he lies by the wall, and in the dark she asks
/// where he heard her name (<see cref="Slept"/>). The morning: a blanket and a cup of tea, she takes her sword
/// and walks out (<see cref="LeftForGate"/>). The door stays open, the player follows her, and <see cref="GateScene"/> goes on in the square.
/// Closed halfway, it goes on from the last of these flags.
/// The words are in Dialogue/Ashford_3 to 8; AshfordStoryBuilder places everything.
/// </summary>
public class EldaShopScene : StoryScene, IClickable
{
    /// <summary>He has gone in at her door for the first time.</summary>
    public const string InShop = "Ashford_InShop";
    /// <summary>Part 4 is over: the crooked lamp is out, for good.</summary>
    public const string LampOut = "Ashford_LampOut";
    /// <summary>He has read the notice on the wall: part 5 begins.</summary>
    public const string ReadNotice = "Ashford_ReadNotice";
    /// <summary>Parts 3 to 5 are over. The night comes next.</summary>
    public const string Over = "Ashford_ShopTalk";
    /// <summary>The night is over: he wakes up in the morning.</summary>
    public const string Slept = "Ashford_Slept";
    /// <summary>She has left with her sword and waits at the gate. (The name is from the version in which she dragged him there.)</summary>
    public const string LeftForGate = "Ashford_Dragged";

        public static bool LampIsOut => Story.IsDone("Ashford_Tea");

    public ShopRoom room;
    public Door street;
    [Tooltip("How big people are in this room (EldaShopBuilder.People). Every distance in pixels of the pictures and every speed grows with it.")]
    public float people = 1f;

    [Header("Elda. All spots are where the feet stand.")]
    public NpcSprite elda;
    public Transform herShadow;       // the poses have none
    [Tooltip("Four rows of six steps: down, left, right, up.")]
    public Sprite[] steps;
    [Tooltip("At the door, smiling: 0 stands, 1 to 3 turn the key.")]
    public Sprite[] smile;
    [Tooltip("Behind the counter with one hand on it: her body, and her arm above the counter.")]
    public Sprite leanBody, leanArm;
    public SpriteRenderer arms;
    [Tooltip("0 stands, 1 bends down, 2 deep under the counter, 3 sword upright.")]
    public Sprite[] sword;
    [Tooltip("Towards us, with the sword up.")]
    public Sprite[] swordSteps;
    public Vector2 lockSpot, counterSpot, windowSpot;
    public Vector2[] toTable, tableToCounter, counterToWindow, counterToDoor;
    [Tooltip("Where she stands: nobody walks through her.")]
    public Collider2D herPlace;

    [Header("The tea")]
    public SpriteRenderer table;
    public Sprite tableEmpty;
    public SpriteRenderer pot, hisCup, herCup, stream; // on the counter
    public SpriteRenderer carried;                     // the pot, in her hands
    public SpriteRenderer cupInHand, floorCup;
    [Tooltip("His own body drinking: cup at the chest, half way, at the mouth. Empty = the cup alone (cupInHand).")]
    public Sprite[] drink;
    public Sprite potPours, cupFull, cupEmpty, saucer;
    public Vector2 potPlace, cupPlace, cupForHim;      // places on the counter

    [Header("The ledger")]
    public SpriteRenderer ledger;                      // on the counter only while she writes
    public Sprite ledgerBlank, ledgerWritten;
    [Tooltip("The close shot: she writes \"east road\" and draws a line through it, the frames of Tools/Redesign/Ledger_Closeup in order. Empty = it is skipped.")]
    public Sprite[] ledgerFrames;

    [Header("The notice")]
    [Tooltip("His feet in here and he can read it: in front of the counter, beside it and behind it.")]
    public Rect noticeReach;
    public string noticePrompt = "Read";
    [Tooltip("On the wall until she takes it down in part 5.")]
    public SpriteRenderer notice;
    public SpriteRenderer inHerHands;
    public Sprite reach, noticeHeld, noticeFolded;
    public Vector2 underNotice;

    [Header("The night and the morning")]
    [Tooltip("Where she puts out the lamps: on the counter, right and left on the panel, chandelier.")]
    public Vector2[] atLamps;
    public Vector2[] toChair;         // the last is before the seat
    public Sprite sitting;            // only seen in the dark
    public Vector2[] toBed;           // his root; the last is where he lies
    public SpriteRenderer sleeper;    // him, lying
    public Sprite[] sleeperFrames;    // 0 asleep, 1 eyes open, 2 rising, 3 looks right, 4 blink, 5 looks left, 6 crouching up, 7 side, 8 front
    public SpriteRenderer blanket, heap;

    [Header("Where he goes (his root)")]
    public Vector2 heStarts;
    public Vector2 heTalks;

    [Header("Part 5: the gate in the square, as he sees it through the window")]
    public Sprite gateView;


    const float Pixel = 1f / 48f;
    const float Calm = 0.13f, Brisk = 0.09f;      // seconds a step picture
    const float Stride = 28f / 48f;               // ground in one round of six

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    bool tipOn, wasAtDoor;
    SpriteRenderer her;
    Sprite tableSet, potStands;
    Vector3 sleeperHome;

    // How long each frame of the ledger close-up stands (the table in Tools/Redesign/Ledger_Closeup/BRIEF.md).
    static readonly float[] LedgerTimes = { 0.7f, 0.13f, 0.13f, 0.13f, 0.2f, 0.13f, 0.13f, 0.13f, 0.13f, 0.9f, 0.22f, 0.12f, 0.12f, 0.35f, 0.16f, 1.5f };

    float HisPace => 1.6f * people;

    Transform Her => elda.transform;

    static bool Back => Story.IsDone("Ashford_After"); // Old Gulper has walked away: she is in her shop again, for good
    static bool Gone => Story.IsDone("Ashford_Morning") && !Back || RankStory.EldaWaits;
    static bool TalkDue => Story.IsDue("Ashford_Tea") || NoticeDue || Story.IsDue("Ashford_Talk");
    static bool NoticeDue => Story.IsDue("Ashford_Notice");
    static bool NightDue => Story.IsDue("Ashford_Night");
    static bool SwordDue => NightDue || Story.IsDue("Ashford_Morning");

    void Awake()
    {
        her = elda.GetComponent<SpriteRenderer>();
        tableSet = table.sprite;
        potStands = pot.sprite;
        sleeperHome = sleeper.transform.localPosition;
        if (Story.IsDone("Ashford_Square")) StoryFlags.Set(InShop);
        Rest();
        if (Back) Merchant();
        Running = (TalkDue || SwordDue) && !NoticeDue; // before the screen fades in
        if (TalkDue || SwordDue) Talks.Prepare("Ashford_3", "Ashford_4", "Ashford_5", "Ashford_6", "Ashford_8");
        if (!TalkDue) return;
        if (LampIsOut) { AtTheWindow(); return; }
        room.DoorIsOpen = true;
        Her.position = lockSpot;
        Pose(smile[0]);
    }

    IEnumerator Start()
    {
        if (!TalkDue && !SwordDue) yield break;
        // While the screen is still black: where the part that comes begins. In the free part he stays where he was.
        yield return Arrival(() =>
        {
            if (NoticeDue) return;
            if (TalkDue) Waypoint.MovePlayer(LampIsOut ? heTalks : heStarts);
            else if (NightDue) Waypoint.MovePlayer(heTalks);
            else LieDown(true);
        });
        while (GamePause.IsPaused) yield return null;

        if (TalkDue)
        {
            if (!LampIsOut)
            {
                yield return Skippable(PartThree(), "Ashford_3_Skip", costs: Affinity.Elda);
                if (Skipped)
                {
                    TeaIsServed();
                    yield return ScreenFade.To(0f, 0.5f);
                }
                yield return Skippable(PartFour(), "Ashford_4_Skip", costs: Affinity.Elda);
                room.outside = 0f;
                StoryFlags.Set(LampOut); // every flag only now: a save made before starts the part again
                if (Skipped)
                {
                    Rest();
                    AtTheWindow();
                    HeStandsAtTheCounter();
                    yield return ScreenFade.To(0f, 0.5f);
                }
            }
            if (NoticeDue) yield return HeLooksAround();
            yield return Skippable(PartFive(), "Ashford_5_Skip", costs: Affinity.Elda);
            StoryFlags.Set(Over); // before Rest(): the notice stays off the wall
            Rest();
            ShowHero();
            if (Skipped)
            {
                HeStandsAtTheCounter();
                yield return ScreenFade.To(0f, 0.5f);
            }
        }
        if (NightDue)
        {
            yield return Skippable(Night(), "Ashford_6_Skip", costs: Affinity.Elda);
            yield return ScreenFade.To(1f, 1f);
            LieDown(true); // the save keeps this place
            StoryFlags.Set(Slept);
            if (!StoryFlags.Has(Affinity.SkippedFlag(Affinity.Elda))) StoryFlags.Set(Affinity.ListenedFlag(Affinity.Elda)); // shown as soon as it is light
            yield return Wait(0.7f);
        }
        yield return Careful(Morning());
        ScreenFade.Set(0f);
        yield return Careful(TakeTheSword());
        StoryFlags.Set(LeftForGate);
        ShowHero();
        Rest();
        GiveBack();
    }

    void OnDisable() { Clickables.Remove(this); if (tipOn) TipBox.Hide(); }

    void OnDestroy()
    {
        PutDownCup();
        if (swordAway && held != null) held.Instead = null; // the hero goes on to the next zone
        if (Running) GiveBack();
    }

    void LateUpdate()
    {
        if (Running) HideHud();
        Hands();
    }

    // ------------------------------------------------------------ what he holds

    HeldSword held;
    Sprite drinking, beforeDrink; // his body while he drinks, and what it was
    bool swordAway;

    // No sword in his hand while they talk and drink. The Animator writes the body every frame, so the drinking goes on top of it here.
    void Hands()
    {
        if (held == null && Hero != null) held = Hero.GetComponentInChildren<HeldSword>(true);
        if (held == null) return;
        bool away = drinking != null || (Running && TalkDue);
        if (away) held.Instead = new Sprite[0];
        else if (swordAway) held.Instead = null;
        swordAway = away;
        if (drinking != null) held.body.sprite = drinking;
    }

    void Drink(int frame)
    {
        if (held == null) return;
        if (drinking == null) beforeDrink = held.body.sprite;
        drinking = HeroOutfits.Dress(drink[frame]);
        Hands();
    }

    void PutDownCup()
    {
        if (drinking == null) return;
        drinking = null;
        if (held != null) held.body.sprite = beforeDrink;
    }

    void GiveBack()
    {
        ShowHero();
        GiveControl();
    }

    // To trade, once he has the boots (BootsScene, Trade.IsOpen). He uses her from in front of the counter (where they talked), or from beside her behind it.
    void Merchant()
    {
        Vector2 down = Vector2.down * (0.4375f * people);
        Vector2 hers = counterSpot + down, his = heTalks + down; // feet
        elda.gameObject.AddComponent<TownMerchant>().Set(Rect.MinMaxRect(hers.x - 1.2f, his.y - 0.3f, hers.x + 1.2f, hers.y + 1f), his, hers, people);
    }

    // As the room is when nothing happens: she stands behind the counter and looks at him. Gone from the morning until the fight is over.
    void Rest()
    {
        room.DoorIsOpen = Story.IsDue("Ashford_Gate");
        elda.gameObject.SetActive(!Gone);
        elda.look = Vector2.zero;
        Pose(null);
        Her.position = counterSpot;
        her.color = Color.white;
        arms.enabled = carried.enabled = cupInHand.enabled = stream.enabled = false;
        arms.transform.position = counterSpot; // she may have been writing
        PutDownCup();
        herPlace.enabled = false;
        room.lampsOut = 0f;
        sleeper.enabled = blanket.enabled = false;

        // The tea stays on the counter from the first evening on. In the morning his cup stands where he slept.
        // All cleared away when she is back; the small table stays empty.
        bool made = LampIsOut, tea = made && !Back, slept = StoryFlags.Has(Slept) && !Back;
        table.sprite = made ? tableEmpty : tableSet;
        pot.enabled = herCup.enabled = tea;
        PotRests();
        Put(herCup, cupPlace, cupEmpty);
        hisCup.enabled = tea && !slept;
        Put(hisCup, cupForHim, cupFull);
        floorCup.enabled = slept;
        notice.enabled = !StoryFlags.Has(Over);
        inHerHands.enabled = false;
        ledger.enabled = false;
        sleeper.transform.localPosition = sleeperHome;
        heap.enabled = slept; // it stays where he left it
        HeapOnFloor();
    }

    void HeapOnFloor()
    {
        heap.sortingLayerName = "Default"; // he walks over it
        heap.sortingOrder = -80;
    }

    static void Put(SpriteRenderer thing, Vector2 at, Sprite picture = null)
    {
        thing.transform.position = at;
        if (picture != null) thing.sprite = picture;
    }

    // ------------------------------------------------------------ after a skipped part

    // As part 3 ends: the door is locked, his tea stands before him and she is behind the counter.
    void TeaIsServed()
    {
        Rest();
        table.sprite = tableEmpty;
        pot.enabled = hisCup.enabled = true;
        HeStandsAtTheCounter();
    }

    void HeStandsAtTheCounter()
    {
        Hero.Movement.Lead(Vector2.zero);
        Waypoint.MovePlayer(heTalks);
        Hero.Movement.Face(Vector2.up);
    }

    // ------------------------------------------------------------ part 3

    IEnumerator PartThree()
    {
        // She lets him in first. He goes on to the counter, and behind his back she turns the key: not a sound, he never looks.
        Beside(HeComesIn());
        yield return Wait(0.7f);
        room.DoorIsOpen = false;
        Sfx.Play(Sound.Door);
        yield return Wait(0.5f);
        Beside(HeGoesToTheCounter());
        Pose(smile[1]);
        yield return Wait(0.9f);
        yield return AtTheDoor(0.13f, 0.09f);
        Pose(smile[2]);
        yield return AtTheDoor(0.25f, 0.5f);
        Pose(smile[3]);
        yield return Wait(0.46f);
        Pose(smile[2]);
        yield return Wait(0.45f);
        yield return AtTheDoor(0.13f, 0.09f);
        Pose(smile[0]);
        yield return AtTheDoor(0f, 0.7f);

        // The tea stands on the small table. She brings it to the counter.
        foreach (var to in toTable) yield return Walk(to, Brisk);
        elda.look = Vector2.left;
        Pose(null);
        yield return Wait(0.4f);
        table.sprite = tableEmpty;
        Sfx.Play(Sound.Cup);
        carried.enabled = true;
        yield return Wait(0.35f);
        foreach (var to in tableToCounter) yield return Walk(to, Brisk);
        carried.enabled = false;
        elda.look = Vector2.down;
        Pose(null);
        pot.enabled = hisCup.enabled = true;
        PotRests();
        Put(hisCup, cupPlace, cupEmpty);
        Sfx.Play(Sound.Cup);
        yield return Wait(0.6f);

        yield return LiftPot(1f, 0.45f);
        yield return PourInto(hisCup);
        yield return LiftPot(0f, 0.4f);
        Sfx.Play(Sound.Cup, 0.7f);
        yield return Wait(0.4f);
        Lean(true); // she slides it over to him
        Sfx.Play(Sound.Cup, 0.8f);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            Put(hisCup, Snap(Vector2.Lerp(cupPlace, cupForHim, Mathf.SmoothStep(0f, 1f, t / 0.5f))));
            yield return null;
        }
        Put(hisCup, cupForHim);
        yield return Wait(0.25f);
        Lean(false);
        yield return Say("Ashford_3_Tea");
        yield return HeDrinks();
        yield return Say("Ashford_3_Road");
        yield return WritesInHerLedger();
        yield return Say("Ashford_3_Menu");
    }

    // She writes "east road" and draws a line through it. The close shot comes over this as soon as there is a picture for it.
    IEnumerator WritesInHerLedger()
    {
        yield return Wait(0.4f);
        ledger.sprite = ledgerBlank;
        ledger.enabled = true;
        Sfx.Play(Sound.Page, 0.8f);
        Lean(true);
        yield return Wait(0.6f);
        yield return Scribble(8);
        ledger.sprite = ledgerWritten;
        yield return Wait(0.4f);
        if (ledgerFrames != null && ledgerFrames.Length == LedgerTimes.Length) yield return Film(ledgerFrames, LedgerTimes);
        yield return Scribble(4); // the line through it
        yield return Wait(0.7f);
        Lean(false);
        ledger.enabled = false;
        Sfx.Play(Sound.Page, 0.6f);
        yield return Wait(0.4f);
    }

    IEnumerator Scribble(int strokes)
    {
        Vector3 rest = arms.transform.position;
        for (int i = 0; i < strokes; i++)
        {
            arms.transform.position = rest + Vector3.right * ((i % 2 == 0 ? 2f : 0f) * Pixel);
            yield return Wait(0.11f);
        }
        arms.transform.position = rest;
    }

    // ------------------------------------------------------------ part 4

    // The lamp outside. She pours her own cup while she talks, and stops halfway.
    IEnumerator PartFour()
    {
        yield return Wait(0.3f);
        yield return Say("Ashford_4_Dull");
        herCup.enabled = true;
        Put(herCup, cupPlace, cupEmpty);
        Sfx.Play(Sound.Cup, 0.7f);
        yield return Wait(0.3f);
        Beside(LiftPot(0.6f, 1.1f));
        yield return Say("Ashford_4_Burns");
        yield return Wait(0.3f);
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
        elda.look = Vector2.left; // to the window
        yield return Silence(1.6f);
        elda.look = Vector2.down;
        yield return Wait(0.5f);
        yield return Say("Ashford_4_Cool");
        yield return LiftPot(0f, 0.6f);
        Sfx.Play(Sound.Cup, 0.7f);
        yield return Wait(0.6f);
        foreach (var to in counterToWindow) yield return Walk(to, Calm);
        AtTheWindow();
        yield return Silence(0.8f);
        yield return Say("Ashford_4_Touch");
    }

    IEnumerator HeComesIn()
    {
        yield return WalkHero(heStarts + Vector2.up * (0.6f * people), HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
    }

    IEnumerator HeGoesToTheCounter()
    {
        yield return Wait(0.5f);
        yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
    }

    // She stands this much closer to it (at size 1).
    IEnumerator AtTheDoor(float down, float seconds)
    {
        Her.position = lockSpot + Vector2.down * (down * people);
        yield return Wait(seconds);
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

    // ------------------------------------------------------------ the tea

    static readonly Vector2 OverCup = new Vector2(0.2f, 0.3f), Fall = new Vector2(0f, 0.18f);
    float lifted; // 0 the pot stands on the counter, 1 it is over the cup

    static Vector2 Snap(Vector2 at) => new Vector2(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f);

    void PotRests()
    {
        lifted = 0f;
        Put(pot, potPlace, potStands);
    }

    IEnumerator LiftPot(float to, float seconds)
    {
        float from = lifted;
        pot.sprite = potStands;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            LiftedTo(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        LiftedTo(to);
    }

    void LiftedTo(float how)
    {
        lifted = how;
        // Up first, then over.
        Vector2 over = cupPlace + OverCup;
        pot.transform.position = Snap(new Vector2(Mathf.Lerp(potPlace.x, over.x, how * how), Mathf.Lerp(potPlace.y, over.y, Mathf.Sqrt(how))));
    }

    IEnumerator PourInto(SpriteRenderer cup)
    {
        pot.sprite = potPours;
        yield return Wait(0.15f);
        stream.enabled = true;
        stream.transform.position = cupPlace + Fall;
        Sfx.Play(Sound.Pour);
        yield return Wait(0.6f);
        cup.sprite = cupFull;
        yield return Wait(0.55f);
        stream.enabled = false;
        yield return Wait(0.1f);
        pot.sprite = potStands;
    }

    // From the side, or his head hides it.
    IEnumerator HeDrinks()
    {
        yield return Wait(0.3f);
        hisCup.sprite = saucer;
        Hero.Movement.Face(Vector2.right);
        Hands(); // finds his body
        if (drink != null && drink.Length == 3 && held != null)
        {
            yield return null; // turned before the first frame goes over him
            Drink(0);
            Sfx.Play(Sound.Cup, 0.5f);
            yield return Wait(0.6f);
            Drink(1);
            yield return Wait(0.12f);
            Drink(2);
            yield return Wait(0.1f);
            Sfx.Play(Sound.Sip);
            yield return Wait(1.1f);
            Drink(1);
            yield return Wait(0.12f);
            Drink(0);
            yield return Wait(0.45f);
            PutDownCup();
        }
        else
        {
            cupInHand.enabled = true;
            cupInHand.transform.position = Snap((Vector2)Hero.transform.position + new Vector2(0.13f, -0.3f) * people);
            Sfx.Play(Sound.Cup, 0.5f);
            yield return Wait(0.7f);
            cupInHand.transform.position = Snap((Vector2)Hero.transform.position + new Vector2(0.13f, -0.2f) * people);
            yield return Wait(0.15f);
            Sfx.Play(Sound.Sip);
            yield return Wait(1.1f);
            cupInHand.transform.position = Snap((Vector2)Hero.transform.position + new Vector2(0.13f, -0.3f) * people);
            yield return Wait(0.5f);
            cupInHand.enabled = false;
        }
        hisCup.sprite = cupFull;
        Sfx.Play(Sound.Cup, 0.7f);
        Hero.Movement.Face(Vector2.up);
        yield return Wait(0.4f);
    }

    // ------------------------------------------------------------ the player may look around

    void AtTheWindow()
    {
        Her.position = windowSpot;
        elda.look = Vector2.up;
        Pose(null);
        herPlace.transform.position = windowSpot;
        herPlace.enabled = true;
    }

    static Vector2 HisFeet => (Vector2)Hero.transform.position + Vector2.down * (0.4375f * Hero.transform.localScale.y);

    IEnumerator HeLooksAround()
    {
        AtTheWindow();
        ShowHero();
        GiveBack();
        wasAtDoor = true; // a game loaded right at the door: only when he comes back to it
        while (true)
        {
            bool free = NothingElse;
            bool atDoor = street.HeroIsAtIt;
            if (free && atDoor && !wasAtDoor)
            {
                Tip(false);
                Running = true;
                Hero.Movement.Lead(Vector2.zero);
                Sfx.Play(Sound.Door, 0.4f);
                yield return Say("Ashford_4_Locked");
                GiveBack();
            }
            wasAtDoor = atDoor;

            bool here = free && noticeReach.Contains(HisFeet);
            Tip(here);
            noticeWaits = free;
            if (here && (noticeClicked || GameInput.InteractPressed && PlayerInteractor.KeyTarget == null && DialogueSystem.Instance.ClosedFrame != Time.frameCount)) break;
            noticeClicked = false;
            yield return null;
        }
        Tip(false);
        noticeWaits = noticeClicked = false;
        Running = true;
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        StoryFlags.Set(ReadNotice);
    }

    bool noticeWaits, noticeClicked;
    void OnEnable() => Clickables.Add(this);

    bool IClickable.CanClick => noticeWaits;
    bool IClickable.IsUnder(Vector2 point) => new Rect(noticeReach.x, noticeReach.y, noticeReach.width, noticeReach.height + 2f).Contains(point);
    Vector2 IClickable.Spot => Clickables.OverFeet(noticeReach.center);
    bool IClickable.InReach => noticeReach.Contains(HisFeet);
    void IClickable.Use() => noticeClicked = true;

    void Tip(bool on)
    {
        if (on) TipBox.Show(GameInput.LessonKeys, noticePrompt);
        else if (tipOn) TipBox.Hide();
        tipOn = on;
    }

    // ------------------------------------------------------------ part 5

    IEnumerator PartFive()
    {
        AtTheWindow(); // also if something went wrong before, or the game was closed after the notice
        ShowHero();
        yield return Say("Ashford_5_Notice");
        yield return Wait(0.4f);
        Beside(Glimpse(gateView, 2.2f)); // past the dark lamp
        yield return Wait(1.2f);
        Hero.Movement.Lead(Vector2.zero); // the picture covers everything: he may have stood behind the counter
        Waypoint.MovePlayer(heTalks);
        Hero.Movement.Face(Vector2.left);
        yield return Wait(2.3f);
        yield return Say("Ashford_5_Rank");
        elda.look = Vector2.right; // she turns from the window
        yield return Wait(0.5f);
        yield return Say("Ashford_5_Wrote");
        yield return Silence(1.2f);

        // Back behind the counter, and the notice comes down.
        herPlace.enabled = false;
        for (int i = counterToWindow.Length - 2; i >= 0; i--) yield return Walk(counterToWindow[i], Calm);
        yield return Walk(counterSpot, Calm);
        Hero.Movement.Face(Vector2.up);
        yield return TakeTheNotice();
        yield return Say("Ashford_5_Safe");
        Hero.Movement.Face(Vector2.left); // he is the one who looks away
        yield return Silence(1.4f);
        inHerHands.sprite = noticeFolded;
        Sfx.Play(Sound.Page, 0.8f);
        yield return Wait(1.1f);
        inHerHands.enabled = false; // into her pocket
        Sfx.Play(Sound.Page, 0.4f);
        yield return Silence(1.2f);
        Hero.Movement.Face(Vector2.up);
        yield return Say("Ashford_5_Stay");
        yield return Wait(0.6f);
    }

    IEnumerator TakeTheNotice()
    {
        yield return Walk(underNotice, Calm);
        elda.look = Vector2.up;
        Pose(null);
        yield return Wait(1f); // she looks at it
        Pose(reach);
        yield return Wait(0.5f);
        notice.enabled = false;
        Sfx.Play(Sound.Page);
        yield return Wait(0.25f);
        Pose(null);
        yield return Wait(0.5f);
        yield return Walk(counterSpot, Calm);
        elda.look = Vector2.down;
        Pose(null);
        inHerHands.sprite = noticeHeld;
        inHerHands.enabled = true;
        yield return Silence(1f);
    }

    // ------------------------------------------------------------ 6. the night

    IEnumerator Night()
    {
        elda.look = Vector2.down;
        if (Vector2.Distance(Hero.transform.position, heTalks) > 0.1f) yield return WalkHero(heTalks, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        yield return Silence(0.8f);

        // She puts out the lamps, one by one, and he lies down.
        bool lies = false;
        Beside(HeLiesDown(() => lies = true));
        for (int i = 0; i < atLamps.Length; i++)
        {
            if ((Vector2)Her.position != atLamps[i]) yield return Walk(atLamps[i], Calm);
            elda.look = i == 0 ? Vector2.down : Vector2.up;
            Pose(null);
            yield return Wait(0.3f);
            bool last = i == atLamps.Length - 1;
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                room.lampsOut = i + Mathf.Max(0.01f, t / 0.25f);
                if (last) her.color = Color.Lerp(Color.white, InTheDark, t / 0.25f);
                yield return null;
            }
            room.lampsOut = i + 1;
            if (last) her.color = InTheDark;
            yield return Wait(0.35f);
        }
        foreach (var to in toChair) yield return Walk(to, Calm);
        elda.look = Vector2.down;
        Pose(sitting);
        while (!lies) yield return null;

        yield return Silence(0.8f);
        yield return Say("Ashford_6_Hour");
        // Awake, both of them.
        yield return Silence(0.8f);
        yield return Say("Ashford_6_Asleep");
        yield return Silence(2.4f); // a long silence
        yield return Say("Ashford_6_Heard");
        yield return Silence(2.2f); // a long pause
        yield return Say("Ashford_6_Miss");
        yield return Silence(0.6f);
        sleeper.sprite = sleeperFrames[0];
        yield return Silence(1f);
    }

    static readonly Color InTheDark = new Color(0.07f, 0.07f, 0.12f); // only a shape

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

    // ------------------------------------------------------------ the morning, and part 8

    // Light, a blanket and a cup that weren't there, and she is behind the counter already. The clock starts here.
    IEnumerator Morning()
    {
        StoryFlags.Set(Town.Day);
        if (DayClock.Hour != (int)(DayClock.Morning / 60f)) DayClock.Sleep(); // closed in the middle and begun again, it is the same morning
        Rest();
        LieDown(true);
        elda.look = Vector2.down;
        yield return Wait(0.3f);
        yield return ScreenFade.To(0f, 1.4f); // a loaded game is there already
        yield return Silence(0.8f);
        yield return Frames((1, 1f), (0, 0.15f), (1, 1.2f));
        blanket.enabled = false;
        heap.enabled = true;
        heap.sortingLayerName = sleeper.sortingLayerName; // over his legs
        heap.sortingOrder = sleeper.sortingOrder + 1;
        yield return Frames((2, 0.3f), (3, 0.9f), (4, 0.12f), (3, 0.9f));
        yield return Say("Ashford_6_Morning");
        yield return Silence(1.2f);
    }

    // He still sits where he slept.
    IEnumerator TakeTheSword()
    {
        elda.look = Vector2.down;
        yield return Wait(0.3f);
        yield return AtCounter(1, 0.14f);
        Sfx.Play(Sound.Rummage);
        yield return AtCounter(2, 0.7f);
        yield return AtCounter(1, 0.11f);
        Sfx.Play(Sound.Steel);
        yield return AtCounter(3, 0.7f);
        yield return Say("Ashford_8_Sword");
        yield return Wait(0.3f);
        yield return Frames((5, 0.5f), (3, 0.3f), (6, 0.3f));
        HeapOnFloor();
        yield return Frames((7, 0.25f), (8, 0.3f));
        ShowHero();
        sleeper.enabled = false;
        Hero.Movement.Face(Vector2.right);

        // Behind the counter nobody sees the sword; from its end on she carries it upright.
        yield return Walk(counterToDoor[0], Brisk);
        for (int i = 1; i < counterToDoor.Length; i++)
        {
            bool last = i == counterToDoor.Length - 1;
            if (last)
            {
                Sfx.Play(Sound.Lock); // she unlocks it
                yield return Wait(0.7f);
                room.DoorIsOpen = true;
                Sfx.Play(Sound.Door);
                yield return Wait(0.3f);
                StartCoroutine(FadeHer(0.45f));
            }
            yield return Walk(counterToDoor[i], Brisk, withSword: true);
            Hero.Movement.Face(Vector2.down);
        }
        yield return Wait(0.3f);
    }

    IEnumerator FadeHer(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            her.color = new Color(1f, 1f, 1f, 1f - t / seconds);
            yield return null;
        }
        her.color = Color.clear;
    }

    IEnumerator AtCounter(int cell, float seconds)
    {
        Pose(sword[cell]);
        herShadow.gameObject.SetActive(false); // the counter hides it
        yield return Wait(seconds);
    }

    // ------------------------------------------------------------ her pictures

    void Pose(Sprite cell)
    {
        elda.pose = cell;
        herShadow.gameObject.SetActive(cell != null && System.Array.IndexOf(steps, cell) < 0 && System.Array.IndexOf(swordSteps, cell) < 0); // only those have their own
        if (cell != null) her.sprite = cell;
    }

    // Speed and pictures belong together, or her feet slide.
    IEnumerator Walk(Vector2 to, float step, bool withSword = false)
    {
        Vector2 way = to - (Vector2)Her.position;
        int row = Mathf.Abs(way.x) > Mathf.Abs(way.y) ? (way.x < 0f ? 1 : 2) : way.y < 0f ? 0 : 3;
        elda.look = way;
        if (carried.enabled)
        {
            carried.sortingOrder = row == 3 ? -1 : 1; // before her, whichever way she goes
            carried.transform.localPosition = new Vector3(row == 1 ? -0.2f : row == 2 ? 0.2f : 0f, 0.24f, 0f);
        }
        int heard = 0;
        for (float t = 0f; (Vector2)Her.position != to; t += Time.unscaledDeltaTime)
        {
            int n = (int)(t / step);
            Pose(withSword ? swordSteps[n % 6] : steps[row * 6 + n % 6]);
            if (n / 3 > heard) { heard = n / 3; Sfx.Play(Zones.StepSound, 0.5f); }
            Her.position = Vector2.MoveTowards(Her.position, to, Stride * people / (6f * step) * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    // One hand on the counter: her body stays behind it, her arm lies on it.
    internal void Lean(bool on)
    {
        Pose(on ? leanBody : null);
        herShadow.gameObject.SetActive(false); // the counter hides it
        arms.enabled = on;
        arms.sprite = leanArm;
    }

    // ------------------------------------------------------------ him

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
}
