using UnityEngine;

public class SwordHitbox : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public slime_movement slime;

    public HotbarManager hotbar;
    private int weaponSelected;
    public GlobalDamageCalculator globalDamageCalculator;
    void Start()
    {

    }
    void OnTriggerEnter2D(Collider2D other)
    {

        if (other.tag == "Enemy")
        {

            weaponSelected = globalDamageCalculator.totalDamge;
            slime = other.GetComponent<slime_movement>();
            Die die = other.GetComponent<Die>();
            die.TakeDamage(weaponSelected);

            slime.data.health = slime.data.health - weaponSelected;
        }
    }
    // Update is called once per frame
    void Update()
    {

    }
}
