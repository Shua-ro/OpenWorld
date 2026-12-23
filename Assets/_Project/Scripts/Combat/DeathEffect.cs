using UnityEngine;

/// <summary>
/// Reusable death "poof" for anything with a Health: when it dies, a flashing
/// copy of its sprite pops and fades, and a few pixel bits burst outward.
///
/// Add it to any enemy prefab (next to Health). No per-enemy code is needed.
/// The effect runs on its own temporary object, so it plays even though the
/// enemy itself is destroyed straight away.
/// </summary>
[RequireComponent(typeof(Health))]
public class DeathEffect : MonoBehaviour
{
    public Color flashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [Tooltip("Colour of the pixel bits. Leave alpha at 0 to use the flash colour.")]
    public Color particleColor = new Color(0f, 0f, 0f, 0f);
    public float duration = 0.35f;
    public int particleCount = 8;
    [Tooltip("How far the pixel bits fly (world units).")]
    public float burstDistance = 0.6f;

    Health health;

    void Awake() => health = GetComponent<Health>();
    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    void OnDied(Health _)
    {
        Sfx.Play(Sound.EnemyDeath);
        var source = GetComponent<SpriteRenderer>();
        if (source == null) source = GetComponentInChildren<SpriteRenderer>();
        if (source == null || source.sprite == null) return;

        var go = new GameObject(name + " Death");
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);

        go.AddComponent<DeathEffectPlayer>().Begin(this, source);
    }
}

/// <summary>Plays one DeathEffect, then removes itself. Created by DeathEffect.</summary>
public class DeathEffectPlayer : MonoBehaviour
{
    static Sprite pixel;

    SpriteRenderer body;
    SpriteRenderer[] bits;
    Vector2[] bitDirections;
    Color flash, bitColor;
    float duration, distance, age;
    Vector3 baseScale;

    public void Begin(DeathEffect settings, SpriteRenderer source)
    {
        flash = settings.flashColor;
        bitColor = settings.particleColor.a > 0f ? settings.particleColor : settings.flashColor;
        duration = Mathf.Max(settings.duration, 0.05f);
        distance = settings.burstDistance;
        baseScale = source.transform.lossyScale;

        body = new GameObject("Body").AddComponent<SpriteRenderer>();
        body.transform.SetParent(transform, false);
        body.sprite = source.sprite;
        body.flipX = source.flipX;
        body.sharedMaterial = source.sharedMaterial;
        body.sortingLayerID = source.sortingLayerID;
        body.sortingOrder = source.sortingOrder;

        if (pixel == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f); // 2x2 game pixels at 32 PPU
        }

        int count = Mathf.Max(0, settings.particleCount);
        bits = new SpriteRenderer[count];
        bitDirections = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            var bit = new GameObject("Bit").AddComponent<SpriteRenderer>();
            bit.transform.SetParent(transform, false);

            bit.sprite = pixel;
            bit.sortingLayerID = source.sortingLayerID;
            bit.sortingOrder = source.sortingOrder + 1;
            bits[i] = bit;

            float angle = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
            bitDirections[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.6f, 1f);
        }

        Apply(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float p = age / duration;
        if (p >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        Apply(p);
    }

    void Apply(float p)
    {
        // Body: quick pop (wider and flatter), then shrinks and fades.
        float pop = Mathf.Sin(Mathf.Min(p * 2f, 1f) * Mathf.PI);
        float shrink = 1f - p;
        body.transform.localScale = new Vector3(baseScale.x * (shrink + 0.3f * pop), baseScale.y * (shrink - 0.15f * pop), baseScale.z);
        Color c = flash;
        c.a = 1f - p * p;
        body.color = c;

        // Bits: fly out fast, slow down, fade.
        float travel = 1f - (1f - p) * (1f - p);
        for (int i = 0; i < bits.Length; i++)
        {
            Vector2 local = bitDirections[i] * distance * travel;
            bits[i].transform.localPosition = local;
            Color b = bitColor;
            b.a = 1f - p;
            bits[i].color = b;
        }
    }
}
