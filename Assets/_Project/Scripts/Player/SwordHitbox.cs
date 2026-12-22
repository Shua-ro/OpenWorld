using UnityEngine;

/// <summary>
/// The sword's hit area. Turned on/off by the swing animation
/// (PlayerMovement.enableHitbox / disableHitbox) and damages enemies it touches.
/// </summary>
public class SwordHitbox : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;
        if (PlayerCombatStats.Instance == null) return;

        Health health = other.GetComponentInParent<Health>();
        if (health == null) return;

        int weapon = PlayerCombatStats.Instance.TotalDamage;
        PlayerStats stats = PlayerStats.Instance;
        bool crit = false;
        float damage = stats != null ? stats.RollHit(weapon, out crit) : weapon;
        if (health.TakeDamage(damage, (Vector2)transform.root.position) && crit)
            stats.CritFeedback(health);
    }
}
