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

    public bool HasUnique => !string.IsNullOrEmpty(unique);
    public Grade GradeIn(string zone) => ownGrade ? grade : WorldPlaces.GradeOf(zone);
}
