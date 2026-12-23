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
    [Tooltip("Every so many hits that land, one bursts in slime. 0 = never.")]
    public int burstEvery;
    [Tooltip("That hit's damage: 2 = double.")]
    public float burstDamage = 2f;
    [Tooltip("The sword in the hero's hand, one per body cell. Empty: the plain sword.")]
    public Sprite[] handSprites;

    public int Total => meleeAttack + magicAttack;
}
