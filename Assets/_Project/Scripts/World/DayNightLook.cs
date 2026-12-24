using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The camera filters of a zone, by day or at night, and the small things that move there (cloud shadows, leaves, fireflies,
/// mist). Put it in a zone with the two profiles in Rendering/ and call <see cref="Show"/>. Filters are only on while a zone
/// with this is loaded, so other zones look as before. Menus and texts lie over the picture and are never touched.
/// On Low graphics (<see cref="GameSettings.HighGraphics"/>) the glow and the moving things are off; colours and lights stay.
/// </summary>
[RequireComponent(typeof(Volume))]
public class DayNightLook : MonoBehaviour
{
    public VolumeProfile day, night;
    public bool startsAtNight;
    [Header("Follow the camera (may be empty)")]
    public GameObject dayThings;
    public GameObject nightThings;

    const float Jump = 6f; // further than this in one frame: he was moved, not walking

    Volume volume;
    Camera seenBy;
    UniversalAdditionalCameraData filters;
    ParticleSystem[] bits;
    Renderer[] moving;      // cloud shadows, leaves, fireflies, mist (not the light that goes with the hero)
    Volume noGlow;          // over the zone's filters on Low, so the profiles in the project are never changed

    void Awake()
    {
        volume = GetComponent<Volume>();
        bits = GetComponentsInChildren<ParticleSystem>(true);
        moving = GetComponentsInChildren<Renderer>(true);
        noGlow = NoGlow();
        Quality();
        if (volume.sharedProfile == null) Show(startsAtNight);
    }

    public void Show(bool atNight)
    {
        if (volume == null) volume = GetComponent<Volume>();
        volume.sharedProfile = atNight ? night : day;
        if (dayThings != null) dayThings.SetActive(!atNight);
        if (nightThings != null) nightThings.SetActive(atNight);
    }

    Volume NoGlow()
    {
        var go = new GameObject("NoGlow") { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        var v = go.AddComponent<Volume>();
        v.priority = volume.priority + 1f;
        v.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        v.sharedProfile.Add<Bloom>().intensity.Override(0f);
        return v;
    }

    void Quality()
    {
        bool high = GameSettings.HighGraphics;
        noGlow.enabled = !high;
        foreach (var m in moving)
            if (m.gameObject.activeSelf != high) m.gameObject.SetActive(high);
    }

    void OnDestroy()
    {
        if (noGlow == null || noGlow.sharedProfile == null) return;
        foreach (var part in noGlow.sharedProfile.components) Destroy(part);
        Destroy(noGlow.sharedProfile);
    }

    void LateUpdate()
    {
        if (noGlow.enabled == GameSettings.HighGraphics) Quality(); // changed in the Settings menu
        if (seenBy == null)
        {
            seenBy = Camera.main;
            if (seenBy == null) return;
            filters = seenBy.GetUniversalAdditionalCameraData();
        }
        if (!filters.renderPostProcessing) filters.renderPostProcessing = true;

        Vector3 at = seenBy.transform.position;
        at.z = 0f;
        bool jumped = (at - transform.position).sqrMagnitude > Jump * Jump;
        transform.position = at;
        if (!jumped) return;
        foreach (var b in bits)
            if (b.gameObject.activeInHierarchy) { b.Simulate(b.main.duration, true, true); b.Play(); }
    }

    void OnDisable()
    {
        if (filters != null) filters.renderPostProcessing = false; // another zone's look turns it on again by itself
    }
}
