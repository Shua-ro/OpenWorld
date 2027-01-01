using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A slime that breathes, blinks and squashes when hit. Draws over what the Animator chose, with the pictures of
/// Resources/SlimeLife/&lt;sheet name&gt;_Life (cells of 32; rows as in the slime's own sheet; columns rest, sunk, raised,
/// blink, hit, rebound). HitFeedback adds it to whatever has such a sheet.
/// </summary>
[DefaultExecutionOrder(100)]
public class SlimeLife : MonoBehaviour
{
    const int Cell = 32, Columns = 6;
    static readonly int[] Breath = { 0, 1, 0, 2 };
    static readonly Dictionary<Texture2D, Sprite[]> sheets = new();

    SpriteRenderer picture;
    Health health;
    Sprite source, shown; // the Animator's picture, and ours over it
    Vector3 lastSpot;
    float stillFor, hitAt = -10f, phase;

    // Play without a domain reload keeps statics, but the pictures made in the last one are gone.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => sheets.Clear();

    /// <summary>A special slime is in an attack: its own pictures stay.</summary>
    public bool Busy;
    /// <summary>Its eyes stay shut (dizzy).</summary>
    public bool Shut;

    public static SlimeLife For(GameObject owner, SpriteRenderer picture)
    {
        if (picture == null || Frames(picture.sprite) == null) return null;
        var life = owner.AddComponent<SlimeLife>();
        life.picture = picture;
        life.health = owner.GetComponent<Health>();
        life.phase = Random.value * 8f; // or the pack breathes as one
        life.lastSpot = owner.transform.position;
        return life;
    }

    static Sprite[] Frames(Sprite of)
    {
        if (of == null) return null;
        Texture2D sheet = of.texture;
        if (sheets.TryGetValue(sheet, out var frames)) return frames;
        var life = Resources.Load<Texture2D>("SlimeLife/" + sheet.name + "_Life");
        if (life != null)
        {
            frames = new Sprite[life.height / Cell * Columns];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(life, new Rect(i % Columns * Cell, life.height - (i / Columns + 1) * Cell, Cell, Cell),
                    new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
        }
        return sheets[sheet] = frames;
    }

    public void Hit() => hitAt = Time.time; // the game clock: the flat picture holds through the freeze

    void LateUpdate()
    {
        if (picture.sprite != shown) source = picture.sprite;
        stillFor = (transform.position - lastSpot).sqrMagnitude > 0.000001f ? 0f : stillFor + Time.deltaTime;
        lastSpot = transform.position;

        var frames = Frames(source);
        if (frames == null || health.IsDead) return;

        float since = Time.time - hitAt;
        int column;
        if (since < 0.04f) column = 4;
        else if (since < 0.12f) column = 5;
        else if (since < 0.2f) column = 1;
        else if (Busy)
        {
            if (picture.sprite == shown) picture.sprite = source;
            return;
        }
        else if (Shut) column = 3;
        else if (stillFor > 0.15f)
        {
            float now = Time.time + phase;
            column = now % 4.3f < 0.12f ? 3 : Breath[(int)(now * 4f) % Breath.Length];
        }
        else
        {
            if (picture.sprite == shown) picture.sprite = source; // walking again
            return;
        }

        int row = (int)(source.texture.height - source.rect.yMax) / Cell;
        int index = row * Columns + column;
        if (index < 0 || index >= frames.Length) return;
        picture.sprite = shown = frames[index];
    }
}
