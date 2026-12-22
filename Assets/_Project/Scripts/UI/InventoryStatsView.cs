using TMPro;
using UnityEngine;

/// <summary>The "LEVEL 2   0/1500" line under the equipment in the inventory window.</summary>
public class InventoryStatsView : MonoBehaviour
{
    public TMP_Text text;

    Experience experience;

    // The player lives in another scene, which may load after this one.
    void Update()
    {
        if (experience != null || Player.Instance == null || Player.Instance.Experience == null) return;
        experience = Player.Instance.Experience;
        experience.Changed += Redraw;
        Redraw();
    }

    void OnDestroy()
    {
        if (experience != null) experience.Changed -= Redraw;
    }

    void Redraw()
    {
        if (text != null)
            text.text = $"LEVEL {experience.currentLevel}   {Mathf.FloorToInt(experience.currentExp)}/{Mathf.CeilToInt(experience.requiredExp)}";
    }
}
