using System;
using UnityEngine;

/// <summary>
/// Player XP and level. The XP bar listens to Changed instead of polling. How much a level needs: <see cref="ExpRules"/>.
/// </summary>
public class Experience : MonoBehaviour
{
    public float currentExp;
    public int currentLevel = 1;
    public float requiredExp;

    /// <summary>Raised whenever XP or level changes.</summary>
    public event Action Changed;
    /// <summary>Raised once per XP gain that levels up, with the new level (the golden burst listens).</summary>
    public event Action<int> LeveledUp;

    void Awake()
    {
        requiredExp = ExpRules.Needed(currentLevel);
    }

    public void AddExperience(int amount)
    {
        currentExp += amount;
        int before = currentLevel;

        // Level up as many times as the XP allows; leftover XP carries over.
        while (currentExp >= requiredExp)
        {
            currentExp -= requiredExp;
            currentLevel++;
            requiredExp = ExpRules.Needed(currentLevel);
        }

        Changed?.Invoke();
        if (currentLevel > before) LeveledUp?.Invoke(currentLevel);
    }

    /// <summary>A saved game: no level up, no golden burst.</summary>
    public void Restore(int level, float exp)
    {
        currentLevel = Mathf.Max(1, level);
        requiredExp = ExpRules.Needed(currentLevel);
        currentExp = Mathf.Clamp(exp, 0f, requiredExp - 1f); // less, if levels got cheaper since
        Changed?.Invoke();
    }

    [ContextMenu("Test: Level Up")]
    void TestLevelUp() { if (Application.isPlaying) AddExperience(Mathf.CeilToInt(requiredExp - currentExp)); }
}
