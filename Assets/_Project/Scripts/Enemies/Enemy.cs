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
        health.SetMaxHealth(data.life * (night ? NightRules.Life : 1f), keepShare: true);
    }

    void OnDied(Health _)
    {
        if (data.dropsNothing || data.isBoss) return; // a boss: see BossRoom
        ItemDropper.Scatter(Loot.Roll(data.loot, Zones.Current, stoneFind: PlayerStats.StoneFind, night: AtNight), transform.position, ItemDropper.Close);
    }
}
