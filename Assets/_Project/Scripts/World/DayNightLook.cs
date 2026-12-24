using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The camera filters of a zone, by day, at night or in between, and the small things that move there (cloud shadows, leaves, fireflies,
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

    Volume volume;          // the day
    Volume nightVolume;     // over it, as strong as it is dark
    Camera seenBy;
    UniversalAdditionalCameraData filters;
    ParticleSystem[] bits;
    Renderer[] moving;      // cloud shadows, leaves, fireflies, mist (not the light that goes with the hero)
    readonly List<(Renderer quad, Color full, bool atNight)> drifting = new(); // cloud shadows, mist
    readonly List<(Light2D light, float full)> moonlight = new();
    MaterialPropertyBlock tint;
    Volume noGlow;          // over the zone's filters on Low, so the profiles in the project are never changed

    static readonly int Tint = Shader.PropertyToID("_Color");

    void Awake()
    {
        if (volume == null) Show(startsAtNight ? 1f : 0f); // the zone may have been quicker
    }

    void Prepare()
    {
        volume = GetComponent<Volume>();
        bits = GetComponentsInChildren<ParticleSystem>(true);
        moving = GetComponentsInChildren<Renderer>(true);
        volume.sharedProfile = day;
        nightVolume = Over("Night", 0.5f, night);
        noGlow = NoGlow();
        tint = new MaterialPropertyBlock();
        foreach (var m in moving)
            if (m is not ParticleSystemRenderer && m.sharedMaterial != null && m.sharedMaterial.HasProperty(Tint))
                drifting.Add((m, m.sharedMaterial.GetColor(Tint), nightThings != null && m.transform.IsChildOf(nightThings.transform)));
        if (nightThings != null)
            foreach (var l in nightThings.GetComponentsInChildren<Light2D>(true)) moonlight.Add((l, l.intensity));
        Quality();
    }

    /// <summary>0 = day, 1 = night. What moves fades too; leaves and fireflies already in the air finish their way.</summary>
    public void Show(float dark)
    {
        if (volume == null) Prepare();
        volume.enabled = dark < 1f;
        nightVolume.enabled = dark > 0f;
        nightVolume.weight = dark;
        foreach (var b in bits)
        {
            var emission = b.emission;
            emission.enabled = (nightThings != null && b.transform.IsChildOf(nightThings.transform)) == (dark > 0.5f);
        }
        if (dayThings != null) dayThings.SetActive(dark < 1f);
        if (nightThings != null) nightThings.SetActive(dark > 0f);
        foreach (var (quad, full, atNight) in drifting)
        {
            Color c = full;
            c.a *= atNight ? dark : 1f - dark;
            tint.SetColor(Tint, c);
            quad.SetPropertyBlock(tint);
        }
        foreach (var (light, full) in moonlight) light.intensity = full * dark;
    }

    Volume Over(string called, float above, VolumeProfile profile)
    {
        var go = new GameObject(called + "Filters") { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        var v = go.AddComponent<Volume>();
        v.priority = volume.priority + above;
        v.sharedProfile = profile;
        return v;
    }

    Volume NoGlow()
    {
        var v = Over("NoGlow", 1f, ScriptableObject.CreateInstance<VolumeProfile>());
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
