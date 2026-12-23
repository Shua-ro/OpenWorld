using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// The equipment panel (helmet, armour, greaves, sword, shield, ring, amulet).
/// When the sword slot changes it tells PlayerCombatStats the new damage, once,
/// instead of checking every physics step.
/// </summary>
public class EquipmentManager : MonoBehaviour
{
    [Tooltip("Parent of the slot buttons, in EquipSlot order: Head, Chest, Legs, Weapon, Shield, Ring, Amulet")]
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
        view = new SlotGridView(slots, OnSlotClicked);
        for (int i = 0; i < equipped.Length; i++)
            view.Refresh(i, null, 0);

        if (combatStats == null)
            combatStats = PlayerCombatStats.Instance;
        UpdateWeaponStats();
    }

    public Item GetEquipped(EquipSlot slot) => equipped[SlotIndex(slot)];

    /// <summary>Equip straight into an empty slot. Returns false if the slot is taken or the item can't be equipped.</summary>
    public bool AddEquipment(Item item)
    {
        if (item == null || item.equipSlot == EquipSlot.None) return false;

        int index = SlotIndex(item.equipSlot);
        if (equipped[index] != null) return false;

        SetSlot(index, item);
        return true;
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

        if (hand.Count > 1)
        {
            // Holding a stack: equip one if the slot is free, keep the rest on the cursor.
            if (old != null) return;
            SetSlot(index, hand.Item);
            hand.Set(hand.Item, hand.Count - 1);
            return;
        }

        // Holding one item or nothing: swap with the slot.
        SetSlot(index, hand.Item);
        hand.Set(old, old != null ? 1 : 0);
    }

    void SetSlot(int index, Item item)
    {
        equipped[index] = item;
        view.Refresh(index, item, item != null ? 1 : 0);

        if (index == WeaponSlot)
            UpdateWeaponStats();
    }

    void UpdateWeaponStats()
    {
        if (combatStats == null) return;

        Item weapon = equipped[WeaponSlot];
        combatStats.SetWeapon(weapon != null ? ItemLookup.FindWeaponData(weapon.itemName) : null);
    }
}
