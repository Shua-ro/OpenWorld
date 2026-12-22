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
        if (PlayerSkills.Instance != null) PlayerSkills.Instance.SwingHit(other.GetComponentInParent<Health>());
    }
}
