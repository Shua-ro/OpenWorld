using UnityEngine;
using UnityEngine.UI;

public class EquipmentManager : MonoBehaviour
{
    public InventoryManager inventoryManager;
    public Transform equipment;
    public HotbarManager hotbarManager;
    // These two lists line up: number 0 is the Helmet slot, 1 is Armour, and so on
    // Order: Helmet, Armour, Greaves, Sword, Shield, Ring, Amulet
    Image[] slotIcons;
    Item[] slotItems;

    void Start()
    {

        int count = equipment.childCount;
        slotIcons = new Image[count];
        slotItems = new Item[count];

        for (int i = 0; i < count; i++)
        {
            Transform slot = equipment.GetChild(i);          // the i-th slot box


            Transform iconTransform = slot.Find("slot_icon");
            if (iconTransform == null)
            {
                Debug.LogError(slot.name + " has no child named 'slot_icon'");
                continue;
            }

            slotIcons[i] = iconTransform.GetComponent<Image>();
            slotIcons[i].enabled = false;

            int index = i;
            slot.GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(index));
        }


    }
    public Weapon weaponDataScript;
    public GlobalDamageCalculator globalDamageCalculator;
    void FixedUpdate()
    {
        if (slotItems[3] != null)
        {
            Item weapon = slotItems[3];
            foreach (var item in hotbarManager.itemDatabase)
            {
                if (item.itemName == weapon.itemName)
                {
                    weaponDataScript = item.prefab.GetComponent<Weapon>();
                    globalDamageCalculator.totalMeleeDamge = weaponDataScript.weapon.meleeAttack;
                    globalDamageCalculator.totalMagicDamge = weaponDataScript.weapon.magicAttack;
                    break;
                }

            }
        }
        else
        {
            globalDamageCalculator.totalMeleeDamge = 0;
            globalDamageCalculator.totalMagicDamge = 0;
        }
    }
    void OnSlotClicked(int index)
    {
        Item inHand = inventoryManager.heldItem;


        if (inHand != null && (int)inHand.equipSlot - 1 != index)
            return;


        Item oldItem = slotItems[index];
        slotItems[index] = inHand;
        inventoryManager.heldItem = oldItem;
        inventoryManager.heldCount = (oldItem != null) ? 1 : 0;
        RefreshSlot(index);
        inventoryManager.RefreshHeld();
    }

    public bool AddEquipment(Item item)
    {
        if (item.equipSlot == EquipSlot.None) return false;

        int index = (int)item.equipSlot - 1;
        if (slotItems[index] != null) return false;
        slotItems[index] = item;
        RefreshSlot(index);
        return true;
    }

    void RefreshSlot(int i)
    {
        bool hasItem = slotItems[i] != null;
        slotIcons[i].sprite = hasItem ? slotItems[i].icon : null;
        slotIcons[i].enabled = hasItem;
    }


}