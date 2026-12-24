using UnityEngine;

/// <summary>
/// The people in Ashford's square, heard round and round: silent in the courtyard behind the arch, full in the square.
/// <see cref="Silence"/> and <see cref="Return"/> are for the story. The sound is made by Tools/Sounds/make_sounds.py.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class CrowdNoise : MonoBehaviour
{
    [Tooltip("Heights in the world: nothing to hear above the first, everything below the second.")]
    public float silentAbove = 16f, fullBelow = 13.6f;

    AudioSource source;
    AudioLowPassFilter wall; // as if heard through one, while it goes dull
    float share = 1f, wanted = 1f, speed = 1f; // what the story leaves of it

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.volume = 0f;
    }

    /// <summary>0 = silent, 1 = as loud as when the scene began. For tests and for whoever wants to know.</summary>
    public float Share => share;

    public void Silence(float seconds) => Fade(0f, seconds);
    /// <summary>Cut off, not faded.</summary>
    public void Cut() => share = wanted = source.volume = 0f;
    public void Return(float seconds) { Dull(false); Fade(1f, seconds); }
    /// <summary>It gets muffled while it fades, like something slipping away.</summary>
    public void SlipAway(float seconds) { Dull(true); Fade(0f, seconds); }

    void Dull(bool on)
    {
        if (wall == null && on) wall = gameObject.AddComponent<AudioLowPassFilter>();
        if (wall != null) { wall.enabled = on; wall.cutoffFrequency = 22000f; }
    }


    void Fade(float to, float seconds)
    {
        wanted = to;
        speed = 1f / Mathf.Max(seconds, 0.01f);
    }

    void Update()
    {
        share = Mathf.MoveTowards(share, wanted, speed * Time.unscaledDeltaTime);
        if (wall != null && wall.enabled) wall.cutoffFrequency = Mathf.Lerp(400f, 9000f, share * share);
        if (Player.Instance == null || Zones.Travelling) { source.volume = 0f; return; }
        float near = Mathf.InverseLerp(silentAbove, fullBelow, Player.Instance.transform.position.y);
        source.volume = Mathf.MoveTowards(source.volume, near * share, 2f * Time.unscaledDeltaTime);
    }
}
