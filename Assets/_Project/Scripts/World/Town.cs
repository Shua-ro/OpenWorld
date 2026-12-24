using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Ashford by day and in the evening. The hero comes straight from the clearing at night, so his first visit is in the evening;
/// once he has left, it is day, like on the road. Saves that had been in Ashford before start by day.
/// Built by Tools > OpenWorld > Ashford (TownBuilder).
/// </summary>
[DefaultExecutionOrder(-50)]
public class Town : MonoBehaviour
{
    public const string Evening = "Ashford_FirstEvening", Day = "Ashford_Day";
    const string Found = "Place_Village";

    public Light2D sky;
    public Color dayColor = Color.white, nightColor = new Color(0.5f, 0.5f, 0.72f);
    public DayNightLook look;
    [Tooltip("Lamps, lit windows: only on in the evening.")]
    public GameObject[] nightLights;
    public SpriteRenderer shadows;
    [Range(0f, 1f)] public float nightShadows = 0.55f;

    public bool Night { get; private set; }

    bool arrived; // loading the zone counts as travelling too

    void Awake()
    {
        if (!StoryFlags.Has(Found)) StoryFlags.Set(Evening); // Zones marks it as found right after loading it
        Show(StoryFlags.Has(Evening) && !StoryFlags.Has(Day));
    }

    public void Show(bool night)
    {
        Night = night;
        sky.color = night ? nightColor : dayColor;
        look.Show(night);
        foreach (var l in nightLights) l.SetActive(night);
        shadows.color = new Color(1f, 1f, 1f, night ? nightShadows : 1f);
    }

    void Update()
    {
        // On the way to another zone. Going back to the title clears Current first, so that doesn't count.
        arrived |= !Zones.Travelling;
        if (Night && arrived && Zones.Travelling && Zones.Current == gameObject.scene.name) StoryFlags.Set(Day);
    }
}
