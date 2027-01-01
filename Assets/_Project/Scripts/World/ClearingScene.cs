using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The first minutes of a new game, right after the prologue video: the hero wakes in the magic circle at night, dark smoke
/// closes in, words are cut into the ground, then tips teach the controls (sword in the rock, slimes, points) and the warp
/// stone at the far end of the road takes him to Ashford. The words are in Dialogue/Clearing_*, everything is placed by Tools > OpenWorld > Build Clearing.
/// Its parts are in the list of the story (Clearing.txt), each ends with a flag, so a save made halfway goes on from there. Once <see cref="Done"/> is set <see cref="DayClock"/> decides the time and
/// the stone is an ordinary altar (its Waypoint takes over: world map, arriving from Ashford).
/// </summary>
[DefaultExecutionOrder(-50)] // the flags for older saves must be set before EnemyGroup and ItemPickup look at them
public class ClearingScene : StoryScene, IClickable
{
    public const string Awake_ = "Clearing_Awake", FirstSlime = "Clearing_FirstSlime", Slimes = "Clearing_Slimes", Done = "Clearing_Done", ScreenSeen = "Clearing_Screen", SwordId = "ArrivalSword";
    const string ScreenComes = "Clearing_ScreenComes"; // set before the slimes die, so older saves that are past them don't get the blue screen
    const string Moved = "Tip_Move", Dashed = "Tip_Dash", Attacked = "Tip_Attack", Levelled = "Tip_Level", Skilled = "Tip_Skill", TomeTold = "Tip_Tome";
    public const string TomeId = "ClearingTome";

    [Header("Night")]
    public Light2D sky;
    public Color nightColor = new Color(0.28f, 0.34f, 0.58f), dayColor = Color.white;
    public DayNightLook look;      // camera filters and small moving things
    public GameObject nightLights; // the glow of the circle, moonlight on what matters
    public GameObject[] moonRims;  // a thin lit edge on the rock and the warp stone

    [Header("Waking up")]
    public Transform spawn;
    public SpriteRenderer waker;   // the lying hero, shown instead of the real one
    public Sprite[] wakeFrames;    // 0 asleep, 1 eyes open, 2 rising, 3 looks right, 4 blink, 5 looks left, 6 crouching up, 7 side, 8 front
    public SpriteRenderer circle;  // glows while he sleeps, then goes out as in the prologue video
    public Light2D circleLight;
    public SpriteRenderer groundText;
    public Light2D wordsLight;     // moonlight on them
    public SpriteRenderer wordsEdge; // a pale line around them, so they can be read at night
    public Material unlit, smoke;

    [Header("Sword and slimes")]
    public SpriteRenderer rock;
    public Sprite rockEmpty;
    public EnemyGroup firstGroup, restGroup;

    [Header("The tome the last slime drops")]
    public ItemPickup tome; // switched off until then
    const float TomeTipStays = 6f;
    Item tomeItem; // kept: the object goes when it is picked up
    Vector3 lastSlime;
    bool slimeSeen;
    float tomeToldAt = -1f;
    static bool TomeTaken => Has("Taken_" + TomeId);

    [Header("The blue screen at level 2")]
    public LevelScreen levelScreen;
    public ScreenBox screenBox;
    public string screenTitle;
    public string[] screenLines;

    [Header("Warp stone")]
    public Transform stone;
    public SpriteRenderer stoneGlow;
    public Light2D stoneLight;
    public Waypoint stoneAltarHere;  // at its foot; does the work once he has been to Ashford
    public string stoneZone = "Village", stoneAltar = "Waypoint_ToRoad";

    // The end of the prologue video: it glows, goes out in six steps, and only a faint dark trace is left.
    const float CircleGlows = 1f, CircleFades = 2.6f, CircleBright = 0.6f, CircleDim = 0.22f;
    const int CircleSteps = 6;
    static readonly Color CircleTrace = new Color(0.13f, 0.15f, 0.24f, 0.3f);

    const float StoneReach = 1.9f, StoneBrightness = 0.8f;
    // Until the sword is worn he can't go further down than this, this far below where he woke.
    const float SwordLine = 3.6f, TipStays = 4f;
    BoxCollider2D swordWall;
    Collider2D heroBody;
    float triedAt = -100f;

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    MistVfx mist;
    SpriteRenderer cover;
    NightFade moonlight; // nightLights and moonRims
    float shownDark = -1f;
    bool storyNight; // until ShowTime says otherwise: not yet while the screen goes white at the stone
    bool ready, firstAwake, restAwake, wasLit;
    Vector3 lastSpot;
    float walked;

    static bool Has(string flag) => StoryFlags.Has(flag);
    static bool HasSword => PlayerCombatStats.Instance != null && PlayerCombatStats.Instance.HasWeapon;
    static bool StoneDone => Story.IsDone("Clearing_Stone");
    static bool SwordTaken => Has("Taken_" + SwordId);

    // ------------------------------------------------------------ start

    void Awake()
    {
        // Saves from before this scene, when Elda was here.
        if (Has("SlimesCleared") || Has("Arrival_Done") || Has("Place_Village") || Has("Place_DGrade")) Finish();
        else if (Has("Played_Elda_Arrival")) StoryFlags.Set(Awake_);
        if (tome != null) tomeItem = tome.item;
        if (!Has(Slimes)) StoryFlags.Set(ScreenComes);
        else if (!Has(ScreenComes)) StoryFlags.Set(ScreenSeen);

        if (!StoneDone) Talks.Prepare("Clearing");
        waker.enabled = false;
        groundText.enabled = Has(Awake_);
        LightWords();
        GlowCircle(Has(Awake_) ? 0f : 1f);
        SetAsleep(firstGroup, true);
        SetAsleep(restGroup, true);
        foreach (var h in GetComponentsInChildren<Health>()) h.Damaged += OnSlimeHurt;
        ShowTime();
        if (!Story.IsDue("Clearing_Wake")) return;

        // Before the screen fades in, so he is never seen standing.
        Running = true;
        GamePause.Request(this);
        HideHero();
        Grow(waker.transform.parent); // he lies, sits and stands up as big as he walks
        waker.sprite = wakeFrames[0];
        waker.enabled = true;
        Emote.StandIn = waker;
    }

    IEnumerator Start()
    {
        yield return Arrival();
        ShowTime();
        if (Running && !StoneDone) yield return WakeUp();
        else if (Running) StopRunning();
        lastSpot = Hero.transform.position;
        ready = true;
    }

    // Everything here counts as played.
    void Finish()
    {
        foreach (var flag in new[] { Awake_, FirstSlime, Slimes, Done }) StoryFlags.Set(flag);
        foreach (var group in new[] { firstGroup, restGroup })
            foreach (Transform slime in group.transform) slime.gameObject.SetActive(false);
    }

    void ShowTime()
    {
        storyNight = !StoneDone;
        ShowSky(storyNight ? 1f : DayClock.Dark);
        SetAltars();
    }

    void ShowSky(float dark)
    {
        if (dark == shownDark) return;
        shownDark = dark;
        if (sky != null) sky.color = Color.Lerp(dayColor, nightColor, dark);
        if (look != null) look.Show(dark);
        moonlight ??= new NightFade(moonRims.Append(nightLights).ToArray());
        moonlight.Show(dark);
    }

    // He gives his name at the stone before it is an altar like the others.
    static bool StoneFirst => !StoneDone || !HeroName.Known;

    void SetAltars()
    {
        if (stoneAltarHere != null) stoneAltarHere.heldBack = StoneFirst;
    }

    void OnDestroy()
    {
        TipBox.Hide();
        Sfx.Hush();
        if (Running) StopRunning();
    }

    void StopRunning()
    {
        Running = false;
        waker.enabled = false;
        Waypoint.Show(hidden);
        hidden.Clear();
        ShowHud();
        GamePause.Release(this);
    }

    // The waking pictures are cut like the walking ones: the same size and the same spot, so he does not jump.
    void Grow(Transform lying)
    {
        float size = Hero.transform.localScale.y;
        lying.localScale = new Vector3(size, size, 1f);
        Vector3 at = lying.position;
        lying.position = new Vector3(at.x, at.y, -0.4375f * size); // sorted by his feet
    }

    void HideHero()
    {
        foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
    }

    // ------------------------------------------------------------ waking up, mist, message (the game is paused)

    IEnumerator Show(params (int frame, float seconds)[] frames)
    {
        foreach (var (frame, seconds) in frames) { waker.sprite = wakeFrames[frame]; yield return Wait(seconds); }
    }

    IEnumerator WakeUp()
    {
        Waypoint.MovePlayer(spawn.position);
        yield return FadeCircle();
        yield return Show((0, 0.8f), (1, 0.8f), (0, 0.12f), (1, 0.6f), (2, 0.15f), (3, 0.6f));
        yield return Say("Clearing_Wake");
        yield return Show((5, 0.8f), (3, 0.8f), (4, 0.12f), (3, 0.3f));
        yield return Say("Clearing_Look");
        yield return Show((6, 0.18f), (7, 0.2f), (8, 0.3f));

        mist = new GameObject("Mist").AddComponent<MistVfx>();
        mist.transform.SetParent(transform, false);
        mist.Build(smoke, unlit, spawn.position + Vector3.up * 0.4f);
        Sfx.Play(Sound.Mist);
        yield return mist.CloseIn(4.4f);
        yield return Say("Clearing_Mist");
        yield return Wait(0.6f);
        Vector3 words = groundText.transform.position;
        yield return mist.Slash(words + new Vector3(-1.6f, 0f), 62f);
        yield return mist.Slash(words + new Vector3(1.5f, 0.1f), -55f);
        yield return mist.Slash(words, 8f);
        groundText.enabled = true;
        yield return Wait(0.35f);
        yield return mist.TearApart(1.1f);
        Destroy(mist.gameObject);
        yield return Wait(0.5f);
        yield return Say("Clearing_Carved");

        StopRunning();
        StoryFlags.Set(Awake_); // only now: a save made before starts from the beginning
    }

    // Only once they are there: it would give them away.
    void LightWords()
    {
        wordsLight.enabled = groundText.enabled;
        if (wordsEdge != null) wordsEdge.enabled = groundText.enabled;
    }

    void GlowCircle(float glow)
    {
        circle.color = Color.Lerp(CircleTrace, Color.white, glow);
        circleLight.intensity = Mathf.Lerp(CircleDim, CircleBright, glow);
    }

    IEnumerator FadeCircle()
    {
        for (float t = 0f; t < CircleGlows; t += Time.unscaledDeltaTime)
        {
            GlowCircle((int)(t * 3f) % 2 == 0 ? 1f : 0.9f);
            yield return null;
        }
        for (int step = 1; step <= CircleSteps; step++)
        {
            GlowCircle(1f - (float)step / CircleSteps);
            yield return Wait(CircleFades / CircleSteps);
        }
    }

    // ------------------------------------------------------------ every frame

    void LateUpdate()
    {
        if (Running && GamePause.IsPaused) HideHud(); // not yet during the golden burst: the XP bar fills up
    }

    void Update()
    {
        if (!storyNight) ShowSky(DayClock.Dark);
        if (SwordTaken) rock.sprite = rockEmpty;
        LightWords();

        bool lit = StoneDone || Story.IsDue("Clearing_Stone");
        if (lit && !wasLit && ready && !StoneDone) Sfx.Play(Sound.Arrive);
        wasLit = lit;
        float glow = Mathf.MoveTowards(stoneGlow.color.a, lit ? 1f : 0f, Time.unscaledDeltaTime / 1.2f);
        stoneGlow.color = new Color(1f, 1f, 1f, glow);
        stoneLight.intensity = glow * StoneBrightness * (0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 2f));

        if (!ready || Running) return;
        SetAltars();
        if (Zones.Travelling || RespawnManager.IsDying || Hero == null) { TipBox.Hide(); return; }

        BarTheWay();
        WakeSlimes();
        DropTome();
        // Three slimes are exactly level 2; whatever happened to one of them, he must get there.
        var exp = Hero.Experience;
        if (Has(Slimes) && !Has(Done) && exp.currentLevel < 2) exp.AddExperience(Mathf.CeilToInt(exp.requiredExp - exp.currentExp));
        if (Story.IsDue("Clearing_Level"))
        {
            TipBox.Hide(); // they wait for it
            if (!GamePause.IsPaused) StartCoroutine(BlueScreen());
            return;
        }
        if (!StoneDone) WatchTips();
        ShowTip(lit);
    }

    // ------------------------------------------------------------ not without the sword

    // A wall nobody sees, across the whole map. Only solid while he is above it, so it can never shut him in below.
    void BarTheWay()
    {
        bool barred = !HasSword && !Has(Slimes) && !Has(Done);
        if (swordWall == null)
        {
            if (!barred) return;
            swordWall = new GameObject("SwordWall").AddComponent<BoxCollider2D>();
            swordWall.transform.SetParent(transform, false);
            swordWall.transform.position = new Vector3(spawn.position.x, spawn.position.y - SwordLine);
            swordWall.size = new Vector2(120f, 0.4f);
            swordWall.enabled = false;
        }
        if (heroBody == null && !Hero.TryGetComponent(out heroBody)) return;
        float wall = swordWall.transform.position.y;
        float feet = heroBody.bounds.min.y;
        swordWall.enabled = barred && (swordWall.enabled ? feet > wall : feet > wall + 0.21f);
        if (swordWall.enabled && feet < wall + 0.35f) triedAt = Time.time;
    }

    // ------------------------------------------------------------ slimes: one, then the others

    void WakeSlimes()
    {
        if (!firstAwake && HasSword) { firstAwake = true; SetAsleep(firstGroup, false); }
        if (!restAwake && Has(FirstSlime) && HasSword) { restAwake = true; SetAsleep(restGroup, false); }
    }

    void OnSlimeHurt(float amount, Vector2? from)
    {
        StoryFlags.Set(Attacked);
        firstAwake = restAwake = true; // hit from afar or out of order: they all fight
        SetAsleep(firstGroup, false);
        SetAsleep(restGroup, false);
    }

    // Asleep it doesn't see, follow or hurt the hero, but it can be hit.
    static void SetAsleep(EnemyGroup group, bool asleep)
    {
        foreach (var part in group.GetComponentsInChildren<Aggro>(true)) SetPart(part, asleep);
        foreach (var part in group.GetComponentsInChildren<EnemyTouch>(true)) SetPart(part, asleep);
    }

    static void SetPart(Component part, bool asleep)
    {
        foreach (var c in part.GetComponents<Collider2D>()) c.enabled = !asleep;
    }

    // ------------------------------------------------------------ the tome

    void DropTome()
    {
        if (tome == null || TomeTaken || Has(Done)) return;
        if (!Has(Slimes))
        {
            foreach (var slime in GetComponentsInChildren<Health>()) // the one that is left when the others are gone
                if (!slime.IsDead) { lastSlime = slime.transform.position; slimeSeen = true; }
            return;
        }
        if (tome.gameObject.activeSelf) return;
        if (slimeSeen) tome.transform.position = Landing();
        tome.gameObject.SetActive(true); // after a load it just lies where the scene has it
        if (slimeSeen) tome.HopFrom(lastSlime);
    }

    // 1 to 2 tiles from him on free ground, toward where the slime died.
    Vector3 Landing()
    {
        Vector2 from = Hero.transform.position;
        Vector2 way = (Vector2)lastSlime - from;
        float first = way.sqrMagnitude > 0.01f ? Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg : -90f;
        float far = Mathf.Clamp(way.magnitude, 1.2f, 1.8f);
        for (int i = 0; i < 8; i++)
        {
            float a = (first + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 45f) * Mathf.Deg2Rad;
            Vector2 at = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far;
            if (Free(from, at)) return new Vector3(at.x, at.y, tome.transform.position.z);
        }
        return tome.transform.position;
    }

    static bool Free(Vector2 from, Vector2 at)
    {
        foreach (var hit in Physics2D.LinecastAll(from, at))
            if (!hit.collider.isTrigger && !hit.collider.CompareTag("Player") && !hit.collider.CompareTag("Enemy")) return false;
        foreach (var c in Physics2D.OverlapCircleAll(at, 0.3f))
            if (!c.isTrigger && !c.CompareTag("Player") && !c.CompareTag("Enemy")) return false;
        return true;
    }

    // ------------------------------------------------------------ level 2: the blue screen

    // A save made in the middle plays it again from the start.
    IEnumerator BlueScreen()
    {
        Running = true;
        yield return Careful(ShowBlueScreen());
        levelScreen.Stop();
        screenBox.Hide();
        if (!RespawnManager.IsDying) StoryFlags.Set(ScreenSeen); // also if something went wrong: never twice, never stuck
        StopRunning();
        yield return ThinksAloud();
    }

    const float BeforeHeSpeaks = 7f, BeforeThePinch = 5f;

    // His voice with a subtitle, and the game goes on. A talk that opens meanwhile stops it.
    IEnumerator ThinksAloud()
    {
        var talk = Talks.Get("Clearing_AfterScreen");
        for (int line = 0; line < talk?.lines.Count; line++)
        {
            // The second wait starts when the first recording has ended.
            for (float t = 0f; t < (line == 0 ? BeforeHeSpeaks : BeforeThePinch); t = Sfx.Speaking ? 0f : t + Time.unscaledDeltaTime)
            {
                if (Running || RespawnManager.IsDying || Zones.Travelling || DialogueSystem.Instance.IsOpen) yield break;
                yield return null;
            }
            if (Sfx.Recording(talk.id, line) == null) yield break; // not recorded yet
            Subtitle.Say(talk, line);
        }
    }

    IEnumerator ShowBlueScreen()
    {
        // His swing or dash ends, then the golden burst.
        var burst = FindAnyObjectByType<LevelUpEffect>();
        for (float t = 0f; t < 3f && (Hero.Movement.IsBusy || (burst != null && burst.IsPlaying)); t += Time.unscaledDeltaTime) yield return null;
        if (RespawnManager.IsDying) yield break;
        GamePause.Request(this);
        yield return levelScreen.Open();
        yield return Say("Clearing_Screen");
        yield return screenBox.Play(screenTitle, screenLines);
        yield return Say("Clearing_Level");
        yield return levelScreen.Close();
    }

    // ------------------------------------------------------------ tips

    void WatchTips()
    {
        if (!Has(Moved))
        {
            walked += Mathf.Min(Vector2.Distance(Hero.transform.position, lastSpot), 0.5f);
            lastSpot = Hero.transform.position;
            if (walked > 1.2f) StoryFlags.Set(Moved);
        }
        if (GameInput.DashPressed && !GamePause.IsPaused) StoryFlags.Set(Dashed);
        if (!Has(Slimes)) return;
        // After closing the window: until then a point can still be taken back.
        bool bag = InventoryManager.Instance != null && InventoryManager.Instance.IsOpen;
        bool tree = SkillTreeScreen.Instance != null && SkillTreeScreen.Instance.IsOpen;
        var stats = Hero.Stats;
        if (!bag && stats.Get(Stat.Strength) + stats.Get(Stat.Dexterity) + stats.Get(Stat.Intellect) > 0) StoryFlags.Set(Levelled);
        if (!tree && PlayerSkills.Instance.AnyTaken) StoryFlags.Set(Skilled);
    }

    void ShowTip(bool stoneLit)
    {
        stoneAnswers = stoneLit && StoneFirst;
        bool bag = InventoryManager.Instance != null && InventoryManager.Instance.IsOpen;
        bool tree = SkillTreeScreen.Instance != null && SkillTreeScreen.Instance.IsOpen;
        bool otherWindow = DialogueSystem.Instance.IsOpen || GameMenu.IsOpen || WorldMapScreen.IsOpen;
        if (otherWindow) { TipBox.Hide(); return; }

        if (stoneLit)
        {
            if (StoneFirst && AtStone() && !GamePause.IsPaused)
            {
                TipBox.Show(GameInput.LessonKeys, "Read the stone");
                if (GameInput.InteractPressed && DialogueSystem.Instance.ClosedFrame != Time.frameCount) StartCoroutine(UseStone());
            }
            else TipBox.Hide();
            return;
        }

        bool tried = Time.time - triedAt < TipStays; // at the wall: the tip of the step that is missing
        if (!Has(Moved) && !tried) TipBox.Show(GameInput.MoveKeys, GameInput.MoveWords);
        else if (!SwordTaken)
        {
            bool near = Vector2.Distance(Hero.transform.position, rock.transform.position) < 3f;
            if (!Has(Dashed) && !near && !tried) TipBox.Show(new[] { GameInput.DashKey }, GameInput.DashWords);
            else TipBox.Show(null, "Walk up to the sword to pick it up");
        }
        else if (!HasSword && !Has(Slimes))
        {
            if (bag) TipBox.Show(null, "Drag the sword onto the weapon slot");
            else TipBox.Show(new[] { GameInput.BagKey }, "Open your bag to equip the sword");
        }
        else if (!Has(Slimes))
        {
            if (bag) TipBox.Show(new[] { GameInput.BagKey }, "Close the bag");
            else if (!Has(Attacked)) TipBox.Show(new[] { GameInput.AttackKey }, "Attack");
            else if (!Has(Dashed)) TipBox.Show(new[] { GameInput.DashKey }, GameInput.DashWords);
            else TipBox.Hide();
        }
        else if (tome != null && !TomeTaken && !Has(Done)) TipBox.Show(null, "Walk up to the book to pick it up");
        else if (TomeTipRuns()) TipBox.Show(new[] { GameInput.AttackKey }, "Ember Cut is your attack now");
        else if (!Has(Levelled))
        {
            if (bag) TipBox.Show(null, "Spend your points, then close the window");
            else TipBox.Show(new[] { GameInput.StatsKey }, "Level up! Spend your points");
        }
        else if (!Has(Skilled))
        {
            if (tree) TipBox.Show(null, "Choose a skill, then close the skill tree");
            else TipBox.Show(new[] { GameInput.SkillsKey }, "Spend your skill point");
        }
    }

    // Until he has attacked once, or for a few seconds.
    bool TomeTipRuns()
    {
        if (tomeItem == null || Has(TomeTold) || Has(Done)) return false;
        if (tomeToldAt < 0f) tomeToldAt = Time.time;
        bool spot = BasicAttack.Item != null && BasicAttack.Item.itemName == tomeItem.itemName;
        bool attacked = GameInput.AttackPressed && !GamePause.IsPaused && Time.time - tomeToldAt > 0.5f;
        if (spot && !attacked && Time.time - tomeToldAt < TomeTipStays) return true;
        StoryFlags.Set(TomeTold);
        return false;
    }

    // He can't leave without it.
    void TakeTome()
    {
        if (tome == null || TomeTaken) return;
        tome.gameObject.SetActive(true);
        if (Hero.TryGetComponent(out PlayerInteractor hands)) hands.PickUp(tome, true);
    }

    // ------------------------------------------------------------ the warp stone

    bool stoneAnswers; // it is lit and waits for him
    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    bool IClickable.CanClick => stoneAnswers && StoneFirst && !Running;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, stone.position, 0.95f, 2.8f);
    Vector2 IClickable.Spot => stone.position;
    bool IClickable.InReach => AtStone();
    void IClickable.Use() => StartCoroutine(UseStone());

    bool AtStone() => PlayerInteractor.KeyTarget == null && Vector2.Distance(Hero.transform.position, stone.position) < StoneReach;

    IEnumerator UseStone()
    {
        Running = true;
        TipBox.Hide();
        TakeTome();
        GamePause.Request(this);
        if (Hero.Movement != null) Hero.Movement.Halt(false);
        yield return Say("Clearing_Stone");

        // The light covers him.
        Sfx.Play(Sound.Travel);
        cover = MistVfx.Glow(transform, unlit, 530);
        cover.transform.position = Hero.transform.position + Vector3.up * 0.5f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
        {
            cover.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 4.5f, t);
            cover.color = new Color(0.84f, 0.98f, 1f, Mathf.Clamp01(t * 1.6f));
            yield return null;
        }
        HideHero();
        yield return Say("Clearing_Ashford");

        StoryFlags.Set(Done);
        var carried = new List<SpriteRenderer>(hidden);
        if (Zones.Travel(stoneZone, stoneAltar, carried)) hidden.Clear(); // they come back on arrival
        else { Destroy(cover.gameObject); ShowTime(); StopRunning(); }
        // On success the zone goes away with this object: OnDestroy gives the HUD and the pause back.
    }
}
