using TMPro;
using UnityEngine;

/// <summary>Shows how much gold he has, beside a small coin: in the bag and in Elda's trade window.</summary>
public class GoldLabel : MonoBehaviour
{
    public TMP_Text text;

    void OnEnable() { Gold.Changed += Draw; Draw(); }
    void OnDisable() => Gold.Changed -= Draw;
    void Draw() => text.text = Gold.Words(Gold.Amount);
}
