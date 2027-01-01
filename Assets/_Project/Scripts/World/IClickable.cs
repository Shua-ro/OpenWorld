using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something the hero walks to and uses when it is clicked in Mouse mode (<see cref="MouseWalk"/>): a chest, a person, an altar...
/// Add it to <see cref="Clickables"/> in OnEnable and take it out in OnDisable. Use does the same as the Use key beside it.
/// </summary>
public interface IClickable
{
    /// <summary>It would answer now.</summary>
    bool CanClick { get; }
    bool IsUnder(Vector2 point);
    /// <summary>The middle of his body goes here, or as near as it can.</summary>
    Vector2 Spot { get; }
    /// <summary>He can use it from where he stands.</summary>
    bool InReach { get; }
    void Use();
}

public static class Clickables
{
    static readonly List<IClickable> all = new();

    public static void Add(IClickable one) { if (!all.Contains(one)) all.Add(one); }
    public static void Remove(IClickable one) => all.Remove(one);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => all.Clear();

    /// <summary>What lies under the pointer, or null. Of several an item first (it is the smallest), then the nearest.</summary>
    public static IClickable At(Vector2 point)
    {
        IClickable named = LootNames.ItemAt(point); // a name wins over what is behind it
        if (named != null) return named;
        IClickable best = null;
        float nearest = float.MaxValue;
        foreach (var one in all)
        {
            if (!one.CanClick || !one.IsUnder(point)) continue;
            float far = Vector2.Distance(one.Spot, point) - (one is ItemPickup ? 100f : 0f);
            if (far < nearest) (best, nearest) = (one, far);
        }
        return best;
    }

    const float FeetUnder = 0.4375f, BodyUnder = 0.19f; // under his root, at size 1

    /// <summary>Where the middle of his body is when his feet stand there.</summary>
    public static Vector2 OverFeet(Vector2 feet) => feet + Vector2.up * ((FeetUnder - BodyUnder) * (Player.Instance != null ? Player.Instance.transform.localScale.y : 1f));

    /// <summary>A picture that stands on this spot.</summary>
    public static bool Standing(Vector2 point, Vector2 foot, float halfWidth, float height) =>
        Mathf.Abs(point.x - foot.x) < halfWidth && point.y > foot.y - 0.3f && point.y < foot.y + height;
}
