using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs a boss fight in one room. The boss sleeps until the hero comes in; then the door shuts behind him, the life
/// bar shows and the camera stays on the room. If he dies, RespawnManager puts him back just inside the door (TryAgain): everything
/// made for the fight is thrown away and a fresh boss sleeps there again, from half life on once he was that low.
/// The boss's moves are in his own script (<see cref="Boss"/>).
/// </summary>
public class BossRoom : MonoBehaviour
{
    public string bossName = "Old Gulper";
    public Boss bossPrefab;
    [Tooltip("Where the boss sleeps (its feet).")]
    public Vector2 bossSpot = new Vector2(20f, 32.4f);
    [Tooltip("The room's floor, in world units.")]
    public Rect floor = new Rect(11f, 27f, 18f, 10f);
    [Tooltip("Remembered once beaten: the first win gives more. The flag also gives the title (Titles) and affinity with Elda (Resources/Affinity).")]
    public string beatenFlag = FirstBoss;
    /// <summary>Old Gulper is beaten. Until then there is no warp out of Ashford (<see cref="Waypoint"/>, <see cref="TownPortal"/>).</summary>
    public const string FirstBoss = "Boss_OldGulper";

    // Beaten and he hasn't left the dungeon since: also after closing the game in here the boss stays dead. Leaving brings a new one.
    string StillBeatenFlag => beatenFlag + StillBeaten;
    public const string StillBeaten = "_StillBeaten";

    // Brought to half life: so the next try begins, until he is beaten or the hero leaves the dungeon. Kept like StillBeatenFlag.
    // For the story only: once he was beaten, every fight starts at full life.
    string HalfFlag => beatenFlag + "_Half";
    const float Half = 0.5f;
    bool HasHalf => !deathSendsHome && !StoryFlags.Has(beatenFlag);

    [Tooltip("Dying to this boss brings him to Ashford, with no try again at the door and no start at half life. The dungeon begins anew, as after any way out.")]
    public bool deathSendsHome;

    /// <summary>The room where he fights a boss right now, or null.</summary>
    public static BossRoom Fight { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Fight = null; Fell = default; }

    /// <summary>Free floor beside where the last boss fell, clear of its loot: the guard's cap lies there (<see cref="GuardCap"/>). Saved with the game.</summary>
    public static Vector2 Fell { get; internal set; }

    /// <summary>He has stood at its door once (the quest step "Find the boss room").</summary>
    public const string Found = "Ashford_BossRoomDoor";
    [Tooltip("Set when he stands at the door. Empty = no quest asks for it.")]
    public string foundFlag = Found;
    const float DoorNear = 3f; // tiles from the middle of the doorway, seen from outside

    [Header("Reward (the EXP comes from the boss's rank: ExpRules)")]
    [Tooltip("On top of what the boss's EnemyData says, only the first time.")]
    public GameObject[] firstLoot = new GameObject[0];

    [Tooltip("His own piece of gear, always Magic: sure the first time, later with the chance below, in percent.")]
    public GameObject gift;
    public float laterGift;

    [Tooltip("One of them stands on the death screen, the next one the next time.")]
    public string[] lore =
    {
        "70% of players got stuck here.",
        "In the old game, dying here meant starting over from the very beginning.",
    };

    [Header("The door that shuts behind him")]
    public SpriteRenderer door;
    public Collider2D doorBlock;
    public Sprite doorOpen, doorShut;
    [Tooltip("From nearly shut to nearly open.")]
    public Sprite[] doorOpening = new Sprite[0];

    // How far past the doorway the fight starts, and how near a loaded game may be to a sleeping boss.
    const float StartDepth = 1.3f, WakeRange = 4.5f;
    const float EntryDepth = 0.8f; // where he stands after dying: too far away to wake him

    enum State { Sleeping, Fighting, Won }
    State state;

    /// <summary>The rank the boss was made for.</summary>
    public Grade BossRank => bossPrefab.GetComponent<Enemy>().data.rank;

    /// <summary>The boss is awake and he is in the room.</summary>
    public bool Fighting => state == State.Fighting;

    /// <summary>He was just beaten: rewards, loot and flags are there already. The door opens by itself unless somebody holds it (<see cref="HoldDoor"/>).</summary>
    public event System.Action Beaten;
    /// <summary>Beaten in this visit, also when the game was closed since.</summary>
    public bool IsBeaten => StoryFlags.Has(StillBeatenFlag);

    GameObject run;        // the boss and everything it makes; a new one for every try
    Boss boss;
    Health bossHealth;
    float lifeAtStart;     // of this try
    int loreShown;
    readonly List<Item> drunk = new List<Item>(); // potions, in this fight
    Transform cameraSpot;
    Coroutine doorMove;
    bool held;             // the door stays shut until DungeonStory or AfterBossScene opens it
    bool cameInside;       // through the door, not by loading a game in here

    const float NetDepth = 2.5f; // tiles outside the floor. Farther away he left some other way

    static Vector2? Hero => Player.Instance != null ? (Vector2)Player.Instance.transform.position : (Vector2?)null;

    void Start()
    {
        cameraSpot = new GameObject("CameraSpot").transform;
        cameraSpot.SetParent(transform, false);
        ShowDoor(false);
        if (StoryFlags.Has(StillBeatenFlag)) state = State.Won;
        else NewBoss();
    }

    // The zone is being left, or the game goes back to the title (saved already, so there the flag stays).
    void OnDisable()
    {
        EndFight();
        TownPortal.EndOfVisit(StillBeatenFlag); // through a town portal the visit goes on
        TownPortal.EndOfVisit(HalfFlag);
    }

    void NewBoss()
    {
        if (run != null) Destroy(run);
        run = new GameObject("Fight");
        run.transform.SetParent(transform, false);
        boss = Instantiate(bossPrefab, bossSpot, Quaternion.identity, run.transform);
        boss.name = bossName; // shown if it kills the hero
        boss.Setup(this, run.transform, !StoryFlags.Has(beatenFlag), HasHalf && StoryFlags.Has(HalfFlag) ? Half : 1f);
        bossHealth = boss.GetComponent<Health>();
        lifeAtStart = bossHealth.CurrentHealth;
        bossHealth.Died += OnBossDied;
        bossHealth.Defence = (amount, _) => state == State.Sleeping && !IsDeepInside ? 0f : amount; // no killing him asleep from the door
        state = State.Sleeping;
    }

    // Past the door, so it can shut behind him.
    bool IsDeepInside => Hero is Vector2 hero && floor.Contains(hero) && hero.y > floor.yMin + StartDepth;

    void Update()
    {
        if (Hero is null || Zones.Travelling) return;
        if (state == State.Fighting) KeepOnFloor();
        Vector2 hero = Hero.Value;
        bool inside = floor.Contains(hero);

        if (state == State.Sleeping)
        {
            if (!inside)
            {
                cameInside = true;
                if (door != null && Vector2.Distance(hero, door.transform.position) < DoorNear) AtDoor();
                return;
            }
            if (StoryScene.Running) return; // DungeonStory brings him in; the fight waits for it
            AtDoor();
            bool near = Vector2.Distance(hero, bossSpot) < WakeRange;
            bool hurt = bossHealth.CurrentHealth < lifeAtStart;
            if ((IsDeepInside && cameInside) || near || hurt) StartFight();
        }
        else if (state == State.Fighting)
        {
            if (HasHalf && !StoryFlags.Has(HalfFlag) && bossHealth.CurrentHealth <= bossHealth.maxHealth * Half) StoryFlags.Set(HalfFlag);
            if (!inside && hero.y < floor.yMin - 0.3f)
            {
                EndFight();
                NewBoss();
                CameraFollow.SnapAll(); // the hero is far away by now
                return;
            }
            // Keep the room in view; a little lower at the bottom, where the life bar would cover the hero.
            Vector2 middle = floor.center;
            cameraSpot.position = new Vector3(Mathf.Clamp(hero.x, middle.x - 1f, middle.x + 1f), Mathf.Clamp(hero.y, middle.y - 2.4f, middle.y + 1f));
        }
    }

    void AtDoor()
    {
        if (!string.IsNullOrEmpty(foundFlag) && !StoryFlags.Has(foundFlag)) StoryFlags.Set(foundFlag);
    }

    // Safety net: the walls are thin lines, so whoever is pushed through one can't come back. While they fight the door is shut,
    // so the middle of his body is never off the floor.
    void KeepOnFloor()
    {
        if (RespawnManager.IsDying || !Player.Instance.TryGetComponent(out Collider2D body)) return;
        Vector2 middle = body.bounds.center, half = (Vector2)body.bounds.extents + Vector2.one * 0.02f;
        if (floor.Contains(middle)) return;
        var spot = new Vector2(Mathf.Clamp(middle.x, floor.xMin + half.x, floor.xMax - half.x), Mathf.Clamp(middle.y, floor.yMin + half.y, floor.yMax - half.y));
        if (Vector2.Distance(middle, spot) > NetDepth) return;
        Waypoint.MovePlayer(Player.Instance.transform.position + (Vector3)(spot - middle));
        boss.LetHimPass(); // he may stand there
    }

    void StartFight()
    {
        state = State.Fighting;
        Fight = this;
        drunk.Clear();
        if (HotbarManager.Instance != null) HotbarManager.Instance.Drunk += drunk.Add;
        cameraSpot.position = floor.center + Vector2.down * 1.5f;
        Follow(cameraSpot);
        ShowDoor(true);
        if (BossBar.Instance != null) BossBar.Instance.Show(bossName, bossHealth, boss.Marks);
        boss.Wake();
        Sfx.Play(Sound.BossWake); // boss music would start here
    }

    /// <summary>Bar, door and camera back to normal. Safe to call at any time.</summary>
    void EndFight()
    {
        Sfx.Stop(Sound.BossRush);
        FightIsOver();
        if (BossBar.Instance != null) BossBar.Instance.Hide();
        if (doorMove != null) StopCoroutine(doorMove);
        doorMove = null;
        ShowDoor(false);
        cameInside = false;
        if (Player.Instance != null) Follow(Player.Instance.transform);
    }

    void FightIsOver()
    {
        if (Fight == this) Fight = null;
        if (HotbarManager.Instance != null) HotbarManager.Instance.Drunk -= drunk.Add;
    }

    // ------------------------------------------------------------ dying (RespawnManager)

    /// <summary>Just inside the door.</summary>
    public Vector2 Entry => new Vector2(door != null ? door.transform.position.x : floor.center.x, floor.yMin + EntryDepth);

    /// <summary>The next words for the death screen.</summary>
    public string NextLore() => lore.Length == 0 ? "" : lore[loreShown++ % lore.Length];

    /// <summary>The potions he drank in this fight come back. Only those: dropping some first gives nothing. At once when he dies, so quitting
    /// on the death screen loses none.</summary>
    public void GiveBackPotions()
    {
        foreach (var potion in drunk)
            if (!HotbarManager.Instance.TooManyPotions(potion) && !HotbarManager.Instance.AddItem(potion)) ItemDropper.Spawn(potion, Entry);
        drunk.Clear();
    }

    /// <summary>Everything as before the fight: the boss asleep, the door open until he walks up to him.</summary>
    public void TryAgain()
    {
        EndFight();
        NewBoss();
        cameInside = true;
    }

    static void Follow(Transform target)
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow follow)) follow.target = target;
    }

    // ------------------------------------------------------------ winning

    void OnBossDied(Health _)
    {
        // Paid right after this. The first win always in full, also if he died here before.
        bool first = !StoryFlags.Has(beatenFlag);
        bossHealth.expWhenKilled = ExpRules.Boss(boss.GetComponent<Enemy>().data.rank, first);
        if (first) bossHealth.expLevel = 0;
        state = State.Won;
        FightIsOver();
        StoryFlags.Clear(HalfFlag);
        Sfx.Stop(Sound.BossRush);
        Sfx.Play(Sound.BossDie); // boss music would stop here
        foreach (var other in run.GetComponentsInChildren<Health>()) // his small slimes or skeletons go with him
        {
            if (other.IsDead) continue;
            other.transform.SetParent(transform); // or what is left of them would go with "run"
            other.TakeDamage(other.CurrentHealth);
        }
        StartCoroutine(Burst(boss, boss.Leftover(transform), DropLoot()));
        Destroy(run);
        GuildGates.BossIsDead();
        Beaten?.Invoke();
    }

    // Rolled and saved at once, but unseen until the body bursts: leaving or quitting in between loses nothing.
    List<ItemPickup> DropLoot()
    {
        LootTable table = boss.GetComponent<Enemy>().data.loot;
        var save = SaveGame.Instance;
        var loot = Loot.Roll(table, Zones.Current, uniqueNow: save.WinsWithoutTooth + 1 >= table.uniqueBy, stoneFind: PlayerStats.StoneFind, boss: true, stones: GuildGates.Stones);
        if (table.HasUnique) save.WinsWithoutTooth = loot.Exists(l => table.HasUnique && l.item.itemName == table.unique) ? 0 : save.WinsWithoutTooth + 1;

        if (!StoryFlags.Has(beatenFlag))
            foreach (var prefab in firstLoot)
                if (prefab != null && prefab.TryGetComponent(out ItemPickup first))
                    loot.Add(new Loot.Found { item = first.item.IsGear ? first.item.Copy() : first.item, count = 1 });
        if (gift != null && (!StoryFlags.Has(beatenFlag) || Random.value * 100f < laterGift))
            loot.Add(new Loot.Found { item = Gear.Roll(gift.GetComponent<ItemPickup>().item, Rarity.Magic), count = 1 });
        StoryFlags.Set(beatenFlag);
        StoryFlags.Set(StillBeatenFlag);
        save.Soon(); // the flag only saves the first time

        var inside = new Rect(floor.x + 1f, floor.y + 1f, floor.width - 2f, floor.height - 2f);
        var lies = ItemDropper.Scatter(loot, boss.transform.position, ItemDropper.Wide, inside, hidden: true);
        if (beatenFlag == FirstBoss) Fell = ItemDropper.ClearSpot(boss.transform.position, inside, 1.4f);
        return lies;
    }

    // His end first, then what he leaves flies out.
    IEnumerator Burst(Boss who, SpriteRenderer body, List<ItemPickup> loot)
    {
        Vector3 at = body.transform.position;
        yield return who.End(body);

        ItemDropper.Show(loot, at + Vector3.up * 0.4f);

        doorMove = StartCoroutine(OpenSoon());
        if (BossBar.Instance != null) BossBar.Instance.Hide();
        if (Player.Instance != null) Follow(Player.Instance.transform);
    }

    // ------------------------------------------------------------ the door

    IEnumerator OpenSoon()
    {
        yield return new WaitForSeconds(0.35f);
        ShowDoor(false);
        doorMove = null;
    }

    /// <summary>On: the door is shut although nobody fights. Off: as usual.</summary>
    public void HoldDoor(bool on)
    {
        held = on;
        ShowDoor(state == State.Fighting);
    }

    /// <summary>It opens by itself, slowly, and is no longer held.</summary>
    public IEnumerator OpenDoor()
    {
        Sfx.Play(Sound.BossDoor);
        yield return new WaitForSecondsRealtime(0.25f);
        foreach (var picture in doorOpening)
        {
            if (door != null) door.sprite = picture;
            yield return new WaitForSecondsRealtime(0.3f);
        }
        HoldDoor(false);
    }

    void ShowDoor(bool shut)
    {
        if (door == null || doorBlock == null) return;
        shut |= held;
        door.sprite = shut ? doorShut : doorOpen;
        doorBlock.enabled = shut;
    }
}
