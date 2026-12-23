using System.Collections;
using UnityEngine;

/// <summary>
/// Dark mist that spins around a spot like a tornado and closes in until almost nothing is seen, the sword cuts in it, and
/// soft round glows. Drawn in code, in real time (the game is paused meanwhile). Used by <see cref="ClearingScene"/>.
/// </summary>
public class MistVfx : MonoBehaviour
{
    const int Puffs = 190, PPU = 32;
    const float Darkest = 0.985f;
    const string Layer = "2ndLayer"; // above everything in the world

    struct Puff { public SpriteRenderer look; public float angle, height, far, speed, size; }

    readonly Puff[] puffs = new Puff[Puffs];
    SpriteRenderer dark, cut;
    float thick; // 0 none, 1 closed

    static Sprite soft, dot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => soft = dot = null;

    public void Build(Material unlit)
    {
        for (int i = 0; i < Puffs; i++)
            puffs[i] = new Puff
            {
                look = Part(transform, Soft(), unlit, 500), angle = Random.value * Mathf.PI * 2f, height = Random.Range(-1f, 1f),
                far = Random.Range(0.75f, 1.25f), speed = Random.Range(0.8f, 1.3f), size = Random.Range(1.1f, 2.4f),
            };
        dark = Part(transform, Dot(), unlit, 510);
        dark.transform.localScale = new Vector3(60f, 40f, 1f) * PPU;
        cut = Part(transform, Dot(), unlit, 520);
        cut.enabled = false;
        Draw();
    }

    void Update() => Draw();

    void Draw()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        for (int i = 0; i < Puffs; i++)
        {
            ref var p = ref puffs[i];
            p.angle += dt * p.speed * Mathf.Lerp(1.5f, 6f, thick);
            float width = Mathf.Lerp(9f, 3.4f, thick) * p.far * (1f + 0.35f * p.height); // wider at the top
            p.look.transform.localPosition = Snap(new Vector3(Mathf.Cos(p.angle) * width, p.height * 5.5f + Mathf.Sin(p.angle) * width * 0.35f));
            p.look.transform.localScale = Vector3.one * p.size;
            float shade = 0.05f + 0.07f * (0.5f + 0.5f * Mathf.Sin(p.angle)); // a little lighter at the back
            p.look.color = new Color(shade, shade * 0.9f, shade * 1.5f, Mathf.Clamp01(thick * 1.6f) * 0.85f);
        }
        dark.color = new Color(0.015f, 0.01f, 0.03f, Darkest * thick * thick);
    }

    static Vector3 Snap(Vector3 v) => new Vector3(Mathf.Round(v.x * PPU) / PPU, Mathf.Round(v.y * PPU) / PPU);

    public IEnumerator CloseIn(float seconds) => Go(0f, 1f, seconds);
    public IEnumerator Lift(float seconds) => Go(thick, 0f, seconds);

    IEnumerator Go(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            thick = Mathf.SmoothStep(from, to, t / seconds);
            yield return null;
        }
        thick = to;
    }

    /// <summary>One cut of a sword into stone: a thin white line that is there and gone.</summary>
    public IEnumerator Slash(Vector3 at, float angle)
    {
        const float Time_ = 0.2f, Length = 7f;
        Sfx.Play(Sound.StoneCut);
        cut.enabled = true;
        cut.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        Vector3 along = cut.transform.right;
        for (float t = 0f; t < Time_; t += Time.unscaledDeltaTime)
        {
            float p = t / Time_, head = Mathf.Clamp01(p * 3f), tail = Mathf.Clamp01(p * 1.6f - 0.6f);
            cut.transform.position = at + along * (Length * ((head + tail) / 2f - 0.5f));
            cut.transform.localScale = new Vector3(Length * Mathf.Max(0.02f, head - tail), Mathf.Lerp(0.14f, 0.03f, p), 1f) * PPU;
            cut.color = new Color(0.9f, 0.93f, 1f, 1f - p * 0.4f);
            yield return null;
        }
        cut.enabled = false;
        yield return new WaitForSecondsRealtime(0.22f);
    }

    /// <summary>A soft round light, one unit wide at scale 1.</summary>
    public static SpriteRenderer Glow(Transform parent, Material unlit, int order) => Part(parent, Soft(), unlit, order);

    static SpriteRenderer Part(Transform parent, Sprite sprite, Material unlit, int order)
    {
        var r = new GameObject("Part").AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.sprite = sprite;
        r.sharedMaterial = unlit;
        r.sortingLayerName = Layer;
        r.sortingOrder = order;
        return r;
    }

    // A disc whose edge fades in a few steps, like the rest of the pixel art.
    static Sprite Soft()
    {
        if (soft != null) return soft;
        const int Size = 64;
        var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), Vector2.one * (Size - 1) / 2f) / (Size / 2f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Ceil(Mathf.Clamp01((1f - d) * 1.7f) * 10f) / 10f));
            }
        t.Apply();
        return soft = Sprite.Create(t, new Rect(0, 0, Size, Size), Vector2.one / 2f, Size);
    }

    static Sprite Dot()
    {
        if (dot != null) return dot;
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        return dot = Sprite.Create(t, new Rect(0, 0, 1, 1), Vector2.one / 2f, PPU);
    }
}
