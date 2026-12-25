using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs a boss fight in one room. The boss sleeps until the hero comes in; then the door shuts behind him, the life
/// bar shows and the camera stays on the room. If the hero is suddenly outside (died, travelled), everything
/// made for the fight is thrown away and a fresh boss sleeps there again. The boss's moves are in GiantSlime.
/// </summary>
public class BossRoom : MonoBehaviour
{
    public string bossName = "Old Gulper";
    public GiantSlime bossPrefab;
    [Tooltip("Where the boss sleeps (its feet).")]
    public Vector2 bossSpot = new Vector2(20f, 32.4f);
    [Tooltip("The room's floor, in world units.")]
    public Rect floor = new Rect(11f, 27f, 18f, 10f);
    [Tooltip("Remembered once beaten: the first win gives more.")]
    public string beatenFlag = "Boss_OldGulper";

    // Never lost here before. The flag he gets for it also gives the title (Titles) and affinity with Elda (Resources/Affinity).
    string LostFlag => beatenFlag + "_Lost";
    string FirstTryFlag => beatenFlag + "_FirstTry";
    // Beaten and he hasn't left the dungeon since: also after closing the game in here the boss stays dead. Leaving brings a new one.
    string StillBeatenFlag => beatenFlag + "_StillBeaten";
    bool IsFirstTry => !StoryFlags.Has(beatenFlag) && !StoryFlags.Has(LostFlag) && !RespawnManager.IsDying;

    /// <summary>He has stood at its door once (the quest step "Find the boss room").</summary>
    public const string Found = "Ashford_BossRoomDoor";
    const float DoorNear = 3f; // tiles from the middle of the doorway, seen from outside

    [Header("Reward")]
    public int firstExp = 300, laterExp = 150;
    [Tooltip("Instead, if he wins without ever having lost here: from level 1 to 8. The Unique is certain then, too.")]
    public int firstTryExp = 3600;
    [Tooltip("Dropped every time: see LootRules.")]
    public Mob mob = Mob.OldGulper;
    [Tooltip("On top of that, only the first time.")]
    public GameObject[] firstLoot = new GameObject[0];

    [Header("The door that shuts behind him")]
    public SpriteRenderer door;
    public Collider2D doorBlock;
    public Sprite doorOpen, doorShut;
    [Tooltip("From nearly shut to nearly open.")]
    public Sprite[] doorOpening = new Sprite[0];

    // How far past the doorway the fight starts, and how near a loaded game may be to a sleeping boss.
    const float StartDepth = 1.3f, WakeRange = 4.5f;

    enum State { Sleeping, Fighting, Won }
    State state;

    /// <summary>The boss is awake and he is in the room.</summary>
    public bool Fighting => state == State.Fighting;

    GameObject run;        // the boss and everything it makes; a new one for every try
    GiantSlime boss;
    Health bossHealth;
    Transform cameraSpot;
    Coroutine doorMove;
    bool held;             // the door stays shut until DungeonStory opens it
    bool cameInside;       // through the door, not by loading a game in here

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
        StoryFlags.Clear(StillBeatenFlag);
    }

    void NewBoss()
    {
        if (run != null) Destroy(run);
        run = new GameObject("Fight");
        run.transform.SetParent(transform, false);
        boss = Instantiate(bossPrefab, bossSpot, Quaternion.identity, run.transform);
        boss.name = bossName; // shown if it kills the hero
        boss.Setup(this, run.transform, !StoryFlags.Has(beatenFlag));
        bossHealth = boss.GetComponent<Health>();
        bossHealth.Died += OnBossDied;
        bossHealth.Defence = amount => state == State.Sleeping && !IsDeepInside ? 0f : amount; // no killing him asleep from the door
        state = State.Sleeping;
    }

    // Past the door, so it can shut behind him.
    bool IsDeepInside => Hero is Vector2 hero && floor.Contains(hero) && hero.y > floor.yMin + StartDepth;

    void Update()
    {
        if (Hero is not Vector2 hero || Zones.Travelling) return;
        bool inside = floor.Contains(hero);

        if (state == State.Sleeping)
        {
            if (!inside)
            {
                cameInside = true;
                if (!StoryFlags.Has(Found) && door != null && Vector2.Distance(hero, door.transform.position) < DoorNear) StoryFlags.Set(Found);
                return;
            }
            if (StoryScene.Running) return; // DungeonStory brings him in; the fight waits for it
            StoryFlags.Set(Found);
            bool near = Vector2.Distance(hero, bossSpot) < WakeRange;
            bool hurt = bossHealth.CurrentHealth < bossHealth.maxHealth;
            if ((IsDeepInside && cameInside) || near || hurt) StartFight();
        }
        else if (state == State.Fighting)
        {
            if (RespawnManager.IsDying) StoryFlags.Set(LostFlag); // at once: quitting on the death screen changes nothing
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

    void StartFight()
    {
        state = State.Fighting;
        cameraSpot.position = floor.center + Vector2.down * 1.5f;
        Follow(cameraSpot);
        ShowDoor(true);
        if (BossBar.Instance != null) BossBar.Instance.Show(bossName, bossHealth, boss.secondPhase, boss.lastPhase);
        boss.Wake();
        Sfx.Play(Sound.BossWake); // boss music would start here
    }

    /// <summary>Bar, door and camera back to normal. Safe to call at any time.</summary>
    void EndFight()
    {
        Sfx.Stop(Sound.BossRush);
        if (BossBar.Instance != null) BossBar.Instance.Hide();
        if (doorMove != null) StopCoroutine(doorMove);
        doorMove = null;
        ShowDoor(false);
        cameInside = false;
        if (Player.Instance != null) Follow(Player.Instance.transform);
    }

    static void Follow(Transform target)
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow follow)) follow.target = target;
    }

    // ------------------------------------------------------------ winning

    void OnBossDied(Health _)
    {
        bossHealth.expWhenKilled = IsFirstTry ? firstTryExp : StoryFlags.Has(beatenFlag) ? laterExp : firstExp; // paid right after this
        state = State.Won;
        Sfx.Stop(Sound.BossRush);
        Sfx.Play(Sound.BossDie); // boss music would stop here
        foreach (var other in run.GetComponentsInChildren<Health>())
            if (!other.IsDead) other.TakeDamage(other.CurrentHealth); // the small slimes go with it
        StartCoroutine(Burst(boss.Leftover(transform), DropLoot()));
        Destroy(run);
    }

    // Rolled and saved at once, but unseen until the body bursts: leaving or quitting in between loses nothing.
    List<ItemPickup> DropLoot()
    {
        LootRules.Table table = LootRules.Of(mob);
        var save = SaveGame.Instance;
        bool firstTry = IsFirstTry;
        var loot = Loot.Roll(table, Zones.Current, uniqueNow: firstTry || save.WinsWithoutTooth + 1 >= table.uniqueBy, stoneFind: PlayerStats.StoneFind);
        save.WinsWithoutTooth = loot.Exists(l => l.item.itemName == table.unique) ? 0 : save.WinsWithoutTooth + 1;

        if (!StoryFlags.Has(beatenFlag))
            foreach (var prefab in firstLoot)
                if (prefab != null && prefab.TryGetComponent(out ItemPickup first))
                    loot.Add(new Loot.Found { item = first.item.IsGear ? first.item.Copy() : first.item, count = 1 });
        if (firstTry) StoryFlags.Set(FirstTryFlag);
        StoryFlags.Set(beatenFlag);
        StoryFlags.Set(StillBeatenFlag);
        save.Soon(); // the flag only saves the first time

        var inside = new Rect(floor.x + 1f, floor.y + 1f, floor.width - 2f, floor.height - 2f);
        return ItemDropper.Scatter(loot, boss.transform.position, ItemDropper.Wide, inside, hidden: true);
    }

    // The body shivers, bursts, and what it had swallowed flies out.
    IEnumerator Burst(SpriteRenderer body, List<ItemPickup> loot)
    {
        Vector3 at = body.transform.position;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            body.transform.position = at + Vector3.right * (Mathf.Repeat(t, 0.1f) < 0.05f ? 1f : -1f) / 16f;
            yield return null;
        }
        Destroy(body.gameObject);
        SlimeSplash.Show(at + Vector3.up * 0.4f, new Vector2(8f, 4.5f), 70, SlimeSplash.Gulper);
        Sfx.Play(Sound.BossBurst);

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
