using UnityEngine;

public class GlobalDamageCalculator : MonoBehaviour
{
    public static GlobalDamageCalculator Instance; // NEW

    public int totalDamge;
    public int totalMeleeDamge;
    public int totalMagicDamge;

    void Awake() // NEW
    {
        Instance = this;
    }

    void FixedUpdate()
    {
        totalDamge = totalMeleeDamge + totalMagicDamge;
    }
}