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
    [Tooltip("XP the hero gets for it. Less when he is far above its level (ExpRules).")]
    public int exp;
    [Tooltip("The hero's level it is made for. From 2 levels above it he gets less XP for it.")]
    public int level;
    [Tooltip("Boss damage counts, and its Rank pays the XP instead of this file's Exp.")]
    public bool isBoss;
    [Tooltip("Only for a boss: what it pays (ExpRules).")]
    public Grade rank;

    [Header("Touching the hero (EnemyTouch)")]
    public float touchDamage = 5f;
    [Tooltip("Seconds between two hits.")]
    public float touchEvery = 1.5f;
    [Tooltip("Speed the hero is pushed away at.")]
    public float knockback = 7f;

    [Header("Elements (Physical = none). A SlimeColour on the prefab goes before these")]
    public Element touchElement;
    [Tooltip("Takes less from this element (LootRules.EnemyResists).")]
    public Element resists;
    [Tooltip("Takes more from this element (LootRules.EnemyWeak).")]
    public Element weakTo;

    [Header("Walking (EnemyWalk)")]
    public float walkSpeed = 1f;

    [Header("Its body, for the elite look (tiles)")]
    public Vector2 bodySize;
    [Tooltip("Height of the body's middle above the root.")]
    public float bodyMiddle;

    [Header("Loot")]
    [Tooltip("On purpose: a table without anything in it counts as a mistake.")]
    public bool dropsNothing;
    public LootTable loot = new LootTable();
}
