using UnityEngine;

/// <summary>
/// Every rule behind EXP, in one place: what a level needs, what a boss of each rank pays, and how little an enemy far below the hero gives.
/// What one ordinary enemy gives is in its EnemyData, what a quest gives in its QuestData (quests always pay in full).
/// </summary>
public static class ExpRules
{
    // ------------------------------------------------------------ levels

    // Every level needs half more than the one before: 150, 220, 340, 510, 760... 3840 at level 9.
    const float FirstLevel = 150f, Growth = 1.5f;

    /// <summary>EXP from this level to the next.</summary>
    public static float Needed(int level) => Mathf.Round(FirstLevel * Mathf.Pow(Growth, level - 1) / 10f) * 10f;

    // ------------------------------------------------------------ bosses

    // The first win over a boss of rank F, E, D, C, B, A, S. Each rank pays double the one before.
    static readonly int[] FirstWin = { 250, 500, 1000, 2000, 4000, 8000, 16000 };
    const int LaterShare = 10; // every later win pays a tenth of it

    /// <summary>What a boss of this rank pays. The first win is always paid in full, a later one shrinks with the hero's level like any enemy.</summary>
    public static int Boss(Grade rank, bool firstWin) => firstWin ? FirstWin[(int)rank] : FirstWin[(int)rank] / LaterShare;

    // ------------------------------------------------------------ enemies below the hero

    // One level above the enemy costs nothing. Every level after that takes a quarter away, but a little always stays.
    const int FreeLevels = 1;
    const float LessPerLevel = 0.25f, Least = 0.05f;

    /// <summary>What is left of an enemy's EXP. Enemy level 0 = always all of it.</summary>
    public static int For(int exp, int enemyLevel, int heroLevel)
    {
        if (exp <= 0 || enemyLevel <= 0) return Mathf.Max(0, exp);
        int over = Mathf.Max(0, heroLevel - enemyLevel - FreeLevels);
        return Mathf.Max(1, Mathf.RoundToInt(exp * Mathf.Max(Least, 1f - LessPerLevel * over)));
    }
}
