using UnityEngine;

/// <summary>
/// Drops loot when this enemy dies. Listens to the Health on the same object, so Health doesn't need to know
/// drops exist. What drops, and how often, is in <see cref="LootRules"/>.
/// </summary>
[RequireComponent(typeof(Health))]
public class MobDrops : MonoBehaviour
{
    [Tooltip("Whose table: see LootRules.")]
    public Mob mob;

    Health health;

    void Awake() => health = GetComponent<Health>();

    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    void OnDied(Health _) => ItemDropper.Scatter(Loot.Roll(LootRules.Of(mob), Zones.Current, stoneFind: PlayerStats.StoneFind), transform.position, ItemDropper.Close);
}
