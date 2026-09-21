using UnityEngine;

public class GlobalDamageCalculator : MonoBehaviour
{
    public int totalDamge;
    public int totalMeleeDamge;
    public int totalMagicDamge;
    void FixedUpdate()
    {
        totalDamge = totalMeleeDamge + totalMagicDamge;
    }
}
