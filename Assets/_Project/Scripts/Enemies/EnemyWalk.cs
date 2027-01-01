using UnityEngine;

/// <summary>
/// Walks toward the player while the player is inside its Aggro zone,
/// and stops while it is close enough to touch him. How fast is in its EnemyData.
/// </summary>
public class EnemyWalk : MonoBehaviour
{
    public Transform playerTransform;
    public EnemyTouch attack;

    Enemy enemy;
    Animator anim;
    Aggro aggro;
    Rigidbody2D rb;

    void Start()
    {
        enemy = GetComponent<Enemy>();
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        aggro = GetComponentInChildren<Aggro>();

        if (playerTransform == null && Player.Instance != null)
            playerTransform = Player.Instance.transform;
    }

    void FixedUpdate()
    {
        if (playerTransform == null || aggro == null) return;
        if (!aggro.inAggroZone || attack.inArea) return;

        Vector2 direction = (playerTransform.position - transform.position).normalized;
        rb.MovePosition(rb.position + direction * enemy.WalkSpeed * Time.fixedDeltaTime);

        if (anim != null) anim.speed = enemy.Twist == Elites.Twist.Fast ? 1.5f : 1f;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            anim.SetFloat("x", direction.x);
            anim.SetFloat("y", direction.y);
        }
    }
}
