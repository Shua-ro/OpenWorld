using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Uses the skill tomes in the hotbar (press the slot's key) and the one in the basic attack spot (<see cref="BasicAttack"/>). All damage goes through PlayerSkills, so gear, crits
/// and the skill tree count. The cooldown starts when the skill really happens; a dash before that cancels it for free.
/// Being hit never does: no push while a skill runs (<see cref="PlayerMovement.InSkill"/>).
/// The moves are in Player/Tomes. Player adds this itself.
/// </summary>
public class SkillCaster : MonoBehaviour
{
    public static SkillCaster Instance { get; private set; }

    static readonly Color32 Refused = new Color32(220, 220, 225, 255);

    readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
    readonly Dictionary<string, float> waits = new Dictionary<string, float>(); // how long that cooldown is
    readonly Tome[] tomes = Tome.Make();
    SkillRingVfx ring;
    BossFx fx;
    (Item item, GameKey key, float until) early; // pressed while he was pushed, swinging or dashing: it still happens, like an early swing or dash
    GameKey heldKey; // of the tome that runs: letting go of it may do something

    void Awake()
    {
        Instance = this;
        Movement = GetComponent<PlayerMovement>();
        Skills = GetComponent<PlayerSkills>();
        foreach (var tome in tomes) tome.hero = this;
    }

    void OnDestroy() { foreach (var tome in tomes) tome.Stop(); if (Instance == this) Instance = null; }

    /// <summary>1 = just used, 0 = ready.</summary>
    public float CooldownShare(Tome tome) => SecondsLeft(tome) <= 0f ? 0f : Mathf.Clamp01(SecondsLeft(tome) / (waits.TryGetValue(tome.item, out float all) ? all : tome.cooldown));
    public float SecondsLeft(Tome tome) => readyAt.TryGetValue(tome.item, out float at) ? Mathf.Max(0f, at - Time.time) : 0f;

    void Update()
    {
        ring?.Tick(Time.deltaTime);
        if (RespawnManager.IsDying || StoryScene.Running || Zones.Travelling) { Stop(); return; }
        if (GamePause.IsPaused) return;

        if (HotbarManager.Instance != null && !StoryScene.HandsOff)
        {
            var slots = HotbarManager.Instance.Slots;
            for (int i = 0; i < slots.Count; i++)
                if (GameInput.HotbarSlotDown(i) && Tome.Of(slots.GetItem(i)) != null) Press(slots.GetItem(i), GameInput.HotbarKey(i));
        }
        if (early.item != null && Time.time > early.until) early.item = null;
        if (early.item != null && Running == null && Movement.CanUseSkill) Press(early.item, early.key);
        Running?.Tick(Time.deltaTime);
        if (heldKey != GameKey.None && !GameInput.IsHeld(heldKey)) Running?.Release();
        Movement.Spinning = Running is { Spins: true };
        foreach (var tome in tomes) tome.Update();
    }

    Tome Running => System.Array.Find(tomes, t => t.Running);

    /// <summary>His own copy of this item's tome, with its support tomes counted.</summary>
    public Tome Own(Item item)
    {
        Tome tome = System.Array.Find(tomes, t => t.item == item.itemName);
        tome.Power = Support.PowerOf(item);
        tome.Wait = Support.WaitOf(item);
        return tome;
    }

    /// <summary>No tome runs now.</summary>
    public bool IsFree => Running == null;

    /// <summary>The tome's key goes down. False if it can't be used now. key: the one to hold on, for tomes that charge.</summary>
    public bool Press(Item item, GameKey key = GameKey.None)
    {
        Tome tome = System.Array.Find(tomes, t => t.item == item.itemName);
        if (Running != null) return false;
        if (!Movement.HasWeapon) { Refuse("You need a sword"); return false; }
        if (SecondsLeft(tome) > 0f) { Refuse("Not ready"); return false; }
        if (Movement.CanUseSkill && !tome.CanStart) { early.item = null; Refuse(tome.CannotStart); return false; }
        if (!Movement.CanUseSkill)
        {
            if (early.item != item) early = (item, key, Time.time + Mathf.Max(Movement.inputBufferTime, Movement.knockbackDuration + 0.05f));
            return false;
        }

        early.item = null;
        heldKey = GameKey.None;
        tome.Power = Support.PowerOf(item);
        tome.Wait = Support.WaitOf(item);
        if (!tome.Press()) return false;
        heldKey = key;
        return true;
    }

    // ------------------------------------------------------------ for the tomes

    public PlayerMovement Movement { get; private set; }
    public PlayerSkills Skills { get; private set; }

    /// <summary>It really happens: the cooldown starts.</summary>
    public void Used(Tome tome)
    {
        SetWait(tome, tome.WaitSeconds(tome.Wait));
        Skills.StartSkillHit();
    }

    /// <summary>Ready again after this many seconds from now.</summary>
    public void SetWait(Tome tome, float seconds)
    {
        waits[tome.item] = seconds;
        readyAt[tome.item] = Time.time + seconds;
    }

    public Vector2 Middle => (Vector2)transform.position;
    /// <summary>From his middle to where he stands.</summary>
    public Vector2 Feet => TryGetComponent(out Collider2D body) ? (Vector2)body.bounds.center - Middle : Vector2.zero;

    /// <summary>Hits everything within reach. times: how many normal swings. halfAngle: to each side of the aim. Returns how many.</summary>
    public int HitAround(float reach, float times, Vector2 aim, float halfAngle, float push, float burst, Element? element = null)
    {
        var hit = new HashSet<Health>();
        foreach (var c in Physics2D.OverlapCircleAll(Middle, reach))
        {
            Health enemy = PlayerSkills.EnemyBody(c);
            if (enemy == null) continue;
            // To the nearest point of the body, so a big enemy is hit by its edge.
            Vector2 to = c.ClosestPoint(Middle) - Middle;
            if (to.sqrMagnitude > 0.04f && Vector2.Angle(aim, to) > halfAngle) continue;
            if (hit.Add(enemy)) Strike(enemy, times, push, burst, element);
        }
        return hit.Count;
    }

    /// <summary>burst: how big the star on the enemy is.</summary>
    public void Strike(Health enemy, float times, float push, float burst, Element? element = null)
    {
        Vector2 at = enemy.TryGetComponent(out Collider2D body) ? (Vector2)body.bounds.center : (Vector2)enemy.transform.position;
        if (enemy.TryGetComponent(out HitFeedback feel)) feel.PushNext(push);
        Skills.SkillHit(enemy, times, element);
        SkillShow.Play("Spark", at, Random.insideUnitCircle, burst, 0.2f, order: 141);
    }

    /// <summary>Death, a story scene or another zone: drop whatever runs (not the cooldowns).</summary>
    public void Stop()
    {
        early.item = null;
        foreach (var tome in tomes) tome.Stop();
        Movement.Spinning = false;
        ring?.Stop();
    }

    void Refuse(string why)
    {
        FloatingText.Show(transform.position + new Vector3(0f, 1.1f), why, Refused);
        Sfx.Play(Sound.Refused);
    }

    // Made on first use.
    public SkillRingVfx Ring => ring ??= new SkillRingVfx(transform, GetComponent<SpriteRenderer>());

    // Lies in the zone, so it goes with it.
    public BossFx Fx
    {
        get
        {
            if (fx != null) return fx;
            return fx = BossFx.Make(null, SkillShow.Look, SkillShow.Look);
        }
    }
}
