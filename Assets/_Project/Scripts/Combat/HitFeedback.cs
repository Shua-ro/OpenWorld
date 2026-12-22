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
    Coroutine flashRoutine, hopRoutine;

    void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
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

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());

        // Push and hop both 0 = flash only (e.g. the player, who has its own knockback).
        if (pushDistance <= 0f && hopHeight <= 0f) return;

        Vector2 away = hitFrom.HasValue ? (Vector2)transform.position - hitFrom.Value : Vector2.zero;
        if (hopRoutine != null) StopCoroutine(hopRoutine);
        hopRoutine = StartCoroutine(Hop(away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.zero));
    }

    /// <summary>Drop a flash that is still showing (the game may be about to pause).</summary>
    public void Cancel()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = null;
        ResetVisuals();
    }

    IEnumerator Flash()
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = baseColors[i] * flashColor;

        yield return new WaitForSeconds(flashTime);
        ResetVisuals();
        flashRoutine = null;
    }

    IEnumerator Hop(Vector2 away)
    {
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
            Vector2 push = away * pushDistance * (1f - (1f - p) * (1f - p));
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
            if (renderers[i] != null) renderers[i].color = baseColors[i];
    }
}
