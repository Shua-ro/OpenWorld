using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable afterimage ("ghost") trail: while playing, it leaves fading copies
/// of the sprite behind, the classic dash effect. Works on anything with a
/// SpriteRenderer (player dash now, enemy lunges later).
///
///   trail.Play(0.25f);   // leave ghosts for 0.25 seconds
///
/// Ghosts are pooled, so nothing is created or destroyed during play.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AfterimageTrail : MonoBehaviour
{
    [Tooltip("Seconds between ghosts.")]
    public float spawnInterval = 0.035f;
    [Tooltip("How long each ghost takes to fade out.")]
    public float fadeTime = 0.22f;
    [Tooltip("Ghost colour. Alpha is how see-through the first ghost is.")]
    public Color tint = new Color(0.55f, 0.85f, 1f, 0.6f);

    class Ghost { public SpriteRenderer renderer; public float age; }

    SpriteRenderer source;
    readonly List<Ghost> ghosts = new List<Ghost>();
    Transform pool;
    float playTimer, spawnTimer;

    void Awake()
    {
        source = GetComponent<SpriteRenderer>();
        EnsurePool();
    }

    // Ghosts live outside the character so they stay where they were left.
    // Rebuilt if a scene change (e.g. entering the dungeon) destroyed it.
    void EnsurePool()
    {
        if (pool != null) return;
        ghosts.Clear();
        pool = new GameObject(name + " Afterimages").transform;
    }

    void OnDestroy()
    {
        if (pool != null) Destroy(pool.gameObject);
    }

    /// <summary>Leave a trail for this many seconds (spawns one ghost right away).</summary>
    public void Play(float seconds)
    {
        playTimer = Mathf.Max(playTimer, seconds);
        spawnTimer = 0f;
    }

    public void Stop() => playTimer = 0f;

    /// <summary>Stop and remove the ghosts already left behind.</summary>
    public void Clear()
    {
        Stop();
        foreach (var g in ghosts) if (g.renderer != null) g.renderer.enabled = false;
    }

    void LateUpdate()
    {
        if (playTimer > 0f)
        {
            playTimer -= Time.deltaTime;
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                Spawn();
                spawnTimer = spawnInterval;
            }
        }

        if (pool == null) { ghosts.Clear(); return; }
        foreach (var g in ghosts)
        {
            if (!g.renderer.enabled) continue;
            g.age += Time.deltaTime;
            float left = 1f - g.age / fadeTime;
            if (left <= 0f) { g.renderer.enabled = false; continue; }

            Color c = tint;
            c.a = tint.a * left;
            g.renderer.color = c;
        }
    }

    void Spawn()
    {
        if (source.sprite == null) return;
        EnsurePool();

        Ghost g = ghosts.Find(x => !x.renderer.enabled);
        if (g == null)
        {
            var go = new GameObject("Afterimage");
            go.transform.SetParent(pool, false);
            g = new Ghost { renderer = go.AddComponent<SpriteRenderer>() };
            ghosts.Add(g);
        }

        SpriteRenderer r = g.renderer;
        r.sprite = source.sprite;
        r.flipX = source.flipX;
        r.flipY = source.flipY;
        r.sortingLayerID = source.sortingLayerID;
        r.sortingOrder = source.sortingOrder - 1; // behind the character
        r.sharedMaterial = source.sharedMaterial;
        r.color = tint;
        r.enabled = true;

        Transform t = r.transform;
        t.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        t.localScale = source.transform.lossyScale;
        g.age = 0f;
    }
}
