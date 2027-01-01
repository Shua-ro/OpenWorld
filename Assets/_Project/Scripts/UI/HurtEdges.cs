using UnityEngine;
using UnityEngine.UI;

/// <summary>Soft red edge of the screen when the hero is hit, and a dark breathing one at low life.</summary>
public class HurtEdges : MonoBehaviour
{
    const int Width = 480, Height = 270; // one cell = one art pixel at 1080p
    const float HitTime = 0.35f;         // also the shortest gap between two pulses, so it never flickers
    const float LowBelow = 0.30f, LowGone = 0.35f, LowFade = 0.4f, Breath = 1.8f;
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    Health health;
    GameObject canvas;
    RawImage hit, low;
    float sinceHit = HitTime, lowWeight, lowTime;
    bool isLow;

    static bool Hidden => RespawnManager.IsDying || StoryScene.Running || Prologue.Playing || Zones.Travelling
        || Player.Instance == null || (DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen);

    void Awake()
    {
        health = GetComponent<Health>();
        canvas = new GameObject("HurtEdges", typeof(Canvas));
        var c = canvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 20; // over the world, under markers, HUD and bag
        low = Layer("Low life", Edge(0.70f, 1.15f, 5, new Color32(70, 4, 14, 255)));
        hit = Layer("Hit", Edge(0.78f, 1.15f, 4, new Color32(176, 20, 28, 255))); // on top
        health.Damaged += OnDamaged;
        health.HealthChanged += OnHealth;
    }

    void Start() => OnHealth(health.CurrentHealth, health.maxHealth); // a loaded game

    void OnDestroy()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.HealthChanged -= OnHealth;
        }
        Drop(hit);
        Drop(low);
        if (canvas != null) Destroy(canvas);
    }

    static void Drop(RawImage image)
    {
        if (image != null) Destroy(image.texture);
    }

    void OnDamaged(float amount, Vector2? from)
    {
        if (sinceHit < HitTime || Hidden) return;
        sinceHit = 0f;
        if (from.HasValue) CameraFollow.Nudge(((Vector2)transform.position - from.Value).normalized);
    }

    void OnHealth(float current, float max)
    {
        if (max <= 0f) return;
        float share = current / max;
        if (share < LowBelow) isLow = true;
        else if (share >= LowGone) isLow = false;
    }

    void LateUpdate()
    {
        if (Hidden)
        {
            sinceHit = HitTime;
            lowWeight = 0f;
            Show(hit, 0f);
            Show(low, 0f);
            return;
        }

        float k = Mathf.Clamp01(1f - sinceHit / HitTime);
        Show(hit, 0.6f * k * k);
        sinceHit += Time.deltaTime; // stands still in a pause

        lowWeight = Mathf.MoveTowards(lowWeight, isLow ? 1f : 0f, Time.deltaTime / LowFade);
        lowTime = lowWeight > 0f ? lowTime + Time.deltaTime : 0f;
        Show(low, lowWeight * (0.6f + 0.2f * Mathf.Sin(lowTime * Mathf.PI * 2f / Breath)));
    }

    static void Show(RawImage image, float alpha)
    {
        image.enabled = alpha > 0f;
        image.color = new Color(1f, 1f, 1f, alpha);
    }

    RawImage Layer(string name, Texture2D texture)
    {
        var image = new GameObject(name, typeof(RawImage)).GetComponent<RawImage>();
        image.raycastTarget = false;
        image.texture = texture;
        image.transform.SetParent(canvas.transform, false);
        var box = image.rectTransform;
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        box.offsetMin = box.offsetMax = Vector2.zero;
        image.enabled = false;
        return image;
    }

    /// <summary>A rounded edge: clear inside <paramref name="inner"/>, full at <paramref name="outer"/>,
    /// in steps of alpha with dithered borders.</summary>
    static Texture2D Edge(float inner, float outer, int steps, Color32 colour)
    {
        var pixels = new Color32[Width * Height];
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float a = Mathf.Abs((x + 0.5f) / Width * 2f - 1f), b = Mathf.Abs((y + 0.5f) / Height * 2f - 1f);
                float d = Mathf.Pow(Mathf.Pow(a, 3.2f) + Mathf.Pow(b, 3.2f), 1f / 3.2f);
                float v = Mathf.Clamp01(Mathf.InverseLerp(inner, outer, d));
                float s = v * v * steps + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f - 0.5f;
                colour.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Round(s) / steps) * 255f);
                pixels[y * Width + x] = colour;
            }
        var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
