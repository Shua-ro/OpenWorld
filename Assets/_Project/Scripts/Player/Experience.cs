using System;
using UnityEngine;

/// <summary>
/// Player XP and level. The XP bar listens to Changed instead of polling.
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
        requiredExp = RequiredExpFor(currentLevel);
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
            requiredExp = RequiredExpFor(currentLevel);
        }

        Changed?.Invoke();
        if (currentLevel > before) LeveledUp?.Invoke(currentLevel);
    }

    [ContextMenu("Test: Level Up")]
    void TestLevelUp() { if (Application.isPlaying) AddExperience(Mathf.CeilToInt(requiredExp - currentExp)); }

    static float RequiredExpFor(int level) => 500f * (level * 1.5f);
}
