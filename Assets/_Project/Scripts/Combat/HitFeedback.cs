using System.Collections;
using UnityEngine;

/// <summary>
/// Reusable "got hit" effect for anything with a Health: flashes (an enemy pale, the hero red) and does
/// a small hop away from the attacker, then carries on. A hit on an enemy also shows a star, nudges the
/// picture, and squashes a slime (SlimeLife) and throws its drops.
///
/// Add it to any enemy prefab (next to Health). No per-enemy code is needed.
/// Drag that enemy's own movement/attack scripts into "Pause While Hit" so its AI
/// doesn't fight the hop. They're switched back on afterwards.
/// </summary>
[RequireComponent(typeof(Health))]
public class HitFeedback : MonoBehaviour
{
    [Header("Flash")]
    public Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);
    public float flashTime = 0.12f;

    [Header("Hop")]
    [Tooltip("How far it gets pushed away from the attacker (world units). Keep small.")]
    public float pushDistance = 0.3f;
    [Tooltip("How high the little jump goes (world units).")]
    public float hopHeight = 0.15f;
    public float hopTime = 0.15f;

    [Header("Stun")]
    [Tooltip("Scripts to switch off during the hop (e.g. this enemy's movement and attack).")]
    public Behaviour[] pauseWhileHit;

    Health health;
    Rigidbody2D rb;
    SpriteRenderer[] renderers;
    Color[] baseColors;
    Material[] baseMaterials;
    static readonly System.Collections.Generic.Dictionary<Color, Material> flats = new(); // one flat colour each, see Silhouette.shader
    static readonly Color PaleHit = new Color32(255, 244, 214, 255);
    const float PaleTime = 0.1f;
    bool enemy;
    SlimeLife life; // a slime that has the pictures
    Transform shadow; // stays on the ground while the rest hops
    Vector3 shadowRest;
    Coroutine flashRoutine, hopRoutine;

    void Awake()
    {
        health = GetComponent<Health>();
        shadow = transform.Find("Shadow");
        if (shadow != null) shadowRest = shadow.localPosition;
        rb = GetComponent<Rigidbody2D>();
        renderers = System.Array.FindAll(GetComponentsInChildren<SpriteRenderer>(), r => r.name != "Shadow");
        baseColors = new Color[renderers.Length];
        baseMaterials = new Material[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            baseColors[i] = renderers[i].color;
            baseMaterials[i] = renderers[i].sharedMaterial;
        }
    }

    void Start()
    {
        enemy = TryGetComponent(out Enemy _);
        if (enemy && renderers.Length > 0) life = SlimeLife.For(gameObject, renderers[0]);
    }

    void OnEnable() => health.Damaged += OnDamaged;
    void OnDisable()
    {
        health.Damaged -= OnDamaged;
        ResetVisuals();
        if (shadow != null) shadow.localPosition = shadowRest;
        SetPaused(false);
    }

    void OnDamaged(float amount, Vector2? hitFrom)
    {
        if (enemy && hitFrom.HasValue) Impact(((Vector2)transform.position - hitFrom.Value).normalized);
        if (health.IsDead) return;

        if (enemy) Flash(PaleHit, true, PaleTime);
        else Flash(flashColor);
        if (life != null) life.Hit();

        // Push and hop both 0 = flash only (e.g. the player, who has its own knockback).
        if (pushDistance <= 0f && hopHeight <= 0f) return;

        HopFrom(hitFrom);
    }

    /// <summary>It bounces off whoever it ran into: squashes and hops back, unhurt.</summary>
    public void Recoil(Vector2 from)
    {
        if (health.IsDead || !isActiveAndEnabled) return;
        if (life != null) life.Hit();
        HopFrom(from);
    }

    void HopFrom(Vector2? from)
    {
        Vector2 away = from.HasValue ? (Vector2)transform.position - from.Value : Vector2.zero;
        if (hopRoutine != null) StopCoroutine(hopRoutine);
        hopRoutine = StartCoroutine(Hop(away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.zero));
    }

    // Also on the killing blow.
    void Impact(Vector2 away)
    {
        if (away == Vector2.zero || renderers.Length == 0 || renderers[0] == null) return;
        Vector2 middle = renderers[0].bounds.center;
        PixelFx.Star(middle - away * (9f / 32f) + Vector2.down * (3f / 32f));
        CameraFollow.Nudge(away);
        if (life != null)
            SlimeSplash.Show(middle + away * 0.2f + Vector2.down * 0.3f, new Vector2(1.4f, 0.8f), 10,
                TryGetComponent(out SlimeColour colour) ? colour.splash : null);
    }

    /// <summary>Tint the sprite for a moment, replacing any flash already showing.
    /// Solid = the whole sprite in exactly this colour (crits: tinting a blue slime gold only makes it green).</summary>
    public void Flash(Color color, bool solid = false) => Flash(color, solid, flashTime);

    void Flash(Color color, bool solid, float seconds)
    {
        if (health.IsDead || !isActiveAndEnabled) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        ResetVisuals();
        flashRoutine = StartCoroutine(FlashFor(color, solid, seconds));
    }

    /// <summary>Drop a flash that is still showing (the game may be about to pause).</summary>
    public void Cancel()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = null;
        ResetVisuals();
    }

    IEnumerator FlashFor(Color color, bool solid, float seconds)
    {
        Material flat = null; // the colour is the material's: swapping materials can drop the renderer's own
        if (solid && (!flats.TryGetValue(color, out flat) || flat == null))
        {
            Shader shader = Shader.Find("OpenWorld/Silhouette");
            if (shader != null) flats[color] = flat = new Material(shader) { color = color };
        }
        solid &= flat != null;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].color = solid ? Color.white : baseColors[i] * color;
            if (solid) renderers[i].sharedMaterial = flat;
        }

        yield return new WaitForSeconds(seconds);
        ResetVisuals();
        flashRoutine = null;
    }

    float push = 1f; // times the usual distance, for one hit
    static readonly RaycastHit2D[] inTheWay = new RaycastHit2D[8];
    static readonly ContactFilter2D solids = new ContactFilter2D { useTriggers = false };

    /// <summary>The next hit pushes it this many times as far (a heavy skill), but not into a wall.</summary>
    public void PushNext(float times) => push = times;

    float PushRoom(Vector2 away)
    {
        float far = pushDistance * push;
        if (push > 1f && rb != null)
            for (int i = rb.Cast(away, solids, inTheWay, far) - 1; i >= 0; i--)
                if (!inTheWay[i].collider.CompareTag("Enemy")) far = Mathf.Min(far, Mathf.Max(0f, inTheWay[i].distance - 0.05f));
        push = 1f;
        return far;
    }

    IEnumerator Hop(Vector2 away)
    {
        float far = PushRoom(away);
        SetPaused(true);
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Vector2 start = rb != null ? rb.position : (Vector2)transform.position;
        float t = 0f;
        while (t < hopTime)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float p = Mathf.Clamp01(t / hopTime);

            // Push eases out; the hop is an arc up and back down.
            Vector2 push = away * far * (1f - (1f - p) * (1f - p));
            Vector2 lift = Vector2.up * hopHeight * Mathf.Sin(p * Mathf.PI);
            Vector2 target = start + push + lift;

            if (rb != null) rb.MovePosition(target);
            else transform.position = target;
            if (shadow != null) shadow.localPosition = shadowRest - Vector3.up * (lift.y / transform.lossyScale.y);
        }

        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (shadow != null) shadow.localPosition = shadowRest;
        SetPaused(false);
        hopRoutine = null;
    }

    void SetPaused(bool paused)
    {
        if (pauseWhileHit == null) return;
        foreach (var b in pauseWhileHit)
            if (b != null) b.enabled = !paused;
    }

    void ResetVisuals()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].color = baseColors[i];
            renderers[i].sharedMaterial = baseMaterials[i];
        }
    }
}
