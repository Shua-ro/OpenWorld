using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The crooked lamp in Ashford's square, with a switch of its own. <see cref="Town"/> still turns it on in the evening and off by day
/// with all the other lamps; <see cref="Working"/> = false keeps it dark whatever the time.
/// It goes out for good in part 5b of the story (<see cref="EldaShopScene.LampIsOut"/>).
/// </summary>
public class CrookedLamp : MonoBehaviour
{
    public Light2D glow;
    public SpriteRenderer glass;

    void Awake() => Working = !EldaShopScene.LampIsOut;

    public bool Working
    {
        get => glow.enabled;
        set => glow.enabled = glass.enabled = value; // the town only touches brightness and whether the objects are there
    }
}
