using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Makes the picture look like something remembered: warmer, more colourful, and it fades into light at the edges.
/// It comes and goes by <see cref="Show"/>. Everything is made here and goes with <see cref="Close"/>.
/// </summary>
public class MemoryLight : MonoBehaviour
{
    static readonly Color Light = new Color(1f, 0.98f, 0.91f);
    const int Wide = 160, High = 90;

    VolumeProfile look;
    Texture2D haze;
    Image glare;
    RawImage edges;
    Volume volume;

    /// <summary>The layer is the one of the zone's own camera filters.</summary>
    public static MemoryLight Open(int layer)
    {
        var go = new GameObject("MemoryLight", typeof(Canvas)) { layer = layer };
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40; // under the thought he has meanwhile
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
        glare = Whole<Image>("Glare");
        volume = gameObject.AddComponent<Volume>();
        volume.priority = 100f; // over the zone's own
        volume.sharedProfile = look;
        Show(0f, 0f);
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

    /// <summary>How far the picture is a memory (0 to 1), and how much light lies over all of it.</summary>
    public void Show(float strength, float light)
    {
        volume.enabled = strength > 0f;
        volume.weight = strength;
        edges.color = new Color(1f, 1f, 1f, strength);
        glare.color = new Color(Light.r, Light.g, Light.b, light);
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
