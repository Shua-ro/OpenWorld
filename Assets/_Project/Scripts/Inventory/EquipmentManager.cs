using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// The equipment panel (helmet, armour, greaves, sword, shield, ring, amulet, cape).
/// When a slot changes it tells PlayerCombatStats the weapon and PlayerStats what
/// all lines add up to, once, instead of checking every physics step.
/// </summary>
public class EquipmentManager : MonoBehaviour
{
    [Tooltip("Parent of the slot buttons, in EquipSlot order: Head, Chest, Legs, Weapon, Shield, Ring, Amulet, Cape")]
    public Transform equipment;
    public InventoryManager inventoryManager;
    public HotbarManager hotbarManager;
    [FormerlySerializedAs("globalDamageCalculator")]
    public PlayerCombatStats combatStats;

    Item[] equipped;
    SlotGridView view;

    static int SlotIndex(EquipSlot slot) => (int)slot - 1;
    static readonly int WeaponSlot = SlotIndex(EquipSlot.Weapon);

    void Start()
    {
        var slots = SlotGridView.ChildrenOf(equipment);
        equipped = new Item[slots.Count];
        view = new SlotGridView(slots, OnSlotClicked, hand: inventoryManager.Hand);
        for (int i = 0; i < equipped.Length; i++)
            view.Refresh(i, null, 0);

        if (combatStats == null)
            combatStats = PlayerCombatStats.Instance;
        UpdateStats();
    }

    public Item GetEquipped(EquipSlot slot) => equipped[SlotIndex(slot)];

    /// <summary>What all worn lines would add up to with this item in its slot.</summary>
    public GearBonus BonusWith(Item item)
    {
        var worn = (Item[])equipped.Clone();
        worn[SlotIndex(item.equipSlot)] = item;
        return GearBonus.Of(worn);
    }

    /// <summary>Equip straight into an empty slot. Returns false if the slot is taken or the item can't be equipped.</summary>
    public bool AddEquipment(Item item)
    {
        if (item == null || item.equipSlot == EquipSlot.None) return false;

        int index = SlotIndex(item.equipSlot);
        if (equipped[index] != null) return false;

        SetSlot(index, item);
        return true;
    }

    /// <summary>Crafting: changes what is worn in this slot, null = nothing. Stats follow at once; it never heals.</summary>
    public void Replace(EquipSlot slot, Item item)
    {
        if (item != null && item.equipSlot != slot) { Debug.LogError($"[Equipment] '{item.itemName}' doesn't go in the {slot} slot.", this); return; }
        SetSlot(SlotIndex(slot), item);
    }

    void OnSlotClicked(int index)
    {
        HeldItem hand = inventoryManager.Hand;

        // Only items made for this slot can go in it.
        if (!hand.IsEmpty && SlotIndex(hand.Item.equipSlot) != index)
        {
            Sfx.Play(Sound.Refused);
            return;
        }

        Item old = equipped[index];

        // Swap with the slot. Gear doesn't stack: the hand holds one item or nothing.
        SetSlot(index, hand.Item);
        hand.Set(old, old != null ? 1 : 0);
    }

    void SetSlot(int index, Item item)
    {
        equipped[index] = item;
        view.Refresh(index, item, item != null ? 1 : 0);
        UpdateStats();
    }

    void UpdateStats()
    {
        if (combatStats != null)
        {
            Item weapon = equipped[WeaponSlot];
            combatStats.SetWeapon(weapon != null ? ItemLookup.FindWeaponData(weapon.itemName) : null);
        }
        if (PlayerStats.Instance != null) PlayerStats.Instance.SetGear(GearBonus.Of(equipped));
    }
}
