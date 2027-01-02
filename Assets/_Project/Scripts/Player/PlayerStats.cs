using System;
using System.Collections;
using UnityEngine;

public enum Stat { Strength, Dexterity, Intellect }

/// <summary>
/// The three attributes, the points to spend on them, and every formula that uses them, skills and gear
/// (damage, crit, attack speed, life, regen, dash, dodge, less damage taken). Player adds this itself if it is missing.
/// Kept through death and saved with the game.
/// </summary>
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    public const int PointsPerLevel = 1;
    // What one point gives.
    public const float StrDamage = 0.12f, StrLife = 9f, DexSpeed = 0.12f, DexCrit = 0.03f, IntRegen = 1.5f, IntDash = 0.09f;
    public const float LifePerLevel = 10f, BaseRegen = 2f, RegenDelay = 3f;
    public const float BaseCrit = 0.05f, MaxCrit = 0.5f, CritDamage = 1.5f;
    public const float MaxAttackSpeedBonus = 0.5f, MinDashCooldown = 0.4f;
    static readonly Color CritGold = new Color32(255, 204, 64, 255), DodgeGrey = new Color32(220, 220, 225, 255);

    /// <summary>What the attributes add up to.</summary>
    public struct Sheet
    {
        public float damage, attackSpeed, attacksPerSecond, crit, critDamage, life, regen, dash, damagePerSecond, lessDamage, dodge;
        public bool hasWeapon;
    }

    [SerializeField] int points;
    [SerializeField] int strength, dexterity, intellect;
    [SerializeField, Tooltip("The hero's own damage type. A weapon with an element goes before it.")] Element element;

    /// <summary>Raised when points, attributes or level change.</summary>
    public event Action Changed;

    public int Points => points;
    public int Level => level;
    public float BaseLife => baseLife;
    /// <summary>True once something was spent since the inventory window opened.</summary>
    public bool CanUndo => spent[0] + spent[1] + spent[2] > 0;
    public float AttackSpeed => AttackSpeedFor(dexterity) + Tree(Mod.AttackSpeed) + gear.attackSpeed;
    public float DashCooldown => DashFor(intellect);
    public float CritChance => CritFor(dexterity, gear);
    /// <summary>Damage multiplier from Strength, skills and gear.</summary>
    public float Damage => DamageAs(HitElement(gear));
    /// <summary>The same against a boss, where boss damage counts too.</summary>
    public float DamageToBoss => Damage + gear.bossDamage;
    /// <summary>The same for a hit of this element, whatever the sword's is.</summary>
    public float DamageAs(Element hit) => DamageMultiplier(strength, gear, hit);
    public float DamageToBossAs(Element hit) => DamageAs(hit) + gear.bossDamage;
    public float CritMultiplier => CritMultiplierFor(gear);
    /// <summary>Walking speed multiplier from skills and gear.</summary>
    public float MoveSpeed => 1f + Tree(Mod.MoveSpeed) + gear.moveSpeed;
    /// <summary>How much likelier mana stones are: 0.1 = a tenth.</summary>
    public static float StoneFind => Instance != null ? Instance.gear.stoneFind : 0f;
    /// <summary>What the lines on everything worn add up to.</summary>
    public GearBonus Gear => gear;
    /// <summary>The "spend your points" message was seen; comes back with the next level.</summary>
    public bool HintSeen { get; private set; }

    readonly int[] spent = new int[3];
    GearBonus gear;
    Health health;
    PlayerMovement movement;
    Experience experience;
    float baseLife, regenPool, regenAt;
    int level = 1;
    bool hitStopping;
    float hitStopUntil;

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
        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Defence = Defend;
        }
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
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Defence = null;
        }
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ formulas

    // What the skill tree adds.
    static float Tree(Mod mod) => PlayerSkills.Instance != null ? PlayerSkills.Instance.Sum(mod) : 0f;

    /// <summary>The one damage type of every hit with this gear: the weapon's element, else the hero's, else physical.</summary>
    public Element HitElement(GearBonus gear) => gear.element != Element.Physical ? gear.element : element;

    /// <summary>Does a line for this element do anything with this gear on: the sword's hits, or the tome's in the Basic attack spot.</summary>
    public bool Counts(Element needs, GearBonus gear) => needs == HitElement(gear) || BasicAttack.Tome?.element == needs;

    /// <summary>The tome in the Basic attack spot that changes the swing itself (Ember Cut). Null = the plain sword.</summary>
    public static Tome Cutting => BasicAttack.Tome as EmberCut;
    /// <summary>Of the basic attack's hits.</summary>
    public Element BasicElement(GearBonus gear) => Cutting?.element ?? HitElement(gear);

    // Lines for another element than the hit's do nothing.
    float DamageMultiplier(int str, GearBonus gear, Element hit) =>
        1f + StrDamage * str + Tree(Mod.Damage) + gear.damage + gear.Matching(hit);
    static float CritMultiplierFor(GearBonus gear) =>
        (PlayerSkills.Instance != null ? PlayerSkills.Instance.CritMultiplier : CritDamage) + gear.critDamage;
    public static float LessDamageFor(GearBonus gear) => Mathf.Min(gear.armour + gear.lessDamage, LootRules.MaxLessDamage / 100f);
    public static float ResistFor(GearBonus gear, Element hit) => Mathf.Min(gear.Resist(hit), LootRules.MaxResist / 100f);
    /// <summary>What is left of a hit on the hero, as a share. Armour is for physical hits only; "-% damage taken" works on all.</summary>
    public static float LeftOfHit(GearBonus gear, Element hit) => hit == Element.Physical ? 1f - LessDamageFor(gear)
        : (1f - ResistFor(gear, hit)) * (1f - Mathf.Min(gear.lessDamage, LootRules.MaxLessDamage / 100f));
    public static float DodgeFor(GearBonus gear) => Mathf.Min(gear.dodge, LootRules.MaxDodge / 100f);
    /// <summary>The Dexterity part only: it is capped, the skill tree's and gear's come on top.</summary>
    public static float AttackSpeedFor(int dex) => 1f + Mathf.Min(DexSpeed * dex, MaxAttackSpeedBonus);
    public static float CritFor(int dex, GearBonus gear) => Mathf.Min(BaseCrit + DexCrit * dex + Tree(Mod.Crit) + gear.crit + Titles.Crit, MaxCrit);

    float DashFor(int intel)
    {
        float cooldown = movement != null ? movement.dashCooldown : 0.6f;
        return Mathf.Max(MinDashCooldown, cooldown / (1f + IntDash * intel + Tree(Mod.DashRecovery)));
    }

    float MaxLifeFor(int str, GearBonus gear)
    {
        float life = baseLife + LifePerLevel * (level - 1) + StrLife * str + Tree(Mod.Life) + gear.life;
        bool twin = PlayerSkills.Instance != null && PlayerSkills.Instance.Has(Power.TwinDash);
        return Mathf.Round(twin ? life * PlayerSkills.TwinDashLife : life);
    }

    /// <summary>What every swing of the sword is multiplied by.</summary>
    public float SwingPower => movement != null ? movement.sword.swingPower : 1f;

    static float RegenFor(int intel) => BaseRegen + IntRegen * intel + Tree(Mod.Regen);

    public int Get(Stat stat) => stat == Stat.Strength ? strength : stat == Stat.Dexterity ? dexterity : intellect;

    /// <summary>The numbers now, or with one more point in <paramref name="extra"/>.</summary>
    public Sheet Calculate(Stat? extra = null)
    {
        int str = strength + (extra == Stat.Strength ? 1 : 0);
        int dex = dexterity + (extra == Stat.Dexterity ? 1 : 0);
        int intel = intellect + (extra == Stat.Intellect ? 1 : 0);
        var combat = PlayerCombatStats.Instance;
        return Calculate(str, dex, intel, gear, combat != null ? combat.TotalDamage : 0);
    }

    /// <summary>The numbers with other gear on.</summary>
    public Sheet CalculateWith(GearBonus otherGear, WeaponData weapon) =>
        Calculate(strength, dexterity, intellect, otherGear, weapon != null ? weapon.Total : 0);

    Sheet Calculate(int str, int dex, int intel, GearBonus gear, int weaponDamage)
    {
        var s = new Sheet
        {
            hasWeapon = weaponDamage > 0,
            attackSpeed = AttackSpeedFor(dex) + Tree(Mod.AttackSpeed) + gear.attackSpeed,
            crit = CritFor(dex, gear),
            critDamage = CritMultiplierFor(gear),
            lessDamage = LessDamageFor(gear),
            dodge = DodgeFor(gear),
            life = MaxLifeFor(str, gear),
            regen = RegenFor(intel),
            dash = DashFor(intel),
        };
        // Keystones: what every hit loses, what normal hits lose, and what crits deal.
        var skills = PlayerSkills.Instance;
        float less = skills != null ? skills.DamageFactor : 1f;
        float normal = skills != null ? skills.NormalHitFactor : 1f;
        float slower = 1f;
        float full = weaponDamage * DamageMultiplier(str, gear, BasicElement(gear)) * less;
        if (Cutting != null)
        {
            full *= Support.PowerOf(BasicAttack.Item);
            slower = Support.WaitOf(BasicAttack.Item);
        }
        full *= SwingPower;
        s.damage = full * normal;

        float swing = movement != null ? movement.sword.SwingSeconds + movement.sword.swingRecovery : 0f;
        if (swing > 0f) s.attacksPerSecond = s.attackSpeed / swing / slower;
        s.damagePerSecond = full * s.attacksPerSecond * ((1f - s.crit) * normal + s.crit * s.critDamage);
        return s;
    }

    /// <summary>True when another point would change nothing (only Dexterity has every effect capped). Gear doesn't count: it comes off again.</summary>
    public bool IsMaxed(Stat stat) =>
        stat == Stat.Dexterity && AttackSpeedFor(dexterity) >= 1f + MaxAttackSpeedBonus - 0.001f && CritFor(dexterity, default) >= MaxCrit - 0.001f;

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

    /// <summary>A saved game. The points left are worked out from the level.</summary>
    public void Restore(int newLevel, int str, int dex, int intel)
    {
        level = newLevel;
        strength = Mathf.Max(0, str);
        dexterity = Mathf.Max(0, dex);
        intellect = Mathf.Max(0, intel);
        points = Mathf.Max(0, PointsPerLevel * (level - 1) - strength - dexterity - intellect);
        KeepChoices();
        Apply();
    }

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
        HintSeen = false;
        Apply();
    }

    public void MarkHintSeen()
    {
        if (HintSeen) return;
        HintSeen = true;
        Changed?.Invoke();
    }

    /// <summary>The skill tree changed. Life keeps the same share, so taking and resetting never heals.</summary>
    public void ApplySkills()
    {
        if (health != null) health.SetMaxHealth(MaxLifeFor(strength, gear), keepShare: true);
        Changed?.Invoke();
    }

    /// <summary>Something else is worn. Life stays the same number, cut off at the new maximum: swapping never heals.</summary>
    public void SetGear(GearBonus worn)
    {
        gear = worn;
        if (health != null) health.SetMaxHealth(MaxLifeFor(strength, gear), keepLife: true);
        Changed?.Invoke();
    }

    void Apply()
    {
        if (health != null) health.SetMaxHealth(MaxLifeFor(strength, gear));
        Changed?.Invoke();
    }

    [ContextMenu("Test: Add Stat Point")]
    void TestAddPoints()
    {
        if (!Application.isPlaying) return;
        points += PointsPerLevel;
        HintSeen = false;
        Changed?.Invoke();
    }

    // ------------------------------------------------------------ combat

    // Health asks this for every hit on the hero. Returns what is left of it, 0 = dodged.
    float Defend(float amount, Element hit)
    {
        if (UnityEngine.Random.value < DodgeFor(gear))
        {
            FloatingText.Show(transform.position + new Vector3(0f, 1.1f), "Dodged", DodgeGrey);
            return 0f;
        }
        return amount * LeftOfHit(gear, hit) * GuildGates.DamageTimes(BossRoom.Fight != null ? BossRoom.Fight.BossRank : null);
    }

    /// <summary>Gold slash and enemy flash.</summary>
    public void CritFeedback(Health enemy)
    {
        if (enemy != null && enemy.TryGetComponent(out HitFeedback hit)) hit.Flash(CritGold, solid: true);
        if (movement != null) movement.sword.TintSlash(CritGold);
    }

    /// <summary>The game stands still for a moment because a hit landed. Attack speed shortens it, or fast swings would lose the most.</summary>
    public void HitFreeze(bool crit)
    {
        Freeze(movement == null ? 0f : (crit ? movement.sword.critFreeze : movement.sword.hitFreeze) / AttackSpeed);
    }

    /// <summary>The game stands still for a moment.</summary>
    public void Freeze(float seconds)
    {
        if (seconds <= 0f || GamePause.IsPaused || !isActiveAndEnabled) return;
        hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds); // two at once: the longer one
        if (!hitStopping) StartCoroutine(HitStop());
    }

    public bool IsFrozen => hitStopping;

    IEnumerator HitStop()
    {
        hitStopping = true;
        GamePause.SetHitStop(true);
        while (Time.unscaledTime < hitStopUntil) yield return null;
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
