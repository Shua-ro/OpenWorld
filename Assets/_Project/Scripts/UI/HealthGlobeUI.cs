using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The red health globe. Redraws only when the player's health changes.
/// (This used to be "healthGlobe".)
/// </summary>
public class HealthGlobeUI : MonoBehaviour
{
    public Image globeFill;

    Health playerHealth;

    void Start()
    {
        if (Player.Instance == null) return;

        playerHealth = Player.Instance.Health;
        playerHealth.HealthChanged += Redraw;
        Redraw(playerHealth.CurrentHealth, playerHealth.maxHealth);
    }

    void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.HealthChanged -= Redraw;
    }

    void Redraw(float current, float max)
    {
        globeFill.fillAmount = max > 0f ? current / max : 0f;
    }
}
