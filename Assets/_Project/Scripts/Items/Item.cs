using UnityEngine;
[System.Serializable]
public class Item
{
    public string itemName;
    public Sprite icon;
    public string itemType;
    public GameObject worldPrefab;
    public EquipSlot equipSlot;
    [Tooltip("Life given back when drunk (Q). 0 = not a potion.")]
    public float heals;
}
public enum EquipSlot { None, Head, Chest, Legs, Weapon, Shield, Ring, Amulet }