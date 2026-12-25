using TMPro;
using UnityEngine;

/// <summary>The equipment panel of the inventory window: the "LEVEL 2   0/1500" line, and his title at the top once he has one.</summary>
public class InventoryStatsView : MonoBehaviour
{
    public TMP_Text text;
    [Tooltip("Says EQUIPMENT until he has a title.")] public TMP_Text heading;

    Experience experience;
    Titles.Title shown;

    // The player lives in another scene, which may load after this one.
    void Update()
    {
        var title = Titles.Shown;
        if (heading != null && title != shown) { shown = title; heading.text = title != null ? title.name : "EQUIPMENT"; }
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
