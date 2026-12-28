using UnityEngine;

/// <summary>
/// A way through a wall into another zone (a house in town and its room): he walks against it and is on the other side.
/// Zones.Travel(zone, "name of the door there") brings him out at that door's <see cref="arriveSpot"/>, his back to it.
/// Shut during story scenes, and until <see cref="opensWith"/> is set.
/// </summary>
public class Door : MonoBehaviour, IClickable
{
    [Tooltip("The zone behind it, and the door there (empty = its SpawnPoint).")]
    public string zone, arriveAt;
    [Tooltip("Where his feet must be, in the world.")]
    public Rect step;
    [Tooltip("The way through it: he must look there, so nobody walks in by passing by.")]
    public Vector2 way = Vector2.up;
    [Tooltip("Where he comes out (his root). Outside of the step above.")]
    public Vector2 arriveSpot;
    [Tooltip("Story flag. Empty = always open.")]
    public string opensWith;
    [Tooltip("Seen from inside (may be empty).")]
    public TownRoom room;
    [Tooltip("No sound of a door: stairs.")]
    public bool quiet;

    const float Feet = 0.4375f; // under his root, at size 1

    /// <summary>Where a quest's arrow points when what it wants is behind this door.</summary>
    public Vector2 Tip => step.center + new Vector2(0f, way.y > 0f ? 1.7f : 0.6f);

    public bool IsShut => !string.IsNullOrEmpty(opensWith) && !StoryFlags.Has(opensWith);

    /// <summary>He walks against it, shut or not.</summary>
    public bool HeroIsAtIt => Player.Instance != null && Player.Instance.Movement.lastDirection == way
        && step.Contains(Player.Instance.transform.position + Vector3.down * (Feet * Player.Instance.transform.localScale.y));

    static Vector2 HisFeet => Player.Instance.transform.position + Vector3.down * (Feet * Player.Instance.transform.localScale.y);

    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    // Shut too: then its scene says so.
    bool IClickable.CanClick => Player.Instance != null && !StoryScene.Running;
    bool IClickable.IsUnder(Vector2 point) => Mathf.Abs(point.x - step.center.x) < Mathf.Max(0.6f, step.width / 2f) && point.y > step.yMin - 0.2f && point.y < step.yMax + (way.y > 0f ? 1.6f : 0.2f);
    Vector2 IClickable.Spot => Clickables.OverFeet(step.center);
    bool IClickable.InReach => step.Contains(HisFeet);
    void IClickable.Use() => Player.Instance.Movement.Face(way);

    void Update()
    {
        if (Zones.Travelling || GamePause.IsPaused || StoryScene.Running || RespawnManager.IsDying || IsShut || !HeroIsAtIt) return;
        if (room != null) room.DoorIsOpen = true;
        if (!quiet) Sfx.Play(Sound.Door);
        enabled = false; // this zone is on its way out
        Zones.Travel(zone, arriveAt);
    }

    void OnDrawGizmos() => Gizmos.DrawWireCube(step.center, step.size);
}
