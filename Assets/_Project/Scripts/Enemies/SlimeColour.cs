using UnityEngine;

/// <summary>On a slime that isn't blue: the colours it bursts in. Its pictures are on the prefab itself.</summary>
public class SlimeColour : MonoBehaviour
{
    public Color32[] splash;
    [Tooltip("All three go before the data file's: the colours share it.")]
    public Element touchElement, resists, weakTo;
}
