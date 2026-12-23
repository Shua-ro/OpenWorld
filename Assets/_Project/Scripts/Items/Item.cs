using UnityEngine;
[System.Serializable]
public class Item
{
    [Tooltip("Also what save files store: don't rename it, change Display Name instead.")]
    public string itemName;
    [Tooltip("What the player reads. Empty = Item Name.")]
    public string displayName;
    public Sprite icon;
    [Tooltip("Optional: the icon moves through these in the slots.")]
    public Sprite[] iconFrames;
    public string itemType;
    public GameObject worldPrefab;
    public EquipSlot equipSlot;
    [Tooltip("Life given back when drunk (Q). 0 = not a potion.")]
    public float heals;

    public string Label => string.IsNullOrEmpty(displayName) ? itemName : displayName;
}
public enum EquipSlot { None, Head, Chest, Legs, Weapon, Shield, Ring, Amulet }