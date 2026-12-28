using UnityEngine;

/// <summary>
/// The table before the bakery in Ashford: eight loaves for the eight in the gate. Once part 11 is over the tray is empty ("Nine Days Late": only seen, no words).
/// It changes only when he comes into the town. Placed by Tools > OpenWorld > Ashford > Build Nine Days Late.
/// </summary>
public class BreadTable : MonoBehaviour
{
    public SpriteRenderer body;
    public Sprite empty;

    void Awake() { if (Story.IsDone("Ashford_After")) body.sprite = empty; }
}
