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

    void OnDied(Health _)
    {
        if (data.dropsNothing || data.isBoss) return; // a boss: see BossRoom
        ItemDropper.Scatter(Loot.Roll(data.loot, Zones.Current, stoneFind: PlayerStats.StoneFind), transform.position, ItemDropper.Close);
    }
}
