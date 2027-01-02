using UnityEngine;

/// <summary>A floor of the inn: its lamps by day and in the evening, the window, and the candle by his bed. Built by Tools > OpenWorld > Ashford > Build Inn. The Guild hall is lit by it too.</summary>
public class InnRoom : TownRoom
{
    public ArmourShop.Lamp[] lamps;
    [Tooltip("Upstairs only.")]
    public SpriteRenderer window, nightTable;
    public Sprite windowDay, windowNight, candleLit, candleOut;

    protected override void Shine()
    {
        foreach (var l in lamps) ArmourShop.Set(l.light, Vector3.Lerp(l.day, l.evening, Dark));
        bool night = Dark > 0.5f;
        if (window != null) window.sprite = night ? windowNight : windowDay;
        if (nightTable != null) nightTable.sprite = night ? candleLit : candleOut;
    }
}
