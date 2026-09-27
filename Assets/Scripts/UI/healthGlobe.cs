using UnityEngine;
using UnityEngine.UI;

public class healthGlobe : MonoBehaviour
{
    public Image globeFill; // ADDED BACK - this was missing
    private float currentHealth;
    private float maxHealth;

    void Start()
    {
        maxHealth = Player.Instance.GetComponent<Die>().health;
    }

    void FixedUpdate()
    {
        currentHealth = Player.Instance.GetComponent<Die>().health;
        globeFill.fillAmount = currentHealth / maxHealth;
    }
}