using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class HotbarManager : MonoBehaviour
{
    public Image[] slotIcons;
    public Item[] slotItems;
    public int defaultSlotSelected = 0;
    public void AddItem(Item item)
    {
        for (int i = 0; i < slotIcons.Length; i++)
        {
            if (slotIcons[i].sprite == null)
            {
                slotItems[i].itemName = item.itemName;
                slotItems[i].icon = item.icon;
                slotIcons[i].sprite = slotItems[i].icon;
                slotIcons[i].color = new Color(1f, 1f, 1f, 1f);

                break;
            }
        }

    }

    public Image[] slotItemHighlight;
    private int currentSelected;
    public void RemoveItem(int selected)
    {
        slotIcons[selected].sprite = null;
        slotIcons[selected].color = new Color(1f, 1f, 1f, 0f);
    }
    public void selectedSlot(int select)
    {
        for (int i = 0; i < slotItemHighlight.Length; i++)
        {
            Color c = slotItemHighlight[i].color;
            slotItemHighlight[i].color = new Color(c.r, c.b, c.b, 0f);
        }
        Color selected = slotItemHighlight[select].color;
        slotItemHighlight[select].color = new Color(selected.r, selected.g, selected.b, 1f);
        currentSelected = select;
    }
    void Update()
    {
        if (Keyboard.current.digit1Key.isPressed) selectedSlot(0);
        if (Keyboard.current.digit2Key.isPressed) selectedSlot(1);
        if (Keyboard.current.digit3Key.isPressed) selectedSlot(2);
        if (Keyboard.current.digit4Key.isPressed) selectedSlot(3);
        if (Keyboard.current.digit5Key.isPressed) selectedSlot(4);

        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            Debug.Log("Was Clicked");
            RemoveItem(currentSelected);
        }
    }


}
