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
        if (health != null)
            health.TakeDamage(PlayerCombatStats.Instance.TotalDamage, (Vector2)transform.root.position);
    }
}
