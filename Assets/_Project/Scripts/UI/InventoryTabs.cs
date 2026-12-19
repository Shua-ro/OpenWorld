using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab buttons for the inventory window (Bag / Craft): shows one page at a time.
/// Built by Tools > OpenWorld > Build Inventory UI; tabs[i] opens pages[i].
/// </summary>
public class InventoryTabs : MonoBehaviour
{
    public Button[] tabs;
    public GameObject[] pages;
    public Color activeText = new Color32(245, 236, 226, 255);
    public Color inactiveText = new Color32(150, 128, 110, 255);

    int current;

    void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => Show(index));
        }
        Show(0);
    }

    public void Show(int index)
    {
        current = index;
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].SetActive(i == index);

            if (i < tabs.Length && tabs[i] != null)
            {
                var label = tabs[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = i == index ? activeText : inactiveText;
                tabs[i].image.color = i == index ? Color.white : new Color(1f, 1f, 1f, 0.75f);
            }
        }
    }
}
