using UnityEngine;
using UnityEngine.UI;

public class healthGlobe : MonoBehaviour
{
    public Image globeFill; // ADDED BACK - this was missing
    private float currentHealth;
    private float maxHealth;

    void Start()
    {
        maxHealth = Player.Instance.health; // CHANGED - was player.health
    }

    void FixedUpdate()
    {
        currentHealth = Player.Instance.health; // CHANGED - was player.health
        globeFill.fillAmount = currentHealth / maxHealth;
    }
}