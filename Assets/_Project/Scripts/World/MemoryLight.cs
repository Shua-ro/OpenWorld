using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Makes the picture look like something remembered: warmer, more colourful, and it fades into light at the edges.
/// <see cref="Glare"/> is the light it comes out of. Everything is made here and goes with <see cref="Close"/>.
/// </summary>
public class MemoryLight : MonoBehaviour
{
    static readonly Color Light = new Color(1f, 0.98f, 0.91f);
    const int Wide = 160, High = 90;

    VolumeProfile look;
    Texture2D haze;
    Image glare;
    RawImage edges;

    /// <summary>The layer is the one of the zone's own camera filters.</summary>
    public static MemoryLight Open(int layer)
    {
        var go = new GameObject("MemoryLight", typeof(Canvas)) { layer = layer };
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29000; // over every menu, under ScreenFade
        return go.AddComponent<MemoryLight>();
    }

    void Awake()
    {
        look = ScriptableObject.CreateInstance<VolumeProfile>();
        var colour = look.Add<ColorAdjustments>();
        colour.postExposure.Override(0.4f);
        colour.saturation.Override(14f);
        colour.colorFilter.Override(new Color(1f, 0.985f, 0.96f));

        haze = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                float across = (x + 0.5f) / Wide * 2f - 1f, up = (y + 0.5f) / High * 2f - 1f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1.45f, Mathf.Sqrt(across * across + up * up)));
                haze.SetPixel(x, y, new Color(Light.r, Light.g, Light.b, a * 0.7f));
            }
        haze.Apply();

        edges = Whole<RawImage>("Edges");
        edges.texture = haze;
        edges.enabled = false;
        glare = Whole<Image>("Glare");
        glare.color = new Color(Light.r, Light.g, Light.b, 0f);
    }

    T Whole<T>(string called) where T : Graphic
    {
        var part = new GameObject(called, typeof(T)).GetComponent<T>();
        part.raycastTarget = false;
        var at = part.rectTransform;
        at.SetParent(transform, false);
        at.anchorMin = Vector2.zero;
        at.anchorMax = Vector2.one;
        at.offsetMin = at.offsetMax = Vector2.zero;
        return part;
    }

    /// <summary>From here on the picture is a memory. Call it when the glare covers everything.</summary>
    public void Begin()
    {
        edges.enabled = true;
        var v = gameObject.AddComponent<Volume>();
        v.priority = 100f; // over the zone's own
        v.sharedProfile = look;
    }

    /// <summary>1 = nothing but light, 0 = none.</summary>
    public IEnumerator Glare(float to, float seconds)
    {
        Color c = glare.color;
        float from = c.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.SmoothStep(from, to, t / seconds);
            glare.color = c;
            yield return null;
        }
        c.a = to;
        glare.color = c;
    }

    /// <summary>Gone in this very frame.</summary>
    public void Close()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        foreach (var part in look.components) Destroy(part);
        Destroy(look);
        Destroy(haze);
    }
}
