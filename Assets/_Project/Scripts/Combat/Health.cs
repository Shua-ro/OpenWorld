using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Health for anything that can be hurt: the player and every enemy.
/// (This used to be the "Die" script; same component, so nothing needs re-adding.)
///
/// Other scripts don't check health every frame. They listen instead:
///   health.HealthChanged += (current, max) => ...;   // health bar
///   health.Died += h => ...;                          // respawn screen, loot, XP
/// </summary>
public class Health : MonoBehaviour
{
    [Tooltip("Health at full. An enemy's comes from its EnemyData.")]
    [FormerlySerializedAs("health")]
    public float maxHealth = 100f;

    [Tooltip("XP the player gets when this dies. Leave 0 on the player. An enemy's comes from its EnemyData.")]
    public int expWhenKilled;
    /// <summary>The enemy's level: far above it the hero gets less EXP (ExpRules). 0 = always all of it.</summary>
    [System.NonSerialized] public int expLevel;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    /// <summary>True while i-frames are active (e.g. during the player's dash).</summary>
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    float invulnerableUntil;

    /// <summary>Name of whatever landed the killing hit, or null if unknown.</summary>
    public string KillerName { get; private set; }

    /// <summary>(current, max). Raised on damage, heal and reset.</summary>
    public event Action<float, float> HealthChanged;
    /// <summary>(amount, where the hit came from). Raised for every hit that lands. The source is null if unknown.</summary>
    public event Action<float, Vector2?> Damaged;
    /// <summary>Raised once when health reaches 0.</summary>
    public event Action<Health> Died;
    /// <summary>Asked before a killing blow lands: returns the life to keep instead, or 0 to die.</summary>
    public Func<float> LastStand;

    /// <summary>Asked for every hit that would land: returns what is left of the damage, or 0 if it was dodged.</summary>
    public Func<float, Element, float> Defence;
    /// <summary>The last hit was dodged by luck. That attack is used up; one that i-frames ignored may try again.</summary>
    public bool Dodged { get; private set; }

    bool IsPlayer => GetComponent<Player>() != null;

    void Awake()
    {
        if (TryGetComponent(out Enemy enemy) && enemy.data != null) (maxHealth, expWhenKilled, expLevel) = (enemy.data.life, enemy.data.exp, enemy.data.level);
        CurrentHealth = maxHealth;
    }

    /// <summary>Returns false if the hit was ignored (dead, invulnerable, dodged, or no damage).
    /// <paramref name="hitFrom"/> is where the hit came from (e.g. the attacker), used for knockback.
    /// <paramref name="attacker"/> is the attacker's name, shown if this hit kills the player.</summary>
    public bool TakeDamage(float amount, Vector2? hitFrom = null, string attacker = null, Element element = Element.Physical)
    {
        Dodged = false;
        if (IsDead || IsInvulnerable || amount <= 0f) return false;
        if (Defence != null && (amount = Defence(amount, element)) <= 0f) { Dodged = true; return false; }

        float left = CurrentHealth - amount;
        if (left <= 0f && LastStand != null) left = LastStand(); // before the change, so the bar never shows 0
        CurrentHealth = Mathf.Max(0f, left);
        if (CurrentHealth <= 0f) KillerName = attacker;
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
        Damaged?.Invoke(amount, hitFrom);

        if (CurrentHealth <= 0f)
            HandleDeath();
        return true;
    }

    /// <summary>Ignore all damage for this many seconds (i-frames).</summary>
    public void MakeInvulnerable(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>Changes max health. Current health moves by the same amount, never below 1.
    /// <paramref name="keepShare"/>: it keeps the same percentage instead.
    /// <paramref name="keepLife"/>: it stays the same, cut off at the new max, so it can never heal.</summary>
    public void SetMaxHealth(float max, bool keepShare = false, bool keepLife = false)
    {
        float change = max - maxHealth;
        if (Mathf.Approximately(change, 0f)) return;

        float moved = keepLife ? CurrentHealth : keepShare && maxHealth > 0f ? CurrentHealth * (max / maxHealth) : CurrentHealth + change;
        maxHealth = max;
        if (!IsDead) CurrentHealth = Mathf.Clamp(moved, Mathf.Min(1f, max), max);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>A saved game: this much life, whatever it was.</summary>
    public void Restore(float life)
    {
        IsDead = false;
        CurrentHealth = Mathf.Clamp(life, 1f, maxHealth);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>Back to full and alive again (used when the player respawns).</summary>
    public void ResetToFull()
    {
        IsDead = false;
        KillerName = null;
        CurrentHealth = maxHealth;
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    void HandleDeath()
    {
        IsDead = true;

        // Listeners (RespawnManager for the player, Enemy for enemies) react here.
        Died?.Invoke(this);

        if (IsPlayer)
            return; // the player is never destroyed; RespawnManager brings them back

        if (expWhenKilled > 0 && Player.Instance != null)
        {
            var hero = Player.Instance.Experience;
            hero.AddExperience(ExpRules.For(expWhenKilled, expLevel, hero.currentLevel));
        }

        Destroy(gameObject);
    }
}
