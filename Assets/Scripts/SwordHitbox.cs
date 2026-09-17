using UnityEngine;

public class SwordHitbox : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public slime_movement slime;
    void Start()
    {

    }
    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("something got hit typeshi");
        if (other.tag == "Enemy")
        {
            slime = other.GetComponent<slime_movement>();
            slime.data.health = slime.data.health - slime.data.attackMelee;
        }
    }
    // Update is called once per frame
    void Update()
    {

    }
}
