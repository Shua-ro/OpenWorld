using System;
using Unity.AppUI.UI;
using UnityEngine;

public class SlimeAttack : MonoBehaviour
{
    public Player player;
    public PlayerMovement pm;
    public slime_data data;
    [NonSerialized]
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

    void OnTriggerStay2D(Collider2D other)
    {
        cooldown -= Time.deltaTime;

        if (other.CompareTag("Player") && cooldown <= 0)
        {
            Die die = other.GetComponent<Die>();
            die.TakeDamage(data.attackMelee);
            player.GetComponent<Die>().health -= data.attackMelee;
            cooldown = interval;
            inArea = true;
            //TODO Fix this later I give up
            Rigidbody2D playerRB = other.GetComponent<Rigidbody2D>();
            Vector2 knockbackDirection = ((Vector2)other.transform.position - (Vector2)myCollider.bounds.center).normalized;
            playerRB.AddForce(knockbackDirection * knockbackForce, ForceMode2D.Impulse);
            pm.ApplyKnockback();
        }
    }
    void OnTriggerExit2D(Collider2D other)
    {

        if (other.CompareTag("Player"))
        {
            inArea = false;
        }
    }


}