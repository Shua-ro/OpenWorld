using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Things that are only there at night (lamps, lit windows, moonlight), faded in after the sky has begun to darken.
/// By day they are switched off, so they cost nothing.
/// </summary>
public class NightFade
{
    readonly GameObject[] things;
    readonly List<(Light2D light, float full)> lights = new();
    readonly List<(SpriteRenderer picture, float full)> pictures = new();
    float shown = -1f;

    public NightFade(params GameObject[] things)
    {
        this.things = things;
        foreach (var thing in things)
        {
            foreach (var l in thing.GetComponentsInChildren<Light2D>(true)) lights.Add((l, l.intensity));
            foreach (var p in thing.GetComponentsInChildren<SpriteRenderer>(true)) pictures.Add((p, p.color.a));
        }
    }

    /// <summary>How far the lamps are on when it is this dark.</summary>
    public static float Lit(float dark) => Mathf.Clamp01((dark - 0.3f) / 0.6f);

    public void Show(float dark)
    {
        float lit = Lit(dark);
        if (lit == shown) return;
        shown = lit;
        foreach (var thing in things)
            if (thing.activeSelf != lit > 0f) thing.SetActive(lit > 0f);
        foreach (var (light, full) in lights) light.intensity = full * lit;
        foreach (var (picture, full) in pictures)
        {
            Color c = picture.color;
            c.a = full * lit;
            picture.color = c;
        }
    }

    /// <summary>A lamp's own brightness, however far it is on now.</summary>
    public float FullOf(Light2D lamp)
    {
        foreach (var (light, full) in lights)
            if (light == lamp) return full;
        return lamp.intensity;
    }
}
