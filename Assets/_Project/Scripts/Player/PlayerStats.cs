using System;
using System.Collections;
using UnityEngine;

public enum Stat { Strength, Dexterity, Intellect }

/// <summary>
/// The three attributes, the points to spend on them, and every formula that uses them
/// (damage, crit, attack speed, life, regen, dash). Player adds this itself if it is missing.
/// Kept through death; there is no save system yet.
/// </summary>
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    public const int PointsPerLevel = 3;
    public const float LifePerLevel = 10f, BaseRegen = 2f, RegenDelay = 3f;
    public const float BaseCrit = 0.05f, MaxCrit = 0.5f, CritDamage = 1.5f;
    public const float MaxAttackSpeedBonus = 0.5f, MinDashCooldown = 0.4f;
    const float HitStopTime = 0.04f;
    static readonly Color CritGold = new Color32(255, 204, 64, 255);

    /// <summary>What the attributes add up to.</summary>
    public struct Sheet
    {
        public float damage, attackSpeed, attacksPerSecond, crit, life, regen, dash, damagePerSecond;
        public bool hasWeapon;
    }

    [SerializeField] int points;
    [SerializeField] int strength, dexterity, intellect;

    /// <summary>Raised when points, attributes or level change.</summary>
    public event Action Changed;

    public int Points => points;
    public int Level => level;
    public float BaseLife => baseLife;
    /// <summary>True once something was spent since the inventory window opened.</summary>
    public bool CanUndo => spent[0] + spent[1] + spent[2] > 0;
    public float AttackSpeed => AttackSpeedFor(dexterity);
    public float DashCooldown => DashFor(intellect);

    readonly int[] spent = new int[3];
    Health health;
    PlayerMovement movement;
    Experience experience;
    float baseLife, regenPool, regenAt;
    int level = 1;
    bool hitStopping;

    void Awake()
    {
        Instance = this;
        health = GetComponent<Health>();
        movement = GetComponent<PlayerMovement>();
        experience = GetComponent<Experience>();
        if (health != null) baseLife = health.maxHealth;
    }

    void Start()
    {
        if (experience != null)
        {
            level = experience.currentLevel;
            experience.LeveledUp += OnLeveledUp;
        }
        if (health != null) health.Damaged += OnDamaged;
        Apply();
    }

    void OnDisable()
    {
        if (!hitStopping) return;
        hitStopping = false;
        GamePause.SetHitStop(false);
    }

    void OnDestroy()
    {
        if (experience != null) experience.LeveledUp -= OnLeveledUp;
        if (health != null) health.Damaged -= OnDamaged;
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ formulas

    public static float DamageMultiplier(int str) => 1f + 0.04f * str;
    public static float AttackSpeedFor(int dex) => 1f + Mathf.Min(0.04f * dex, MaxAttackSpeedBonus);
    public static float CritFor(int dex) => Mathf.Min(BaseCrit + 0.01f * dex, MaxCrit);

    float DashFor(int intel)
    {
        float cooldown = movement != null ? movement.dashCooldown : 0.6f;
        return Mathf.Max(MinDashCooldown, cooldown / (1f + 0.03f * intel));
    }

    float MaxLifeFor(int str) => baseLife + LifePerLevel * (level - 1) + 3f * str;
    static float RegenFor(int intel) => BaseRegen + 0.5f * intel;

    public int Get(Stat stat) => stat == Stat.Strength ? strength : stat == Stat.Dexterity ? dexterity : intellect;

    /// <summary>The numbers now, or with one more point in <paramref name="extra"/>.</summary>
    public Sheet Calculate(Stat? extra = null)
    {
        int str = strength + (extra == Stat.Strength ? 1 : 0);
        int dex = dexterity + (extra == Stat.Dexterity ? 1 : 0);
        int intel = intellect + (extra == Stat.Intellect ? 1 : 0);
        var weapon = PlayerCombatStats.Instance;

        var s = new Sheet
        {
            hasWeapon = weapon != null && weapon.HasWeapon,
            attackSpeed = AttackSpeedFor(dex),
            crit = CritFor(dex),
            life = MaxLifeFor(str),
            regen = RegenFor(intel),
            dash = DashFor(intel),
        };
        if (s.hasWeapon) s.damage = weapon.TotalDamage * DamageMultiplier(str);

        float swing = movement != null ? movement.SwingSeconds + movement.swingRecovery : 0f;
        if (swing > 0f) s.attacksPerSecond = s.attackSpeed / swing;
        s.damagePerSecond = s.damage * s.attacksPerSecond * (1f + s.crit * (CritDamage - 1f));
        return s;
    }

    /// <summary>True when another point would change nothing (only Dexterity has every effect capped).</summary>
    public bool IsMaxed(Stat stat) =>
        stat == Stat.Dexterity && AttackSpeedFor(dexterity) >= 1f + MaxAttackSpeedBonus - 0.001f && CritFor(dexterity) >= MaxCrit - 0.001f;

    // ------------------------------------------------------------ spending

    public void Spend(Stat stat)
    {
        if (points <= 0 || IsMaxed(stat)) return;
        points--;
        Add(stat, 1);
        spent[(int)stat]++;
        Apply();
    }

    /// <summary>Takes back everything spent since the window opened.</summary>
    public void Undo()
    {
        if (!CanUndo) return;
        for (int i = 0; i < spent.Length; i++)
        {
            Add((Stat)i, -spent[i]);
            points += spent[i];
            spent[i] = 0;
        }
        Apply();
    }

    /// <summary>The window closed: what was spent stays spent.</summary>
    public void KeepChoices() => Array.Clear(spent, 0, spent.Length);

    void Add(Stat stat, int amount)
    {
        if (stat == Stat.Strength) strength += amount;
        else if (stat == Stat.Dexterity) dexterity += amount;
        else intellect += amount;
    }

    void OnLeveledUp(int newLevel)
    {
        points += PointsPerLevel * Mathf.Max(0, newLevel - level);
        level = newLevel;
        Apply();
    }

    void Apply()
    {
        if (health != null) health.SetMaxHealth(MaxLifeFor(strength));
        Changed?.Invoke();
    }

    [ContextMenu("Test: Add 3 Points")]
    void TestAddPoints()
    {
        if (!Application.isPlaying) return;
        points += PointsPerLevel;
        Changed?.Invoke();
    }

    // ------------------------------------------------------------ combat

    /// <summary>Damage for one enemy hit; rolls for a crit.</summary>
    public float RollHit(int weaponDamage, out bool crit)
    {
        float damage = weaponDamage * DamageMultiplier(strength);
        crit = UnityEngine.Random.value < CritFor(dexterity);
        return crit ? damage * CritDamage : damage;
    }

    /// <summary>Gold slash and enemy flash, plus a tiny hitstop.</summary>
    public void CritFeedback(Health enemy)
    {
        if (enemy != null && enemy.TryGetComponent(out HitFeedback hit)) hit.Flash(CritGold, solid: true);
        if (movement != null) movement.TintSlash(CritGold);
        if (!hitStopping && !GamePause.IsPaused && isActiveAndEnabled) StartCoroutine(HitStop());
    }

    IEnumerator HitStop()
    {
        hitStopping = true;
        GamePause.SetHitStop(true);
        yield return new WaitForSecondsRealtime(HitStopTime);
        GamePause.SetHitStop(false); // stays stopped if something else paused meanwhile
        hitStopping = false;
    }

    // ------------------------------------------------------------ regen

    void OnDamaged(float amount, Vector2? from)
    {
        regenAt = Time.time + RegenDelay;
        regenPool = 0f;
    }

    // Heals in whole points, so the health bar only redraws a few times a second.
    void Update()
    {
        if (health == null || health.IsDead || GamePause.IsPaused || RespawnManager.IsDying) return;

        float missing = health.maxHealth - health.CurrentHealth;
        if (missing <= 0f || Time.time < regenAt) { regenPool = 0f; return; }

        regenPool += RegenFor(intellect) * Time.deltaTime;
        if (regenPool < Mathf.Min(1f, missing)) return;

        health.Heal(regenPool);
        regenPool = 0f;
    }
}
