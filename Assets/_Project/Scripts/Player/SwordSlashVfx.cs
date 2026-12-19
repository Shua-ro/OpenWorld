using UnityEngine;

/// <summary>
/// The slash effect drawn in front of the player when swinging. It points
/// exactly at the aim angle (any direction, not just 4), and every other swing
/// is mirrored so consecutive swings sweep back and forth.
///
/// Plain C# helper owned by PlayerMovement: it creates its own child object,
/// so nothing needs to be set up in the scene except the frames.
/// </summary>
public class SwordSlashVfx
{
    // The Crescent art is drawn pointing up (90 degrees); rotate from there.
    const float ArtFacingAngle = 90f;

    readonly SpriteRenderer renderer;
    Sprite[] frames;
    float duration, elapsed;
    bool playing, flipNext;

    public SwordSlashVfx(Transform owner, SpriteRenderer ownerRenderer)
    {
        var go = new GameObject("SlashVFX");
        go.transform.SetParent(owner, false);
        renderer = go.AddComponent<SpriteRenderer>();
        renderer.enabled = false;

        if (ownerRenderer != null)
        {
            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = ownerRenderer.sortingOrder + 1; // draw over the player
        }
    }

    /// <summary>Play the slash along <paramref name="direction"/>, spread over <paramref name="seconds"/>.</summary>
    public void Play(Sprite[] slashFrames, Vector2 direction, float distance, float seconds)
    {
        if (slashFrames == null || slashFrames.Length == 0 || direction == Vector2.zero) return;

        frames = slashFrames;
        duration = Mathf.Max(seconds, 0.01f);
        elapsed = 0f;
        playing = true;

        direction.Normalize();
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Transform t = renderer.transform;
        t.localPosition = direction * distance;
        t.localRotation = Quaternion.Euler(0f, 0f, angle - ArtFacingAngle);

        // Alternate the sweep direction every swing.
        renderer.flipX = flipNext; // mirror sideways (the art points up)
        flipNext = !flipNext;

        renderer.sprite = frames[0];
        renderer.enabled = true;
    }

    public void Tick(float dt)
    {
        if (!playing) return;

        elapsed += dt;
        if (elapsed >= duration)
        {
            Stop();
            return;
        }

        int index = Mathf.Min(frames.Length - 1, (int)(elapsed / duration * frames.Length));
        renderer.sprite = frames[index];
    }

    public void Stop()
    {
        playing = false;
        renderer.enabled = false;
    }
}
