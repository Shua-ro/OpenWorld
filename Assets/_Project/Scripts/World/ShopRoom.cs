using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The inside of Elda's shop: as light or dark as the town outside, its door, and the things on the counter.
/// The light is not made of lamps but of pictures of light (Light_*.png), taken from the approved room by day and in the evening
/// (Tools/Redesign/Elda_Shop/light.py); the lamp on the counter has its own, so it can flicker.
/// Built by Tools > OpenWorld > Ashford > Build Elda Shop.
/// </summary>
public class ShopRoom : MonoBehaviour
{
    public Light2D day, evening, dayLamp, eveningLamp;
    [Header("The night (night.py): the evening without its lamps, and each lamp in the order she puts them out")]
    public Light2D night;
    public Light2D[] lamps;           // after the one on the counter, which has a light of its own: right and left on the panel, chandelier
    [Tooltip("Through the curtain and on the floor. It is only seen when the last lamp is out.")]
    public Light2D moon;
    [Tooltip("The crooked lamp in the square, through the curtain.")]
    public Light2D window;
    [Tooltip("Scale, ledger, lamp: they jump when she slams the counter.")]
    public Transform[] onCounter;
    public GameObject doorOpen, doorClosed;

    float full, lamp = 1f;
    Camera seenBy;
    Color behind;

    public bool DoorIsOpen
    {
        get => doorOpen.activeSelf;
        set { doorOpen.SetActive(value); doorClosed.SetActive(!value); }
    }

    /// <summary>0 = day, 1 = evening.</summary>
    public float Dark { get; private set; }

    /// <summary>How many lamps she has put out, 0 to 4 (all). In between, one is just going out.</summary>
    [NonSerialized] public float lampsOut;
    /// <summary>How brightly the crooked lamp shines through the curtain, 0 to 1.</summary>
    [NonSerialized] public float outside = 1f;

    void Awake()
    {
        full = day.intensity;
        if (EldaShopScene.LampIsOut) outside = 0f;
        Shine();
    }

    void Update()
    {
        Shine();
        if (seenBy != null || Camera.main == null) return;
        seenBy = Camera.main; // the room fills the view; in other window shapes there is darkness around it
        behind = seenBy.backgroundColor;
        seenBy.backgroundColor = Color.black;
    }

    void OnDestroy() { if (seenBy != null) seenBy.backgroundColor = behind; }

    void Shine()
    {
        Dark = Town.IsFirstEvening ? 1f : DayClock.Dark;
        day.intensity = full * (1f - Dark);
        evening.intensity = full * Dark;
        dayLamp.intensity = day.intensity * lamp;
        eveningLamp.intensity = evening.intensity * lamp * (1f - Mathf.Clamp01(lampsOut));
        Light(window, evening.intensity * outside);
        // From the first one on the evening is made of its parts, which add up to the same.
        bool parts = lampsOut > 0f;
        Light(night, parts ? evening.intensity : 0f);
        Light(moon, parts ? evening.intensity * Mathf.Clamp01(lampsOut - lamps.Length) : 0f);
        for (int i = 0; i < lamps.Length; i++) Light(lamps[i], parts ? evening.intensity * (1f - Mathf.Clamp01(lampsOut - i - 1)) : 0f);
        if (parts) evening.intensity = 0f;
    }

    static void Light(Light2D light, float strength)
    {
        light.intensity = strength;
        light.enabled = strength > 0f;
    }

    /// <summary>The blow on the counter: everything on it jumps and the lamp flickers.</summary>
    public IEnumerator Shake()
    {
        const float Pixel = 1f / 32f;
        var at = Array.ConvertAll(onCounter, t => t.localPosition);
        foreach (float up in new[] { 2f, 1f, 0f, 1f, 0f })
        {
            for (int i = 0; i < onCounter.Length; i++) onCounter[i].localPosition = at[i] + Vector3.up * (up * Pixel);
            lamp = up == 0f ? 0.9f : 0.35f;
            yield return new WaitForSecondsRealtime(0.05f);
        }
        foreach (float light in new[] { 0.5f, 1f, 0.7f })
        {
            lamp = light;
            yield return new WaitForSecondsRealtime(0.07f);
        }
        lamp = 1f;
    }
}
