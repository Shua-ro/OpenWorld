using System.Collections.Generic;
using UnityEngine;

/// <summary>Small effects drawn pixel by pixel from a pool: the star where a hit lands and the dust under the hero's feet.</summary>
public class PixelFx : MonoBehaviour
{
    const float Pixel = 1f / 32f, Tick = 0.02f;
    static readonly Color32 White = new(255, 250, 225, 255), Gold = new(250, 196, 84, 255);
    /// <summary>Dust on the three grounds, from the first picture to the last.</summary>
    public static readonly Color32[] Grass = { new(196, 203, 128, 255), new(184, 193, 112, 255), new(164, 176, 90, 255), new(150, 164, 76, 255) };
    public static readonly Color32[] Earth = { new(208, 180, 132, 255), new(194, 165, 117, 255), new(178, 148, 102, 255), new(162, 132, 90, 255) };
    public static readonly Color32[] Stone = { new(190, 188, 180, 255), new(172, 170, 164, 255), new(152, 150, 146, 255), new(134, 132, 130, 255) };
    // along the way back, down, two pixels big
    static readonly (int back, int down, bool big)[] Bits = { (0, 0, true), (3, 0, true), (2, -1, false), (1, -2, false), (5, -1, false) };

    struct Effect { public Vector2 at, back; public float born; public Color32[] dust; } // no dust = a star

    static PixelFx instance;
    static Sprite pixel;
    readonly List<Effect> effects = new();
    readonly List<SpriteRenderer> dots = new();
    int used;

    static void Add(Effect effect)
    {
        if (instance == null) instance = new GameObject("PixelFx").AddComponent<PixelFx>();
        effect.born = Time.time;
        instance.effects.Add(effect);
    }

    public static void Star(Vector2 at) => Add(new Effect { at = at });

    /// <summary>A puff behind the foot that lands. walking = the way he goes.</summary>
    public static void Dust(Vector2 feet, Vector2 walking, Color32[] ground)
    {
        Vector2 back = -walking.normalized;
        Add(new Effect { at = feet + back * (6 * Pixel), back = back, dust = ground });
    }

    void LateUpdate()
    {
        used = 0;
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            int tick = (int)((Time.time - effects[i].born) / Tick);
            if (tick >= (effects[i].dust == null ? 6 : 16)) effects.RemoveAt(i);
            else if (effects[i].dust == null) DrawStar(effects[i].at, tick);
            else DrawDust(effects[i], tick / 4);
        }
        for (int i = used; i < dots.Count; i++) dots[i].enabled = false;
    }

    void DrawStar(Vector2 at, int tick)
    {
        int reach = 5 + tick / 2;
        for (int i = 0; i <= reach; i++)
        {
            if (tick >= 3 && i < reach - 1) continue; // then only its points
            Color32 colour = i < 2 && tick < 3 ? White : Gold;
            Dot(at, i, 0, colour); Dot(at, -i, 0, colour); Dot(at, 0, i, colour); Dot(at, 0, -i, colour);
            if (i > reach / 2) continue;
            Dot(at, i, i, White); Dot(at, -i, i, White); Dot(at, i, -i, White); Dot(at, -i, -i, White);
        }
    }

    void DrawDust(Effect e, int picture)
    {
        bool sideways = Mathf.Abs(e.back.x) >= Mathf.Abs(e.back.y);
        for (int i = 0; i < Bits.Length; i++)
        {
            var (back, down, big) = Bits[i];
            if (picture == 3 && (back + down) % 2 != 0) continue;
            int far = picture + back, up = 1 - down + picture;
            // walking up or down, the bits spread left and right instead of lying behind each other
            Vector2 offset = sideways ? new Vector2(Mathf.Sign(e.back.x) * far, up)
                : new Vector2((i % 2 == 0 ? 1 : -1) * far, up + Mathf.Sign(e.back.y) * picture);
            Dot(e.at, offset.x, offset.y, e.dust[picture], big && picture < 3 ? 2 : 1);
        }
    }

    void Dot(Vector2 at, float x, float y, Color32 colour, int size = 1)
    {
        if (pixel == null) pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero, 128f); // 1 game pixel
        if (used == dots.Count)
        {
            var dot = new GameObject("Dot").AddComponent<SpriteRenderer>();
            dot.transform.SetParent(transform, false);
            dot.sprite = pixel;
            dot.sortingLayerName = "Players";
            dot.sortingOrder = 125;
            dots.Add(dot);
        }
        var r = dots[used++];
        r.enabled = true;
        r.color = colour;
        r.transform.localScale = Vector3.one * size;
        r.transform.position = new Vector3((Mathf.Floor(at.x / Pixel) + x) * Pixel, (Mathf.Floor(at.y / Pixel) + y) * Pixel);
    }
}
