using UnityEngine;

/// <summary>
/// The sword slash effect, drawn in code as pixel art: a crescent arc that
/// sweeps across the aim direction (any angle) and
/// fades out. The blade end is fat and bright, with a thin trail behind it.
/// Up and down, every other swing sweeps the opposite way; to the sides it always sweeps down, like the sword.
///
/// Drawn straight into a small texture each frame instead of rotating a
/// sprite, so it stays pixel-sharp at every angle. Plain C# helper owned by
/// PlayerMovement; it creates its own child object.
/// </summary>
public class SwordSlashVfx
{
    readonly int Size; // texture size in pixels (64 = 2 units at 32 PPU)
    const float PixelsPerUnit = 32f;

    // Shape, in pixels / degrees.
    public float outerRadius = 27f;
    public float thickness = 11f;
    public float arcDegrees = 165f;

    readonly SpriteRenderer renderer;
    readonly Texture2D texture;
    readonly Color32[] pixels;

    float duration, elapsed;
    bool playing, reverse;
    float centerAngle;
    float radius, width; // of the slash being shown
    Color32 body, rim, inner, highlight;

    public SwordSlashVfx(Transform owner, SpriteRenderer ownerRenderer, int size = 64)
    {
        Size = size;
        pixels = new Color32[size * size];
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "SlashVFX",
        };

        var go = new GameObject("SlashVFX");
        go.transform.SetParent(owner, false);
        renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        renderer.enabled = false;

        if (ownerRenderer != null)
        {
            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = ownerRenderer.sortingOrder + 2; // over the player and the sword
        }
    }

    /// <summary>Sweep a slash across <paramref name="direction"/> over <paramref name="seconds"/>.</summary>
    public void Play(Vector2 direction, Color color, float seconds, bool heavy = false)
    {
        if (direction == Vector2.zero) return;

        centerAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        radius = heavy ? Mathf.Min(outerRadius + 4f, Size / 2f - 1f) : outerRadius;
        width = heavy ? thickness + 4f : thickness;
        Recolor(heavy ? Color.Lerp(color, Color.white, 0.5f) : color);

        // To the sides the hero always cuts downward (same split as PlayerMovement.ToFacing), otherwise it alternates.
        reverse = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) ? direction.x > 0f : !reverse;
        duration = Mathf.Max(seconds, 0.01f);
        elapsed = 0f;
        playing = true;

        Draw(0f);
        renderer.enabled = true;
    }

    /// <summary>Changes the colour, also of a slash already showing (from the next Tick).</summary>
    public void Recolor(Color color)
    {
        body = color;
        rim = Color.Lerp(color, Color.white, 0.55f);
        inner = Color.Lerp(color, Color.black, 0.3f);
        highlight = Color.Lerp(color, Color.white, 0.85f);
    }

    public void Tick(float dt)
    {
        if (!playing) return;

        elapsed += dt;
        float progress = elapsed / duration;
        if (progress >= 1f)
        {
            Stop();
            return;
        }
        Draw(progress);
    }

    public void Stop()
    {
        playing = false;
        renderer.enabled = false;
    }

    /// <summary>Draws the arc at a point in the swing (0 = start, 1 = end).</summary>
    void Draw(float progress)
    {
        // The leading edge races across quickly; the tail follows, so the arc
        // grows, then shrinks away behind the blade.
        float h = 1f - Mathf.Clamp01(progress / 0.55f);
        float head = 1f - h * h; // ease-out
        float tail = Mathf.Clamp01((progress - 0.3f) / 0.7f);
        float span = Mathf.Max(head - tail, 0.0001f);
        byte alpha = (byte)(255 * (progress < 0.75f ? 1f : 1f - (progress - 0.75f) / 0.25f));

        float half = Size / 2f;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                pixels[i] = default;

                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > radius || r < radius - width) continue;

                // Position along the arc: 0 at the start of the sweep, 1 at the end.
                float a = Mathf.DeltaAngle(centerAngle, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                float s = a / arcDegrees + 0.5f;
                if (reverse) s = 1f - s;
                if (s < tail || s > head) continue;

                // Blade-led smear: fat near the leading edge (where the blade is),
                // thinning into a trail behind it, with a short pointed tip in front.
                float along = (s - tail) / span; // 0 = end of the trail, 1 = blade
                float shape = Mathf.Pow(along, 0.8f) * Mathf.Min(1f, (1f - along) * 7f + 0.15f);
                float localThickness = Mathf.Max(1f, width * shape);
                float depth = radius - r; // 0 at the outer edge
                if (depth > localThickness) continue;

                Color32 c =
                    depth < 2f && along > 0.45f ? highlight :           // bright cutting edge
                    depth < 1.5f ? rim :
                    along < 0.3f || depth > localThickness - 1.5f ? inner : // fading trail / inner shade
                    body;
                c.a = alpha;
                pixels[i] = c;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }
}
