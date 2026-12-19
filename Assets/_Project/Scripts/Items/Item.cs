using UnityEngine;
[System.Serializable]
public class Item
{
    public string itemName;
    public Sprite icon;
    public string itemType;
    public GameObject worldPrefab;
    public EquipSlot equipSlot;
}
public enum EquipSlot { None, Head, Chest, Legs, Weapon, Shield, Ring, Amulet }