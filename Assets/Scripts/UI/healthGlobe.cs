
using UnityEngine;
using UnityEngine.UI;
public class healthGlobe : MonoBehaviour
{
    public Player player;
    public Image globeFill;
    private float currentHealth;
    private float maxHealth;
    void Start()
    {


        maxHealth = player.health;
    }
    void FixedUpdate()
    {
        currentHealth = player.health;
        globeFill.fillAmount = currentHealth / maxHealth;
    }
}
