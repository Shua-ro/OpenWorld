using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Ashford by day and in the evening. On his first visit the list of the story (<see cref="Story.Night"/>) holds the evening;
/// once he has left, <see cref="DayClock"/> decides, like on the road.
/// Elda's shop (<see cref="ShopRoom"/>) is part of the town: going in there is not leaving, and it is as dark as outside.
/// Built by Tools > OpenWorld > Ashford (TownBuilder).
/// </summary>
[DefaultExecutionOrder(-50)]
public class Town : MonoBehaviour
{
    public const string Evening = "Ashford_FirstEvening", Day = "Ashford_Day";
    /// <summary>The scene of Elda's shop.</summary>
    public const string Shop = "EldaShop";
    /// <summary>The scene of Bertram's shop (<see cref="ArmourShop"/>).</summary>
    public const string ArmourShop = "ArmourShop";
    /// <summary>The two floors of the inn (<see cref="InnRoom"/>).</summary>
    public const string Inn = "Inn", InnUpstairs = "InnUpstairs";
    /// <summary>The hall of the Adventurers Guild (<see cref="GuildHallScene"/>).</summary>
    public const string Guild = "GuildHall";
    const string Found = "Place_Village";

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
    bool storyNight; // the list of the story holds the night; stays until he is gone, so nothing changes while the screen goes black
    bool arrived; // loading the zone counts as travelling too

    void Awake()
    {
        if (!StoryFlags.Has(Found)) StoryFlags.Set(Evening); // Zones marks it as found right after loading it
        if (StoryFlags.Has(BootsScene.Over)) StoryFlags.Set(InnStay.Out); // out of her shop: it is getting dark
        lamps = new NightFade(nightLights);
        storyNight = Story.Night;
        Show(storyNight ? 1f : DayClock.Dark);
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
        if (!storyNight) Show(DayClock.Dark);
        else if (arrived && Zones.Travelling && Zones.Current == gameObject.scene.name && Zones.Heading != Shop && Zones.Heading != ArmourShop && Zones.Heading != Inn && Zones.Heading != Guild) StoryFlags.Set(Day);
    }
}
