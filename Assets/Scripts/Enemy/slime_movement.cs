using UnityEngine;

public class slime_movement : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform playerTransform;
    private float moveSpeed = 1f;
    private Animator anim;



    void Start()
    {
        anim = GetComponent<Animator>();
        Collider2D attackHitBox = GetComponentInChildren<Collider2D>();
        player = playerTransform.gameObject.GetComponent<Player>();
        Debug.Log(player);
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        //cooldown attack logic
        if (inArea != true)
        {

            transform.position = Vector3.MoveTowards(
            transform.position,
            playerTransform.position,
            moveSpeed * Time.deltaTime
        );
        }


        Vector3 direction = (playerTransform.position - transform.position).normalized;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            anim.SetFloat("x", direction.x);
            anim.SetFloat("y", direction.y);
        }
    }

    public Enemy enemy;
    public slime_data data;
    private Player player;
    private bool inArea = false;
    private float cooldown = 0;
    private float interval = 2.5f;
    void OnTriggerStay2D(Collider2D other)
    {

        cooldown -= Time.deltaTime;

        if (other.tag == "Player" & cooldown <= 0)
        {
            Debug.Log("attack");
            player.health = player.health - data.attackMelee;
            cooldown = interval;
            inArea = true;
        }

    }
    void OnTriggerExit2D(Collider2D other)
    {
        inArea = false;
    }
}
