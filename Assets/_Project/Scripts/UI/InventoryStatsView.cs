using TMPro;
using UnityEngine;

/// <summary>The "ATK 10   LV 3" line under the equipment in the inventory window.</summary>
public class InventoryStatsView : MonoBehaviour
{
    public TMP_Text text;

    void Update()
    {
        if (text == null) return;

        int attack = PlayerCombatStats.Instance != null ? PlayerCombatStats.Instance.TotalDamage : 0;
        int level = Player.Instance != null && Player.Instance.Experience != null ? Player.Instance.Experience.currentLevel : 1;
        string line = $"ATK {attack}     LV {level}";
        if (text.text != line) text.text = line;
    }
}
