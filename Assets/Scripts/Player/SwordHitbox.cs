using UnityEngine;

public class SwordHitbox : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public slime_movement slime;

    public Player player;
    void Start()
    {
        player = GetComponentInParent<Player>();
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("something got hit typeshi");
        if (other.tag == "Enemy")
        {
            Debug.Log("Hit object name: " + other.gameObject.name);
            slime = other.GetComponent<slime_movement>();
            Die die = other.GetComponent<Die>();
            die.TakeDamage(player.meleeAttack);
            slime.data.health = slime.data.health - player.meleeAttack;
        }
    }
    // Update is called once per frame
    void Update()
    {

    }
}
