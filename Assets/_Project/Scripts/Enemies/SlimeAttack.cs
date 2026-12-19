using UnityEngine;

public class SlimeAttack : MonoBehaviour
{
    public Player player;
    public PlayerMovement pm;
    public slime_data data;
    [Tooltip("Speed the player is pushed away at when hit")]
    public float knockbackForce = 7f;
    public bool inArea = false;
    public float cooldown = 0f;
    private float interval = 1.5f;
    public Collider2D myCollider;

    void Start()
    {
        myCollider = GetComponent<Collider2D>();
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.GetComponent<Player>();
                pm = playerObj.GetComponent<PlayerMovement>();
            }
        }
    }

    void Update()
    {
        // Count down every frame, not only while touching the player
        // (OnTriggerStay2D runs once per overlapping collider, which sped it up).
        if (cooldown > 0f)
            cooldown -= Time.deltaTime;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        inArea = true;

        if (cooldown > 0f)
            return;

        cooldown = interval;

        // Damage once (TakeDamage already lowers health and handles death).
        Die die = other.GetComponentInParent<Die>();
        if (die != null)
            die.TakeDamage(data.attackMelee);

        // Push the player directly away from the slime.
        Vector2 knockbackDirection = (Vector2)other.transform.position - (Vector2)myCollider.bounds.center;
        if (knockbackDirection.sqrMagnitude < 0.0001f)
            knockbackDirection = pm != null ? -pm.lastDirection : Vector2.down;

        if (pm != null)
            pm.ApplyKnockback(knockbackDirection.normalized * knockbackForce);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            inArea = false;
        }
    }
}
