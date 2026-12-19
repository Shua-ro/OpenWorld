using UnityEngine;

/// <summary>
/// Moves the slime toward the player while the player is inside its Aggro zone,
/// and stops while it is close enough to attack. (This used to be "slime_movement".)
/// </summary>
public class SlimeMovement : MonoBehaviour
{
    public Transform playerTransform;
    public SlimeData data;
    public SlimeAttack attack;

    float moveSpeed = 1f;
    Animator anim;
    Aggro aggro;
    Rigidbody2D rb;

    void Start()
    {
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
        rb.MovePosition(rb.position + direction * moveSpeed * Time.fixedDeltaTime);

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            anim.SetFloat("x", direction.x);
            anim.SetFloat("y", direction.y);
        }
    }
}
