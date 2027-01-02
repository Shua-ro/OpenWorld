using UnityEngine;

/// <summary>
/// On the root of every enemy: which <see cref="EnemyData"/> it is, and its loot when it dies. Health takes its life and XP from there,
/// EnemyWalk and EnemyTouch the rest. A new way to fight is one more small component beside those two.
/// </summary>
[RequireComponent(typeof(Health))]
public class Enemy : MonoBehaviour
{
    public EnemyData data;

    public bool IsBoss => data != null && data.isBoss;

    /// <summary>It has the night's life, damage and drops: see <see cref="NightRules"/>.</summary>
    public bool AtNight { get; private set; }
    /// <summary>What its touch does now. Never written into the data file: every enemy of the kind shares it.</summary>
    public float TouchDamage => data.touchDamage * (AtNight ? NightRules.Damage : 1f);

    /// <summary>The element of its touch.</summary>
    /// <summary>None for an ordinary one: see <see cref="Elites"/>.</summary>
    public Elites.Twist Twist { get; private set; }
    bool Elite => Twist != Elites.Twist.None;
    bool Fast => Twist == Elites.Twist.Fast;

    public float FullLife => data.life * GuildGates.LifeTimes(data) * (AtNight ? NightRules.Life : 1f) * (Elite ? Elites.Life : 1f);
    public int Exp => data.exp * (Elite ? Elites.Exp : 1);
    public float WalkSpeed => data.walkSpeed * (Fast ? Elites.Speed : 1f);
    /// <summary>What every pause between two of its attacks is multiplied by.</summary>
    public float PauseTimes => Fast ? Elites.Pause : 1f;
    public float TouchEvery => data.touchEvery * PauseTimes;
    public bool Shielded => TryGetComponent(out Elite elite) && elite.Shielded;
    /// <summary>The middle of its feet on the floor.</summary>
    public Vector2 Feet => (Vector2)transform.position + Vector2.up * (data.bodyMiddle - data.bodySize.y / 2f);

    /// <summary>Once, before it moves. It may still be switched off (the farm packs).</summary>
    public void MakeElite(Elites.Twist twist)
    {
        if (twist == Elites.Twist.None || Elite) return;
        Twist = twist;
        var its = GetComponent<Health>();
        gameObject.AddComponent<Elite>().Arm(this, its);
        if (its.CurrentHealth <= 0f) return; // not awake yet: Health.Awake asks for the numbers itself
        its.SetMaxHealth(FullLife, keepShare: true);
        its.expWhenKilled = Exp;
    }

    public Element TouchElement => TryGetComponent(out SlimeColour colour) ? colour.touchElement : data.touchElement;

    /// <summary>What a hit of this element is multiplied by: resisted, weak or neither.</summary>
    public float Takes(Element hit)
    {
        if (hit == Element.Physical) return 1f;
        bool coloured = TryGetComponent(out SlimeColour colour);
        if (hit == (coloured ? colour.resists : data.resists)) return 1f - LootRules.EnemyResists / 100f;
        if (hit == (coloured ? colour.weakTo : data.weakTo)) return 1f + LootRules.EnemyWeak / 100f;
        return 1f;
    }

    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
        if (data != null) return;
        Debug.LogError($"[Enemy] '{name}' has no data file: put one in its Enemy component. It drops nothing now.", this);
        data = ScriptableObject.CreateInstance<EnemyData>();
        data.dropsNothing = true;
    }

    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    // Here, not in Awake: a loaded game sets the clock after the zone is there.
    void Update()
    {
        if (data.isBoss) return;
        bool night = NightRules.IsWild(gameObject.scene.name);
        // A hurt one stays as it is, so no bar jumps in a fight.
        if (night == AtNight || health.IsDead || health.CurrentHealth < health.maxHealth) return;
        AtNight = night;
        health.SetMaxHealth(FullLife, keepShare: true);
    }

    void OnDied(Health _)
    {
        if (data.dropsNothing || data.isBoss) return; // a boss: see BossRoom
        var drops = Loot.Roll(data.loot, Zones.Current, stoneFind: PlayerStats.StoneFind, night: AtNight, stones: GuildGates.Stones);
        if (Elite) drops.InsertRange(0, Loot.ForElite(PlayerStats.StoneFind));
        ItemDropper.Scatter(drops, transform.position, ItemDropper.Close);
    }
}
