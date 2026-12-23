using UnityEngine;

/// <summary>
/// Damages and knocks back the player while they touch the slime, once per cooldown.
/// </summary>
public class SlimeAttack : MonoBehaviour
{
    public SlimeData data;
    [Tooltip("Speed the player is pushed away at when hit")]
    public float knockbackForce = 7f;
    public bool inArea = false;
    public float cooldown = 0f;
    public Collider2D myCollider;

    const float AttackInterval = 1.5f;

    void Start()
    {
        myCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        // Count down every frame, not only while touching the player.
        if (cooldown > 0f)
            cooldown -= Time.deltaTime;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        inArea = true;

        if (cooldown > 0f) return;

        // A dodged hit (i-frames) doesn't use up the cooldown or knock back.
        Health health = other.GetComponentInParent<Health>();
        // This sits on the slime's attack box: the name to show is the slime's own.
        Health self = GetComponentInParent<Health>();
        if (health == null || !health.TakeDamage(data.attackMelee, myCollider.bounds.center, self != null ? self.name : null))
        {
            if (health != null && health.Dodged) cooldown = AttackInterval; // dodged by luck: this attack is over
            return;
        }
        cooldown = AttackInterval;

        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
        if (movement == null) return;

        // Push the player directly away from the slime.
        Vector2 direction = (Vector2)other.transform.position - (Vector2)myCollider.bounds.center;
        if (direction.sqrMagnitude < 0.0001f)
            direction = -movement.lastDirection;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.down;

        movement.ApplyKnockback(direction.normalized * knockbackForce);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            inArea = false;
    }
}
