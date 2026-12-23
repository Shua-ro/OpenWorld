using System.Collections;
using UnityEngine;

/// <summary>
/// Runs a boss fight in one room. The boss sleeps until the hero comes in; then slime closes the door, the life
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

    [Header("Reward")]
    public int firstExp = 300, laterExp = 150;
    [Tooltip("Dropped only the first time.")]
    public GameObject[] firstLoot = new GameObject[0];
    [Tooltip("Dropped every time.")]
    public GameObject[] loot = new GameObject[0];

    [Header("The slime that closes the door")]
    public SpriteRenderer door;
    public Collider2D doorBlock;
    public Sprite[] doorFrames = new Sprite[0]; // flat to fully up

    // How far past the doorway the fight starts, and how near a loaded game may be to a sleeping boss.
    const float StartDepth = 1.3f, WakeRange = 4.5f;

    enum State { Sleeping, Fighting, Won }
    State state;
    GameObject run;        // the boss and everything it makes; a new one for every try
    GiantSlime boss;
    Health bossHealth;
    Transform cameraSpot;
    Coroutine doorMove;
    bool cameInside;       // through the door, not by loading a game in here

    static Vector2? Hero => Player.Instance != null ? (Vector2)Player.Instance.transform.position : (Vector2?)null;

    void Start()
    {
        cameraSpot = new GameObject("CameraSpot").transform;
        cameraSpot.SetParent(transform, false);
        ShowDoor(-1);
        NewBoss();
    }

    // The zone is being left, or the game goes back to the title.
    void OnDisable() => EndFight();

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
        state = State.Sleeping;
    }

    void Update()
    {
        if (Hero is not Vector2 hero || Zones.Travelling) return;
        bool inside = floor.Contains(hero);

        if (state == State.Sleeping)
        {
            if (!inside) { cameInside = true; return; }
            bool deep = hero.y > floor.yMin + StartDepth;
            bool near = Vector2.Distance(hero, bossSpot) < WakeRange;
            bool hurt = bossHealth.CurrentHealth < bossHealth.maxHealth;
            if ((deep && cameInside) || near || hurt) StartFight();
        }
        else if (state == State.Fighting)
        {
            if (!inside && hero.y < floor.yMin - 0.3f)
            {
                EndFight();
                NewBoss();
                CameraFollow.SnapAll(); // the hero is far away by now
                return;
            }
            // Keep the room in view; a little lower at the bottom, where the life bar would cover the hero.
            Vector2 middle = floor.center;
            cameraSpot.position = new Vector3(Mathf.Clamp(hero.x, middle.x - 1f, middle.x + 1f), Mathf.Clamp(hero.y, middle.y - 1.5f, middle.y + 1f));
        }
    }

    void StartFight()
    {
        state = State.Fighting;
        cameraSpot.position = floor.center + Vector2.down * 1.5f;
        Follow(cameraSpot);
        MoveDoor(true);
        if (BossBar.Instance != null) BossBar.Instance.Show(bossName, bossHealth);
        bossHealth.expWhenKilled = StoryFlags.Has(beatenFlag) ? laterExp : firstExp;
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
        ShowDoor(-1);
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
        state = State.Won;
        Sfx.Stop(Sound.BossRush);
        Sfx.Play(Sound.BossDie); // boss music would stop here
        foreach (var other in run.GetComponentsInChildren<Health>())
            if (!other.IsDead) other.TakeDamage(other.CurrentHealth); // the small slimes go with it
        StartCoroutine(Burst(boss.Leftover(transform)));
        Destroy(run);
    }

    // The body shivers, bursts, and what it had swallowed lies on the floor.
    IEnumerator Burst(SpriteRenderer body)
    {
        Vector3 at = body.transform.position;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            body.transform.position = at + Vector3.right * (Mathf.Repeat(t, 0.1f) < 0.05f ? 1f : -1f) / 16f;
            yield return null;
        }
        Destroy(body.gameObject);
        SlimeSplash.Show(at + Vector3.up * 0.4f, new Vector2(8f, 4.5f), 70);
        Sfx.Play(Sound.BossBurst);

        bool first = !StoryFlags.Has(beatenFlag);
        int count = loot.Length + (first ? firstLoot.Length : 0), n = 0;
        if (first) foreach (var item in firstLoot) Drop(item, at, n++, count);
        foreach (var item in loot) Drop(item, at, n++, count);
        StoryFlags.Set(beatenFlag); // also saves the game, with the loot on the floor

        MoveDoor(false);
        if (BossBar.Instance != null) BossBar.Instance.Hide();
        if (Player.Instance != null) Follow(Player.Instance.transform);
    }

    // In a row of its own, inside the room. No parent: that is how Zones knows a dropped item.
    void Drop(GameObject item, Vector2 at, int index, int count)
    {
        if (item == null) return;
        at += new Vector2((index - (count - 1) / 2f) * 0.9f, index % 2 == 0 ? 0f : -0.6f);
        at.x = Mathf.Clamp(at.x, floor.xMin + 1f, floor.xMax - 1f);
        at.y = Mathf.Clamp(at.y, floor.yMin + 1f, floor.yMax - 1f);
        Instantiate(item, at, Quaternion.identity);
    }

    // ------------------------------------------------------------ the door

    void MoveDoor(bool up)
    {
        if (doorMove != null) StopCoroutine(doorMove);
        doorMove = StartCoroutine(DoorRoutine(up));
    }

    IEnumerator DoorRoutine(bool up)
    {
        if (up) doorBlock.enabled = true;
        for (int i = 0; i < doorFrames.Length; i++)
        {
            door.enabled = true;
            door.sprite = doorFrames[up ? i : doorFrames.Length - 1 - i];
            yield return new WaitForSeconds(0.07f);
        }
        ShowDoor(up ? doorFrames.Length - 1 : -1);
        doorMove = null;
    }

    // -1 = open.
    void ShowDoor(int frame)
    {
        if (door == null || doorBlock == null) return;
        door.enabled = doorBlock.enabled = frame >= 0;
        if (frame >= 0) door.sprite = doorFrames[frame];
    }
}
