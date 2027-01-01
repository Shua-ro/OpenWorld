using UnityEngine;

/// <summary>
/// Elite enemies: 1 ordinary enemy in <see cref="OneIn"/> has a twist (fast, explodes or shielded), more life and EXP and a mana stone
/// on top. Numbers and who gets which; the look and what a twist does are in <see cref="Elite"/>.
/// </summary>
public static class Elites
{
    public enum Twist { None, Fast, Burst, Shield }

    public const int OneIn = 60, Exp = 3, ShieldHits = 5;
    public const float Life = 2.5f, DStone = 5f;           // DStone in percent
    public const float Speed = 2.2f, Pause = 0.6f;         // Fast
    public const float Fuse = 1f, BurstDamage = 1.5f, BurstPush = 9f;
    public static readonly Vector2 BurstArea = new(1.6f, 1.05f); // half size, in tiles

    /// <summary>This visit's number: the same again when he comes back through the town portal.</summary>
    public static int Seed;

    public static Color Colour(Twist twist) => twist switch
    {
        Twist.Fast => new Color32(190, 255, 90, 255),
        Twist.Burst => new Color32(255, 110, 40, 255),
        _ => new Color32(150, 215, 255, 255),
    };

    /// <summary>Always the same answer for the same two.</summary>
    public static Twist Of(int seed, string key)
    {
        unchecked
        {
            // Not string.GetHashCode, and not without the mix at the end: both give wrong shares.
            uint v = 2166136261;
            foreach (char c in seed + " " + key) v = (v ^ c) * 16777619;
            v ^= v >> 16; v *= 0x85ebca6b; v ^= v >> 13; v *= 0xc2b2ae35; v ^= v >> 16;
            return v % OneIn != 0 ? Twist.None : (Twist)(1 + v / OneIn % 3);
        }
    }

    /// <summary>Never a boss, one that drops nothing, or one of a story group (the clearing's lesson slimes).</summary>
    public static bool CanBe(Enemy e) =>
        e.data != null && !e.data.isBoss && !e.data.dropsNothing && e.GetComponentInParent<EnemyGroup>(true) == null;
}
