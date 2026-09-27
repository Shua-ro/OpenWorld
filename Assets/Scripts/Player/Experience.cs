

using UnityEngine;
using TMPro;
public class Experience : MonoBehaviour
{
    public float currentExp;
    public int currentLevel = 1;
    public float requiredExp;

    void Start()
    {
        levelUp();
    }
    public void addExperience(int amount)
    {
        currentExp += amount;
        levelUp();
    }
    public void levelUp()
    {
        requiredExp = 500 * ((float)currentLevel * 1.5f);
        if (currentExp >= requiredExp)
        {
            currentLevel++;
            currentExp = 0;
        }


    }
}
