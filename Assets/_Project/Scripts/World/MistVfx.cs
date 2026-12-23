using System.Collections;
using UnityEngine;

/// <summary>
/// The solid black-violet smoke of the clearing: it creeps in along the ground, spins around the hero, closes over the whole
/// screen, and is cut apart by three sword cuts. The look is all in the shader (Art/VFX/SolidSmoke.shader); this moves it on,
/// in real time, because the game is paused meanwhile. Also makes the round light of the warp stone. Used by <see cref="ClearingScene"/>.
/// </summary>
public class MistVfx : MonoBehaviour
{
    const int PPU = 32;
    const string Layer = "2ndLayer"; // above everything in the world
    const float Slit = 0.07f, Open = 13f; // half the width of a cut, at first and when nothing is left

    static readonly int Centre = Shader.PropertyToID("_Centre"), T = Shader.PropertyToID("_T"), Grow = Shader.PropertyToID("_Grow"), Cuts = Shader.PropertyToID("_Cuts");
    static readonly int[] CutAt = { Shader.PropertyToID("_Cut1"), Shader.PropertyToID("_Cut2"), Shader.PropertyToID("_Cut3") };

    SpriteRenderer smoke, flash;
    Material look;
    Vector4 widths;
    float time, speed = 1f;
    int cuts;

    static Sprite soft, dot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => soft = dot = null;

    /// <param name="centre">What it spins around: the hero.</param>
    public void Build(Material smokeLook, Material unlit, Vector3 centre)
    {
        look = new Material(smokeLook);
        look.SetVector(Centre, centre);
        smoke = Part(transform, Dot(), look, 500);
        smoke.transform.position = centre;
        smoke.transform.localScale = new Vector3(60f, 40f, 1f) * PPU;
        flash = Part(transform, Dot(), unlit, 520);
        flash.enabled = false;
        Set(0f);
    }

    void OnDestroy()
    {
        if (look != null) Destroy(look);
    }

    void Update()
    {
        time += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * speed;
        look.SetFloat(T, time);
    }

    void Set(float grown) => look.SetFloat(Grow, grown);

    /// <summary>From the first wisps to a black screen, faster and faster.</summary>
    public IEnumerator CloseIn(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float p = t / seconds;
            speed = Mathf.Lerp(0.8f, 2.6f, p * p);
            Set(p);
            yield return null;
        }
        Set(1f);
        speed = 0.8f;
    }

    /// <summary>One sword cut: a thin white line that is there and gone, and a slit in the smoke that stays.</summary>
    public IEnumerator Slash(Vector3 at, float angle)
    {
        const float Seconds = 0.2f, Length = 9f;
        Sfx.Play(Sound.StoneCut);
        Vector3 from = at - smoke.transform.position;
        look.SetVector(CutAt[cuts], new Vector4(from.x, from.y, angle * Mathf.Deg2Rad));
        flash.enabled = true;
        flash.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        Vector3 along = flash.transform.right;
        for (float t = 0f; t < Seconds; t += Time.unscaledDeltaTime)
        {
            float p = t / Seconds, head = Mathf.Clamp01(p * 3f), tail = Mathf.Clamp01(p * 1.6f - 0.6f);
            flash.transform.position = at + along * (Length * ((head + tail) / 2f - 0.5f));
            flash.transform.localScale = new Vector3(Length * Mathf.Max(0.02f, head - tail), Mathf.Lerp(0.16f, 0.06f, p), 1f) * PPU;
            if (p > 0.3f) Widen(cuts, Slit);
            yield return null;
        }
        flash.enabled = false;
        cuts++;
        yield return new WaitForSecondsRealtime(0.22f);
    }

    void Widen(int cut, float width)
    {
        widths[cut] = width;
        look.SetVector(Cuts, widths);
    }

    /// <summary>The three slits tear open until nothing is left.</summary>
    public IEnumerator TearApart(float seconds)
    {
        speed = 1.6f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float p = t / seconds;
            for (int i = 0; i < 3; i++) Widen(i, Mathf.Lerp(Slit, Open, p * p * p));
            yield return null;
        }
        smoke.enabled = false;
    }

    /// <summary>A round light, one unit wide at scale 1.</summary>
    public static SpriteRenderer Glow(Transform parent, Material unlit, int order) => Part(parent, Soft(), unlit, order);

    static SpriteRenderer Part(Transform parent, Sprite sprite, Material material, int order)
    {
        var r = new GameObject("Part").AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.sprite = sprite;
        r.sharedMaterial = material;
        r.sortingLayerName = Layer;
        r.sortingOrder = order;
        return r;
    }

    // A disc whose edge fades in a few steps.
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
