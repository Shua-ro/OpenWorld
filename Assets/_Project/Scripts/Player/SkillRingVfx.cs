using UnityEngine;

/// <summary>
/// A short pixel ring that expands around the player (Riposte, Unbroken).
/// Drawn in code like SwordSlashVfx. Plain C# helper owned by PlayerSkills.
/// </summary>
public class SkillRingVfx
{
    const int Size = 132;          // texture size in pixels (about 4 units at 32 PPU)
    const float PixelsPerUnit = 32f;
    const float Duration = 0.3f;

    readonly SpriteRenderer renderer;
    readonly Texture2D texture;
    readonly Color32[] pixels = new Color32[Size * Size];

    Color32 color;
    float radius, elapsed;
    bool playing;

    public SkillRingVfx(Transform owner, SpriteRenderer ownerRenderer)
    {
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "SkillRingVFX",
        };

        var go = new GameObject("SkillRingVFX");
        go.transform.SetParent(owner, false);
        Vector3 scale = owner.lossyScale; // cancel the player's scale: the ring shows the real reach
        go.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
        renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        renderer.enabled = false;
        Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlit != null) renderer.sharedMaterial = new Material(unlit);

        if (ownerRenderer != null)
        {
            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = ownerRenderer.sortingOrder + 1;
        }
    }

    /// <summary>Expand out to <paramref name="units"/> and fade.</summary>
    public void Play(Color ringColor, float units)
    {
        color = ringColor;
        radius = Mathf.Min(units * PixelsPerUnit, Size / 2f - 1f);
        elapsed = 0f;
        playing = true;
        Draw(0f);
        renderer.enabled = true;
    }

    public void Tick(float dt)
    {
        if (!playing) return;

        elapsed += dt;
        float progress = elapsed / Duration;
        if (progress >= 1f) Stop();
        else Draw(progress);
    }

    public void Stop()
    {
        playing = false;
        renderer.enabled = false;
    }

    void Draw(float progress)
    {
        float left = 1f - progress;
        float outer = radius * (1f - left * left * 0.8f); // ease-out, from a fifth of the way
        float width = Mathf.Lerp(4f, 2f, progress);
        byte alpha = (byte)(255 * (progress < 0.5f ? 1f : (1f - progress) * 2f));

        float half = Size / 2f;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color32 c = default;
                if (r <= outer && r > outer - width)
                {
                    c = color;
                    c.a = alpha;
                }
                pixels[y * Size + x] = c;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }
}
