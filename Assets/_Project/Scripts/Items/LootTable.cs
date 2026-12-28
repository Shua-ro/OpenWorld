using System;
using UnityEngine;

/// <summary>What an enemy drops: a part of its <see cref="EnemyData"/> file. Chances are percentages, and each row is rolled on its own.
/// What the words mean (rarity, stones, lines) is in <see cref="LootRules"/>.</summary>
[Serializable]
public class LootTable
{
    [Serializable]
    public class Drop
    {
        [Tooltip("The Item Name of an item in Resources/Items.")]
        public string item;
        public float chance = 100f;
        public int count = 1;
        [Tooltip("Only in this place: its scene name. Empty = everywhere.")]
        public string onlyIn;
    }

    public Drop[] items = new Drop[0];
    [Tooltip("One mana stone, of a grade picked from LootRules.Stones.")]
    public float stone;

    [Header("One piece of gear")]
    public float gear;
    public LootRules.Odds rarity;
    [Tooltip("On: gear of the grade below. Off: of the place's grade.")]
    public bool ownGrade;
    public Grade grade;

    [Header("A Unique instead of the gear")]
    [Tooltip("Its Item Name. Empty = none.")]
    public string unique;
    public float uniqueChance;
    [Tooltip("Bosses: certain at this win at the latest, if it hasn't dropped since the last one.")]
    public int uniqueBy;

    /// <summary>This row's chance here. <paramref name="stoneFind"/>: see <see cref="Loot.Roll"/>.</summary>
    public static float ChanceOf(Drop drop, string zone, float stoneFind = 0f) =>
        !string.IsNullOrEmpty(drop.onlyIn) && drop.onlyIn != zone ? 0f : ManaStones.GradeOf(drop.item) != null ? drop.chance * (1f + stoneFind) : drop.chance;

    /// <summary>How often all rows together give nothing in this place, in percent, before <see cref="Loot"/> fills up.</summary>
    public float EmptyIn(string zone)
    {
        static float Not(float percent) => 1f - Mathf.Clamp01(percent / 100f);
        float empty = 100f * Not(stone) * Not(gear) * (HasUnique ? Not(uniqueChance) : 1f);
        foreach (var drop in items) empty *= Not(ChanceOf(drop, zone));
        return empty;
    }

    public bool HasUnique => !string.IsNullOrEmpty(unique);
    public Grade GradeIn(string zone) => ownGrade ? grade : WorldPlaces.GradeOf(zone);
}
