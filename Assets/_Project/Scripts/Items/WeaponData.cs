using UnityEngine;

/// <summary>Weapon stats, edited on the Weapon component of each sword prefab.</summary>
[System.Serializable]
public class WeaponData
{
    public string weaponClass;
    public int meleeAttack;
    public int magicAttack;
    public float attackRange;
    [Tooltip("Colour of this weapon's slash effect. Leave fully transparent to use the default.")]
    public Color slashColor;

    public int Total => meleeAttack + magicAttack;
}
