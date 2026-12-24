using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Ashford by day and in the evening. The hero comes straight from the clearing at night, so his first visit is in the evening;
/// once he has left, <see cref="DayClock"/> decides, like on the road. Saves that had been in Ashford before start by day.
/// Elda's shop (<see cref="ShopRoom"/>) is part of the town: going in there is not leaving, and it is as dark as outside.
/// Built by Tools > OpenWorld > Ashford (TownBuilder).
/// </summary>
[DefaultExecutionOrder(-50)]
public class Town : MonoBehaviour
{
    public const string Evening = "Ashford_FirstEvening", Day = "Ashford_Day";
    /// <summary>The scene of Elda's shop.</summary>
    public const string Shop = "EldaShop";
    const string Found = "Place_Village";

    /// <summary>He came from the clearing and has not left the town since.</summary>
    public static bool IsFirstEvening => StoryFlags.Has(Evening) && !StoryFlags.Has(Day);

    public Light2D sky;
    public Color dayColor = Color.white, nightColor = new Color(0.5f, 0.5f, 0.72f);
    public DayNightLook look;
    [Tooltip("Lamps, lit windows: only on in the evening.")]
    public GameObject[] nightLights;
    public SpriteRenderer shadows;
    [Range(0f, 1f)] public float nightShadows = 0.55f;

    /// <summary>0 = day, 1 = night.</summary>
    public float Dark { get; private set; } = -1f;
    /// <summary>How far the lamps are on.</summary>
    public float Lit => NightFade.Lit(Dark);

    NightFade lamps;
    bool firstEvening; // stays until he is gone, so nothing changes while the screen goes black
    bool arrived; // loading the zone counts as travelling too

    void Awake()
    {
        if (!StoryFlags.Has(Found)) StoryFlags.Set(Evening); // Zones marks it as found right after loading it
        lamps = new NightFade(nightLights);
        firstEvening = IsFirstEvening;
        Show(firstEvening ? 1f : DayClock.Dark);
    }

    public void Show(float dark)
    {
        if (dark == Dark) return;
        Dark = dark;
        sky.color = Color.Lerp(dayColor, nightColor, dark);
        look.Show(dark);
        lamps.Show(dark);
        shadows.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, nightShadows, dark));
    }

    /// <summary>A lamp's own brightness, however far it is on now.</summary>
    public float FullOf(Light2D lamp) => lamps.FullOf(lamp);

    void Update()
    {
        // On the way to another zone. Going back to the title clears Current first, so that doesn't count.
        arrived |= !Zones.Travelling;
        if (!firstEvening) Show(DayClock.Dark);
        else if (arrived && Zones.Travelling && Zones.Current == gameObject.scene.name && Zones.Heading != Shop) StoryFlags.Set(Day);
    }
}
