using System.Collections;
using UnityEngine;

/// <summary>
/// Reusable "got hit" effect for anything with a Health: flashes red and does
/// a small hop away from the attacker, then carries on.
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
    static Material solidMaterial; // one flat colour, see Silhouette.shader
    Coroutine flashRoutine, hopRoutine;

    void Awake()
    {
        health = GetComponent<Health>();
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

    void OnEnable() => health.Damaged += OnDamaged;
    void OnDisable()
    {
        health.Damaged -= OnDamaged;
        ResetVisuals();
        SetPaused(false);
    }

    void OnDamaged(float amount, Vector2? hitFrom)
    {
        if (health.IsDead) return;

        Flash(flashColor);

        // Push and hop both 0 = flash only (e.g. the player, who has its own knockback).
        if (pushDistance <= 0f && hopHeight <= 0f) return;

        Vector2 away = hitFrom.HasValue ? (Vector2)transform.position - hitFrom.Value : Vector2.zero;
        if (hopRoutine != null) StopCoroutine(hopRoutine);
        hopRoutine = StartCoroutine(Hop(away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.zero));
    }

    /// <summary>Tint the sprite for a moment, replacing any flash already showing.
    /// Solid = the whole sprite in exactly this colour (crits: tinting a blue slime gold only makes it green).</summary>
    public void Flash(Color color, bool solid = false)
    {
        if (health.IsDead || !isActiveAndEnabled) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        ResetVisuals();
        flashRoutine = StartCoroutine(FlashFor(color, solid));
    }

    /// <summary>Drop a flash that is still showing (the game may be about to pause).</summary>
    public void Cancel()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = null;
        ResetVisuals();
    }

    IEnumerator FlashFor(Color color, bool solid)
    {
        if (solid && solidMaterial == null)
        {
            Shader shader = Shader.Find("OpenWorld/Silhouette");
            if (shader != null) solidMaterial = new Material(shader);
        }
        solid &= solidMaterial != null;
        if (solid) solidMaterial.color = color; // swapping materials can drop the renderer's own colour

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].color = solid ? Color.white : baseColors[i] * color;
            if (solid) renderers[i].sharedMaterial = solidMaterial;
        }

        yield return new WaitForSeconds(flashTime);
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
        }

        if (rb != null) rb.linearVelocity = Vector2.zero;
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
