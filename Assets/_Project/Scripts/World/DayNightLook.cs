using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The camera filters of a zone, by day or at night, and the small things that move there (cloud shadows, leaves, fireflies,
/// mist). Put it in a zone with the two profiles in Rendering/ and call <see cref="Show"/>. Filters are only on while a zone
/// with this is loaded, so other zones look as before. Menus and texts lie over the picture and are never touched.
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

    void Awake()
    {
        volume = GetComponent<Volume>();
        bits = GetComponentsInChildren<ParticleSystem>(true);
        if (volume.sharedProfile == null) Show(startsAtNight);
    }

    public void Show(bool atNight)
    {
        if (volume == null) volume = GetComponent<Volume>();
        volume.sharedProfile = atNight ? night : day;
        if (dayThings != null) dayThings.SetActive(!atNight);
        if (nightThings != null) nightThings.SetActive(atNight);
    }

    void LateUpdate()
    {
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
