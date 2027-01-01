using UnityEngine;

/// <summary>
/// Damages and knocks back the player while they touch this attack box, once per cooldown. The numbers are in its EnemyData.
/// A slime doesn't push him: it bounces off him, and the screen jolts.
/// </summary>
public class EnemyTouch : MonoBehaviour
{
    public bool inArea = false;
    public float cooldown = 0f;
    public Collider2D myCollider;

    Enemy enemy;

    void Awake() => enemy = GetComponentInParent<Enemy>(true);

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
        // The name to show is the enemy's own, not this box's.
        if (health == null || !health.TakeDamage(enemy.TouchDamage, myCollider.bounds.center, enemy.name, enemy.TouchElement))
        {
            if (health != null && health.Dodged) cooldown = enemy.data.touchEvery; // dodged by luck: this attack is over
            return;
        }
        cooldown = enemy.data.touchEvery;

        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
        if (movement == null) return;

        // Push the player directly away from it.
        Vector2 direction = (Vector2)other.transform.position - (Vector2)myCollider.bounds.center;
        if (direction.sqrMagnitude < 0.0001f)
            direction = -movement.lastDirection;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.down;

        if (enemy.TryGetComponent(out SlimeLife _) && enemy.TryGetComponent(out HitFeedback body))
        {
            body.Recoil(other.transform.position);
            CameraFollow.Nudge(direction.normalized);
            return;
        }
        movement.ApplyKnockback(direction.normalized * enemy.data.knockback);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            inArea = false;
    }
}
