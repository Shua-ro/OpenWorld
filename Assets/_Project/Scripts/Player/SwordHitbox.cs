using UnityEngine;

public class SwordHitbox : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created


    private int weaponSelected;

    void Start()
    {

    }
    void OnTriggerEnter2D(Collider2D other)
    {

        if (other.tag == "Enemy")
        {

            weaponSelected = GlobalDamageCalculator.Instance.totalDamge;
            Die die = other.GetComponent<Die>();
            die.TakeDamage(weaponSelected);
        }
    }
    // Update is called once per frame
    void Update()
    {

    }
}
