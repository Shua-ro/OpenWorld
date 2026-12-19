using UnityEngine;

/// <summary>Weapon stats, edited on the Weapon component of each sword prefab.</summary>
[System.Serializable]
public class WeaponData
{
    public string weaponClass;
    public int meleeAttack;
    public int magicAttack;
    public float attackRange;
    [Tooltip("Slash effect frames shown when swinging this weapon (e.g. a colour per sword level)")]
    public Sprite[] slashFrames;
}
