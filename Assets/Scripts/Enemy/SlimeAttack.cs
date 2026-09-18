using Unity.AppUI.UI;
using UnityEngine;

public class SlimeAttack : MonoBehaviour
{
    public Player player;
    public PlayerMovement pm;
    public slime_data data;
    public float knockbackForce = 10f;
    public bool inArea = false;
    private float cooldown = 0f;
    private float interval = 1.5f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            inArea = true;
    }
    //! fix this bug where u push the slime then leave the aggro zone, it launches it self towards that Direction
    void OnTriggerStay2D(Collider2D other)
    {
        cooldown -= Time.deltaTime;

        if (other.CompareTag("Player") && cooldown <= 0)
        {
            player.health -= data.attackMelee;
            cooldown = interval;

            //TODO Fix this later I give up
            /* Rigidbody2D playerRB = other.GetComponent<Rigidbody2D>();
            Vector2 knockbackDirection = (other.transform.position - transform.position).normalized;
            playerRB.AddForce(knockbackDirection * knockbackForce, ForceMode2D.Impulse);
            pm.ApplyKnockback(); */
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            inArea = false;
    }
}