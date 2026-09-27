using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class ExpBarUI : MonoBehaviour
{
    public Image expFill;
    public TMP_Text levelText;
    private Experience playerExperience;

    void Start()
    {
        playerExperience = Player.Instance.GetComponent<Experience>();
    }

    void Update()
    {
        expFill.fillAmount = playerExperience.currentExp / playerExperience.requiredExp;
        levelText.text = playerExperience.currentLevel.ToString();
    }
}