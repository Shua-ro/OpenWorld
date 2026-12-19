using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The player's health display (bar or globe fill, plus optional "80 / 100" text).
/// Redraws only when the player's health changes.
/// (This used to be "healthGlobe".)
/// </summary>
public class HealthGlobeUI : MonoBehaviour
{
    [Tooltip("Filled image: the HP bar (or the old globe).")]
    public Image globeFill;
    [Tooltip("Optional \"80 / 100\" text.")]
    public TMPro.TMP_Text valueText;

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
        if (valueText != null) valueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }
}
