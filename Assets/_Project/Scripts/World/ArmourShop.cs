using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The light in Bertram's armour shop: one light for the whole room, the lamps and a patch of sun, each with a colour by day and in the evening.
/// The numbers come from the approved pictures (Tools/Redesign/Armour_Shop). Built by Tools > OpenWorld > Ashford > Build Armour Shop.
/// </summary>
public class ArmourShop : TownRoom
{
    [Serializable]
    public struct Lamp
    {
        public Light2D light;
        [Tooltip("Red, green and blue as they are added to the room, may be over 1.")]
        public Vector3 day, evening;
    }

    public Lamp[] lamps;

    protected override void Shine()
    {
        foreach (var l in lamps) Set(l.light, Vector3.Lerp(l.day, l.evening, Dark));
    }

    /// <summary>Gives a light this red, green and blue.</summary>
    public static void Set(Light2D light, Vector3 rgb)
    {
        float most = Mathf.Max(rgb.x, rgb.y, rgb.z);
        light.enabled = most > 0.001f;
        light.intensity = most;
        if (light.enabled) light.color = new Color(rgb.x / most, rgb.y / most, rgb.z / most);
    }
}
