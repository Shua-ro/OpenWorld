using TMPro;
using UnityEngine;

/// <summary>Shows how much money he has, as coins: in the bag and in the trade window.</summary>
public class MoneyLabel : MonoBehaviour
{
    public TMP_Text text;

    void OnEnable() { Money.Changed += Draw; Draw(); }
    void OnDisable() => Money.Changed -= Draw;
    void Draw() => text.text = Money.Coins(Money.Amount);
}
