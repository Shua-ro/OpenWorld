using UnityEngine;

/// <summary>
/// Everything about one kind of enemy in one file, next to its prefab in Prefabs/Enemy. The prefab points at it (its Enemy component).
/// How to add an enemy: ARCHITECTURE.md, "How to add".
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/Enemy")]
public class EnemyData : ScriptableObject
{
    [TextArea] public string notes;

    public float life = 100f;
    [Tooltip("XP the hero gets for it.")]
    public int exp;
    [Tooltip("Boss damage counts, and its BossRoom pays the XP and the loot instead of this file's Exp.")]
    public bool isBoss;

    [Header("Touching the hero (EnemyTouch)")]
    public float touchDamage = 5f;
    [Tooltip("Seconds between two hits.")]
    public float touchEvery = 1.5f;
    [Tooltip("Speed the hero is pushed away at.")]
    public float knockback = 7f;

    [Header("Walking (EnemyWalk)")]
    public float walkSpeed = 1f;

    [Header("Loot")]
    [Tooltip("On purpose: a table without anything in it counts as a mistake.")]
    public bool dropsNothing;
    public LootTable loot = new LootTable();
}
