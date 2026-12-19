using System;
using UnityEngine;

/// <summary>
/// The player's current attack damage, set by whatever weapon is equipped.
/// (This used to be "GlobalDamageCalculator"; same component in the UI scene.)
///
/// EquipmentManager calls SetWeapon / ClearWeapon when the weapon slot changes,
/// and the sword hitbox reads TotalDamage when it hits something.
/// </summary>
public class PlayerCombatStats : MonoBehaviour
{
    public static PlayerCombatStats Instance { get; private set; }

    [SerializeField] int meleeDamage;
    [SerializeField] int magicDamage;

    public int MeleeDamage => meleeDamage;
    public int MagicDamage => magicDamage;
    public int TotalDamage => meleeDamage + magicDamage;
    public bool HasWeapon => TotalDamage > 0;
    /// <summary>The equipped weapon's data, or null.</summary>
    public WeaponData CurrentWeapon { get; private set; }

    /// <summary>Raised whenever the equipped weapon changes.</summary>
    public event Action StatsChanged;

    void Awake()
    {
        Instance = this;
    }

    public void SetWeapon(WeaponData weapon)
    {
        if (weapon == null)
        {
            ClearWeapon();
            return;
        }
        CurrentWeapon = weapon;
        meleeDamage = weapon.meleeAttack;
        magicDamage = weapon.magicAttack;
        StatsChanged?.Invoke();
    }

    public void ClearWeapon()
    {
        CurrentWeapon = null;
        meleeDamage = 0;
        magicDamage = 0;
        StatsChanged?.Invoke();
    }
}
