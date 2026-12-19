using Unity.VisualScripting;
using UnityEngine;

public class slime_movement : MonoBehaviour
{
    public Transform playerTransform;
    private float moveSpeed = 1f;
    private Animator anim;
    private Aggro ag;
    private Rigidbody2D rb;
    public slime_data data;
    public SlimeAttack attack;

    void Start()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        ag = GetComponentInChildren<Aggro>();

        if (playerTransform == null)
        {
            playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
        }
    }

    void FixedUpdate()
    {
        if (ag.inAggroZone && !attack.inArea)
        {
            Vector2 direction = (playerTransform.position - transform.position).normalized;
            rb.MovePosition(rb.position + direction * moveSpeed * Time.deltaTime);

            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            {
                anim.SetFloat("x", direction.x);
                anim.SetFloat("y", direction.y);
            }
        }
    }
}