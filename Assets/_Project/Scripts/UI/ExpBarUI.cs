using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The XP bar and level number. Redraws only when XP changes.</summary>
public class ExpBarUI : MonoBehaviour
{
    public Image expFill;
    public TMP_Text levelText;

    Experience playerExperience;

    void Start()
    {
        if (Player.Instance == null) return;

        playerExperience = Player.Instance.Experience;
        playerExperience.Changed += Redraw;
        Redraw();
    }

    void OnDestroy()
    {
        if (playerExperience != null)
            playerExperience.Changed -= Redraw;
    }

    void Redraw()
    {
        expFill.fillAmount = playerExperience.requiredExp > 0f
            ? playerExperience.currentExp / playerExperience.requiredExp
            : 0f;
        levelText.text = playerExperience.currentLevel.ToString();
    }
}
