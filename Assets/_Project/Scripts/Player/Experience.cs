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

    void Awake()
    {
        requiredExp = RequiredExpFor(currentLevel);
    }

    public void AddExperience(int amount)
    {
        currentExp += amount;

        // Level up as many times as the XP allows; leftover XP carries over.
        while (currentExp >= requiredExp)
        {
            currentExp -= requiredExp;
            currentLevel++;
            requiredExp = RequiredExpFor(currentLevel);
        }

        Changed?.Invoke();
    }

    static float RequiredExpFor(int level) => 500f * (level * 1.5f);
}
