using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab buttons for the inventory window (Bag / Stats / Craft / Bonds / Quests): shows one page at a time.
/// Built by Tools > OpenWorld > Build Inventory UI; tabs[i] opens pages[i].
/// </summary>
public class InventoryTabs : MonoBehaviour
{
    public const int Bag = 0, Stats = 1, Craft = 2, Bonds = 3, Quests = 4;

    public Button[] tabs;
    public GameObject[] pages;
    [Tooltip("Only on Bag and Stats.")]
    public GameObject equipmentPanel;
    public TMP_Text title;
    [Tooltip("Unspent points on the Stats tab: hidden while that tab is open.")]
    public GameObject statsBadge;
    public Sprite activeSprite, inactiveSprite;
    public Color activeText = new Color32(245, 236, 226, 255);
    public Color inactiveText = new Color32(200, 184, 168, 255);

    public int Current { get; private set; }

    void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() =>
            {
                if (index != Current) Sfx.Play(Sound.Click);
                Show(index);
            });
        }
        Show(Bag);
    }

    public void Show(int index)
    {
        Current = index;
        if (equipmentPanel != null) equipmentPanel.SetActive(index == Bag || index == Stats);
        if (statsBadge != null) statsBadge.SetActive(index != Stats);
        if (title != null) title.text = index == Stats ? "CHARACTER" : index == Bonds ? "BONDS" : index == Quests ? "QUESTS" : "INVENTORY";
        // Looked at: the HUD stops asking until the next level.
        if (index == Stats && PlayerStats.Instance != null) PlayerStats.Instance.MarkHintSeen();

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].SetActive(i == index);

            if (i < tabs.Length && tabs[i] != null)
            {
                var label = tabs[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = i == index ? activeText : inactiveText;
                Sprite sprite = i == index ? activeSprite : inactiveSprite;
                if (sprite != null) tabs[i].image.sprite = sprite;
            }
        }
    }
}
