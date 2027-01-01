using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Skill points, the taken nodes of the SkillTree, and what the notables and keystones
/// do in a fight. All the player's damage goes through Hit. Player adds this itself.
/// Kept through death and saved with the game.
/// </summary>
public class PlayerSkills : MonoBehaviour
{
    public static PlayerSkills Instance { get; private set; }

    public const float ResetDelay = 5f;
    public const float AllInCrit = 2.5f, AllInNormal = 0.9f, UnbrokenDamage = 0.9f, TwinDashLife = 0.9f;
    const float ThirdStrikeBonus = 1.6f, SwingGap = 1f;
    const float ExecuteBonus = 1.5f, SlipstreamBonus = 1.25f, SlipstreamTime = 2f;
    const float CutRadius = 0.6f;
    const float RiposteShare = 0.1f, RiposteRadius = 2f, RiposteCooldown = 2f;
    const float UnbrokenLife = 0.3f, UnbrokenSafe = 1.5f, UnbrokenCooldown = 60f;
    const float BreathShare = 0.03f;
    static readonly Color RiposteGreen = new Color32(132, 190, 96, 255);
    static readonly Color UnbrokenGold = new Color32(250, 214, 120, 255);

    [SerializeField] int points;

    /// <summary>Raised when points or taken nodes change.</summary>
    public event Action Changed;

    public int Points => points;
    /// <summary>The "spend a skill point" message was seen; comes back with the next level.</summary>
    public bool HintSeen { get; private set; }
    /// <summary>Not hit for a while, so the tree may be reset.</summary>
    public bool CanReset => Time.time - lastHitAt >= ResetDelay;

    /// <summary>Before gear: see PlayerStats.CritMultiplier.</summary>
    public float CritMultiplier => Has(Power.AllIn) ? AllInCrit : PlayerStats.CritDamage;
    public float NormalHitFactor => Has(Power.AllIn) ? AllInNormal : 1f;
    public float DamageFactor => Has(Power.Unbroken) ? UnbrokenDamage : 1f;

    readonly bool[] taken = new bool[SkillTree.Nodes.Length];
    readonly float[] sums = new float[System.Enum.GetValues(typeof(Mod)).Length]; // per Mod, of everything taken
    readonly bool[] powers = new bool[System.Enum.GetValues(typeof(Power)).Length]; // the same
    Health health;
    Experience experience;
    SkillRingVfx riposteRing, unbrokenRing;
    float lastHitAt = -999f, lastSwingAt = -999f, slipstreamUntil, riposteReadyAt, unbrokenReadyAt;
    int level = 1, swings;
    bool riposteQueued;
    float swingBonus = 1f; // Third Strike
    bool swingFroze;       // this swing already stopped the game for a moment
    WeaponData burstWeapon; // Gulper's Tooth: every 5th hit that lands bursts
    int burstHits;
    readonly HashSet<Health> swingHit = new HashSet<Health>();

    void Awake()
    {
        Instance = this;
        taken[StartNode] = true;
        health = GetComponent<Health>();
        experience = GetComponent<Experience>();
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
            health.LastStand = Unbroken;
        }
    }

    void OnDestroy()
    {
        if (experience != null) experience.LeveledUp -= OnLeveledUp;
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.LastStand = null;
        }
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ the tree

    public bool IsTaken(int i) => taken[i];

    public bool Has(Power power) => powers[(int)power];

    /// <summary>Where this hero's path starts.</summary>
    public int StartNode { get; private set; } = SkillTree.StartOf(Hero.Swordsman);

    /// <summary>The hero this game is played with. Comes before Restore.</summary>
    public void SetHero(Hero hero)
    {
        int start = SkillTree.StartOf(hero);
        if (start < 0 || start == StartNode) return;
        taken[StartNode] = false;
        taken[StartNode = start] = true;
    }

    public bool AnyTaken
    {
        get
        {
            for (int i = 0; i < taken.Length; i++)
                if (taken[i] && i != StartNode) return true;
            return false;
        }
    }

    /// <summary>Linked to a taken node.</summary>
    public bool Reachable(int i)
    {
        foreach (int n in SkillTree.Neighbours[i])
            if (taken[n]) return true;
        return false;
    }

    /// <summary>A second keystone, a keystone without an effect yet, or where another hero starts.</summary>
    public bool Blocked(int i)
    {
        if (SkillTree.Nodes[i].kind == SkillKind.Start) return !taken[i];
        if (taken[i] || SkillTree.Nodes[i].kind != SkillKind.Keystone) return false;
        if (SkillTree.Nodes[i].empty) return true;
        for (int k = 0; k < taken.Length; k++)
            if (taken[k] && SkillTree.Nodes[k].kind == SkillKind.Keystone) return true;
        return false;
    }

    public float Sum(Mod mod) => sums[(int)mod];

    /// <summary>The fewest untaken nodes leading to <paramref name="target"/>, in order, ending with it.</summary>
    public List<int> Route(int target)
    {
        var route = new List<int>();
        if (taken[target]) return route;

        var from = new int[taken.Length];
        var queue = new Queue<int>();
        for (int i = 0; i < taken.Length; i++)
        {
            from[i] = taken[i] ? i : -1;
            if (taken[i]) queue.Enqueue(i);
        }
        while (queue.Count > 0 && from[target] < 0)
        {
            int at = queue.Dequeue();
            foreach (int n in SkillTree.Neighbours[at])
                if (from[n] < 0 && (n == target || !Blocked(n))) { from[n] = at; queue.Enqueue(n); }
        }
        if (from[target] < 0) return route;

        for (int i = target; !taken[i]; i = from[i]) route.Insert(0, i);
        return route;
    }

    public void Take(int i)
    {
        if (taken[i] || points <= 0 || !Reachable(i) || Blocked(i)) return;
        points--;
        taken[i] = true;
        Apply();
    }

    /// <summary>Gives every point back. (Not called Reset: Unity has its own message by that name.)</summary>
    public void ResetTree()
    {
        if (!CanReset || !AnyTaken) return;
        for (int i = 0; i < taken.Length; i++)
        {
            if (!taken[i] || i == StartNode) continue;
            taken[i] = false;
            points++;
        }
        Apply(); // Unbroken's cooldown stays
    }

    /// <summary>The taken nodes, for the save file.</summary>
    public List<string> TakenIds()
    {
        var ids = new List<string>();
        for (int i = 0; i < taken.Length; i++)
            if (taken[i] && i != StartNode) ids.Add(SkillTree.Nodes[i].id);
        return ids;
    }

    /// <summary>A saved game. The points left are worked out from the level, so nodes that were
    /// removed from the tree, or no longer connect, give their point back.</summary>
    public void Restore(int newLevel, List<string> ids)
    {
        level = newLevel;
        points = Mathf.Max(0, level - 1);
        for (int i = 0; i < taken.Length; i++) taken[i] = i == StartNode;

        var left = new HashSet<string>(ids);
        for (bool found = true; found;) // outwards from the start, however they were listed
        {
            found = false;
            foreach (string id in ids)
            {
                int i = left.Contains(id) ? SkillTree.IndexOf(id) : -1;
                if (i < 0 || taken[i] || points <= 0 || !Reachable(i) || Blocked(i)) continue;
                taken[i] = found = true;
                left.Remove(id);
                points--;
            }
        }
        if (left.Count > 0) Debug.LogWarning("[Save] The skill tree changed, points given back for: " + string.Join(", ", left));
        Apply();
    }

    public void MarkHintSeen()
    {
        if (HintSeen) return;
        HintSeen = true;
        Changed?.Invoke();
    }

    void Apply()
    {
        System.Array.Clear(sums, 0, sums.Length);
        System.Array.Clear(powers, 0, powers.Length);
        for (int i = 0; i < taken.Length; i++)
        {
            if (!taken[i]) continue;
            foreach (var m in SkillTree.Nodes[i].mods) sums[(int)m.mod] += m.amount;
            if (SkillTree.Nodes[i].power != Power.None) powers[(int)SkillTree.Nodes[i].power] = true;
        }

        if (PlayerStats.Instance != null) PlayerStats.Instance.ApplySkills();
        Changed?.Invoke();
    }

    void OnLeveledUp(int newLevel)
    {
        points += Mathf.Max(0, newLevel - level);
        level = newLevel;
        HintSeen = false;
        Changed?.Invoke();
    }

    [ContextMenu("Test: Add 5 Skill Points")]
    void TestAddPoints()
    {
        if (!Application.isPlaying) return;
        points += 5;
        HintSeen = false;
        Changed?.Invoke();
    }

    // ------------------------------------------------------------ combat

    /// <summary>
    /// Every hit of the player's. Normally weapon damage x <paramref name="multiplier"/>, with
    /// attributes, skills and a crit roll. <paramref name="plain"/>: the multiplier IS the damage,
    /// with no crit and no bonuses (Riposte). <paramref name="swing"/>: the sword itself, so the game freezes on any hit, not only on crits.
    /// <paramref name="element"/>: of this hit; null = the sword's.
    /// </summary>
    public void Hit(Health enemy, float multiplier, bool plain = false, bool swing = false, Element? element = null)
    {
        if (enemy == null || enemy.IsDead) return;

        var stats = PlayerStats.Instance;
        float damage = multiplier;
        bool crit = false, burst = false;
        if (!plain)
        {
            var weapon = PlayerCombatStats.Instance;
            if (weapon == null) return;
            if (burstWeapon != weapon.CurrentWeapon) { burstWeapon = weapon.CurrentWeapon; burstHits = 0; }
            burst = burstWeapon != null && burstWeapon.burstEvery > 0 && burstHits + 1 >= burstWeapon.burstEvery;
            if (stats != null) crit = UnityEngine.Random.value < stats.CritChance;
            damage = NormalHit(enemy, multiplier, element);
            if (burst) damage *= burstWeapon.burstDamage;
            // NormalHit has All In's loss in it; a crit does not lose it.
            if (crit) damage *= stats.CritMultiplier / NormalHitFactor;
        }

        float before = enemy.CurrentHealth;
        if (!enemy.TakeDamage(damage, (Vector2)transform.position)) return;
        Sfx.Play(crit ? Sound.Crit : Sound.Hit);
        if (!plain) burstHits = burst ? 0 : burstHits + 1;
        if (burst)
        {
            SlimeSplash.Show(enemy.transform.position + Vector3.up * 0.2f, new Vector2(2.6f, 1.8f), 22,
                enemy.TryGetComponent(out SlimeColour slime) ? slime.splash : null);
            Sfx.Play(Sound.Splat);
        }
        if (crit) stats.CritFeedback(enemy);
        // Once a swing, however many it hits (those hit in the same moment share it).
        if (stats != null && (swing ? !swingFroze || stats.IsFrozen : crit)) stats.HitFreeze(crit);
        if (swing) swingFroze = true;
        if (enemy.IsDead && health != null && Has(Power.SecondBreath)) health.Heal(health.maxHealth * BreathShare);
        if (health == null || stats == null) return;
        // Life from gear: a share of the life the enemy really lost, and some for each kill. Heal does nothing for a dead hero and stops at full life.
        if (!plain) health.Heal((before - enemy.CurrentHealth) * stats.Gear.lifeSteal);
        if (enemy.IsDead) health.Heal(stats.Gear.lifeOnKill);
    }

    /// <summary>The damage of a hit without crit and burst. <paramref name="element"/>: null = the sword's.</summary>
    public float NormalHit(Health enemy, float multiplier, Element? element = null)
    {
        var weapon = PlayerCombatStats.Instance;
        if (weapon == null || enemy == null) return 0f;
        float damage = multiplier * weapon.TotalDamage * DamageFactor;
        var stats = PlayerStats.Instance;
        Element hit = element ?? (stats != null ? stats.HitElement(stats.Gear) : Element.Physical);
        if (stats != null) damage *= (IsBoss(enemy) ? stats.DamageToBossAs(hit) : stats.DamageAs(hit)) * NormalHitFactor;
        if (Has(Power.Executioner) && enemy.CurrentHealth <= enemy.maxHealth * 0.5f) damage *= ExecuteBonus;
        if (Has(Power.Slipstream) && Time.time < slipstreamUntil) damage *= SlipstreamBonus;
        if (enemy.TryGetComponent(out Enemy kind)) damage *= kind.Takes(hit);
        return damage;
    }

    static bool IsBoss(Health enemy) => enemy.TryGetComponent(out Enemy kind) && kind.IsBoss;

    /// <summary>A swing starts. True if it is a Third Strike.</summary>
    public bool StartSwing()
    {
        if (Time.time - lastSwingAt > SwingGap) swings = 0;
        lastSwingAt = Time.time;
        swings++;

        bool third = swings % 3 == 0 && Has(Power.ThirdStrike);
        swingBonus = third ? ThirdStrikeBonus : 1f;
        swingHit.Clear();
        swingFroze = false;
        return third;
    }

    /// <summary>What the swing that runs is multiplied by (Third Strike).</summary>
    public float SwingBonus => swingBonus;

    /// <summary>The sword touched an enemy. Once per swing: a knocked back enemy can leave the hitbox and come back.</summary>
    public void SwingHit(Health enemy)
    {
        if (enemy == null || !swingHit.Add(enemy)) return;
        Hit(enemy, swingBonus * (PlayerStats.Instance != null ? PlayerStats.Instance.SwingPower : 1f), swing: true);
    }

    /// <summary>A skill from a tome begins to hit: it may stop the game for a moment again.</summary>
    public void StartSkillHit() => swingFroze = false;

    /// <summary>A hit of a skill. <paramref name="times"/>: how many normal swings it is worth.</summary>
    public void SkillHit(Health enemy, float times, Element? element = null) =>
        Hit(enemy, times * (PlayerStats.Instance != null ? PlayerStats.Instance.SwingPower : 1f), swing: true, element: element);

    public void StartDash() => slipstreamUntil = Time.time + SlipstreamTime;

    /// <summary>Cutting Dash: hits every enemy along the way that isn't in <paramref name="alreadyHit"/> yet.</summary>
    public void CutAlong(Vector2 from, Vector2 to, HashSet<Health> alreadyHit)
    {
        float cut = Player.Instance.Movement.cuttingDashDamage;
        Vector2 way = to - from;
        foreach (var found in Physics2D.CircleCastAll(from, CutRadius, way.normalized, way.magnitude))
        {
            Health enemy = EnemyBody(found.collider);
            if (enemy != null && alreadyHit.Add(enemy)) Hit(enemy, cut);
        }
    }

    // The body only: the big aggro and attack triggers don't count.
    public static Health EnemyBody(Collider2D c) =>
        c != null && !c.isTrigger && c.CompareTag("Enemy") ? c.GetComponentInParent<Health>() : null;

    /// <summary>Death or respawn: drop whatever was running (not the cooldowns).</summary>
    public void StopEffects()
    {
        if (SkillCaster.Instance != null) SkillCaster.Instance.Stop();
        riposteQueued = false;
        slipstreamUntil = 0f;
        swings = 0;
        swingBonus = 1f;
        riposteRing?.Stop();
        unbrokenRing?.Stop();
    }

    void OnDamaged(float amount, Vector2? from)
    {
        lastHitAt = Time.time;
        if (health.CurrentHealth > 0f) Sfx.Play(Sound.Hurt); // the last hit has its own sound, in RespawnManager

        // Only queued: hitting back here would run in the middle of TakeDamage.
        if (health.CurrentHealth <= 0f || !Has(Power.Riposte) || Time.time < riposteReadyAt) return;
        riposteReadyAt = Time.time + RiposteCooldown;
        riposteQueued = true;
    }

    // Health asks this before a killing blow. Returns the life to keep, or 0 to die.
    float Unbroken()
    {
        if (!Has(Power.Unbroken) || Time.time < unbrokenReadyAt) return 0f;
        unbrokenReadyAt = Time.time + UnbrokenCooldown;
        health.MakeInvulnerable(UnbrokenSafe);
        unbrokenRing ??= NewRing();
        Sfx.Play(Sound.Unbroken);
        unbrokenRing.Play(UnbrokenGold, 1.5f);
        return health.maxHealth * UnbrokenLife;
    }

    void Riposte()
    {
        riposteRing ??= NewRing();
        riposteRing.Play(RiposteGreen, RiposteRadius);

        var hit = new HashSet<Health>();
        foreach (var c in Physics2D.OverlapCircleAll(transform.position, RiposteRadius))
        {
            Health enemy = EnemyBody(c);
            if (enemy != null && hit.Add(enemy)) Hit(enemy, health.maxHealth * RiposteShare, plain: true);
        }
    }

    // Made on first use, so the hurt flash (which collects sprites once) leaves it alone.
    SkillRingVfx NewRing() => new SkillRingVfx(transform, GetComponent<SpriteRenderer>());

    void Update()
    {
        riposteRing?.Tick(Time.deltaTime);
        unbrokenRing?.Tick(Time.deltaTime);

        if (!riposteQueued) return;
        if (health == null || health.IsDead || RespawnManager.IsDying) { riposteQueued = false; return; }
        if (GamePause.IsPaused) return;
        riposteQueued = false;
        Riposte();
    }
}
