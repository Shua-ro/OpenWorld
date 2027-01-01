using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Puts items into the world. An item keeps its rarity and lines on the ground.</summary>
public static class ItemDropper
{
    public const float DropDistance = 1.5f;

    /// <summary>How far apart things land: an ordinary enemy's, and a boss's (room for every name).</summary>
    public static readonly Vector2 Close = new Vector2(1.2f, 0.9f), Wide = new Vector2(3.6f, 1.6f);

    /// <summary>This exact item, lying at a place in the current zone. Null if there is no such item.</summary>
    public static ItemPickup Spawn(Item item, Vector3 at, int count = 1)
    {
        if (item == null) return null;
        GameObject prefab = ItemLookup.FindPrefab(item.itemName);
        if (prefab == null)
        {
            Debug.LogWarning($"No prefab in Resources/Items for '{item.itemName}', so it can't be dropped.");
            return null;
        }
        var pickup = Object.Instantiate(prefab, at, Quaternion.identity).GetComponentInChildren<ItemPickup>(true);
        pickup.item = item;
        pickup.count = Mathf.Max(1, count);
        pickup.Dropped = true;
        return pickup;
    }

    /// <summary>
    /// Lets loot fly out of an enemy: the first item lands right there, the rest around it, each on free floor the hero can reach.
    /// <paramref name="inside"/>: only within this area. <paramref name="hidden"/>: already there and saved, but unseen until <see cref="Show"/>.
    /// </summary>
    public static List<ItemPickup> Scatter(List<Loot.Found> loot, Vector2 from, Vector2 apart, Rect? inside = null, bool hidden = false)
    {
        var made = new List<ItemPickup>();
        if (loot.Count == 0) return made;
        var taken = Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include).Where(p => !p.IsTaken).Select(p => (Vector2)p.Home).ToList();
        Vector2 middle = FreeNear(from, inside);
        var spots = SpotsAround(middle, apart).Where(s => inside == null || inside.Value.Contains(s)).ToList();

        foreach (var found in loot)
        {
            // Nothing free (very unlikely): on top of each other in the middle.
            int pick = spots.FindIndex(s => taken.All(t => Mathf.Abs(t.x - s.x) > apart.x * 0.45f || Mathf.Abs(t.y - s.y) > apart.y * 0.6f) && CanLieAt(middle, s));
            Vector2 at = pick >= 0 ? spots[pick] : middle;
            if (pick >= 0) spots.RemoveRange(0, pick + 1); // the ones before it were no good either
            var pickup = Spawn(found.item, at, found.count);
            if (pickup == null) continue;
            taken.Add(at);
            made.Add(pickup);
            if (hidden) pickup.gameObject.SetActive(false);
            else pickup.HopFrom(from);
        }
        return made;
    }

    /// <summary>The nearest free floor to there that is this far from everything that lies about, also from hidden loot.</summary>
    public static Vector2 ClearSpot(Vector2 from, Rect inside, float clear)
    {
        var taken = Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include).Where(p => !p.IsTaken).Select(p => (Vector2)p.Home).ToList();
        Vector2 middle = FreeNear(from, inside);
        foreach (Vector2 spot in SpotsAround(middle, new Vector2(0.8f, 0.7f)))
            if (inside.Contains(spot) && CanLieAt(middle, spot) && taken.All(t => Vector2.Distance(t, spot) >= clear)) return spot;
        return middle;
    }

    /// <summary>Hidden loot flies out now.</summary>
    public static void Show(List<ItemPickup> loot, Vector2 from)
    {
        foreach (var pickup in loot)
        {
            if (pickup == null) continue;
            pickup.gameObject.SetActive(true);
            pickup.HopFrom(from);
        }
    }

    // An enemy can die half inside a wall or outside the area: from there, step towards the hero (or the area's middle).
    static Vector2 FreeNear(Vector2 from, Rect? inside)
    {
        Vector2 goal = inside.HasValue ? inside.Value.center : Player.Instance != null ? (Vector2)Player.Instance.transform.position : from;
        for (int i = 0; i < 40; i++)
        {
            if ((inside == null || inside.Value.Contains(from)) && Zones.IsFree(from)) return from;
            if (from == goal) break;
            from = Vector2.MoveTowards(from, goal, 0.25f);
        }
        return goal;
    }

    // The middle, then rings around it. Every second row is shifted by half, so names fit between each other.
    static IEnumerable<Vector2> SpotsAround(Vector2 middle, Vector2 apart)
    {
        var spots = new List<(Vector2 at, float far)>();
        for (int row = -4; row <= 4; row++)
            for (int column = -4; column <= 4; column++)
            {
                float x = column + (row % 2 != 0 ? 0.5f : 0f);
                spots.Add((middle + new Vector2(x * apart.x, row * apart.y), x * x + row * row + (row < 0 ? 0.01f : 0f)));
            }
        return spots.OrderBy(s => s.far).Select(s => s.at);
    }

    // F on an altar opens the map, so nothing may lie on one.
    static bool CanLieAt(Vector2 from, Vector2 at) => at == from ? !Waypoint.Covers(at) : !IsBlocked(from, at) && !Waypoint.Covers(at);

    /// <summary>Returns false (and drops nothing) if there is a wall there: it could never be picked up again.</summary>
    public static bool DropInFrontOfPlayer(Item item)
    {
        Player player = Player.Instance;
        if (item == null || player == null) return false;

        Vector2 facing = player.Movement != null ? player.Movement.lastDirection : Vector2.down;
        Vector2 from = player.transform.position, to = from + facing * DropDistance;
        if (Waypoint.Covers(to)) to = BesideStone(from, facing);
        if (Waypoint.Covers(to) || IsBlocked(from, to))
        {
            FloatingText.Show(from + new Vector2(0f, 1.1f), "No room to drop it", new Color32(220, 220, 225, 255));
            Sfx.Play(Sound.Refused);
            return false;
        }
        return Spawn(item, new Vector3(to.x, to.y, player.transform.position.z));
    }

    /// <summary>Thrown out of the bag, or what it can't take back: at the hero's feet, or beside the warp stone he stands on.</summary>
    public static ItemPickup DropAtFeet(Item item, int count)
    {
        Vector3 at = Player.Instance.transform.position;
        if (Waypoint.Covers(at))
        {
            Vector2 beside = BesideStone(at, Player.Instance.Movement.lastDirection);
            at = new Vector3(beside.x, beside.y, at.z);
        }
        ItemPickup pickup = Spawn(item, at, count);
        if (pickup != null) pickup.PutDown = true;
        return pickup;
    }

    // On a stone an item could only be taken from outside it (F is the stone's). The nearest ground he can walk to
    // that is clear of it, with a little room to spare, the way he faces first. None: where he stands.
    static Vector2 BesideStone(Vector2 hero, Vector2 facing)
    {
        float first = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        for (float far = 0.5f; far <= 5f; far += 0.25f)
            for (int i = 0; i < 24; i++)
            {
                float turn = first + (i % 2 == 0 ? i : -i - 1) * 7.5f;
                Vector2 at = hero + (Vector2)(Quaternion.Euler(0f, 0f, turn) * Vector2.right) * far;
                if (!ClearOfStones(at) || IsBlocked(hero, at)) continue;
                return at;
            }
        return hero;
    }

    static bool ClearOfStones(Vector2 at)
    {
        const float Room = 0.3f;
        return !Waypoint.Covers(at) && !Waypoint.Covers(at + Vector2.up * Room) && !Waypoint.Covers(at + Vector2.down * Room)
            && !Waypoint.Covers(at + Vector2.left * Room) && !Waypoint.Covers(at + Vector2.right * Room);
    }

    internal static bool IsBlocked(Vector2 from, Vector2 to)
    {
        foreach (var hit in Physics2D.LinecastAll(from, to))
            if (Zones.IsSolid(hit.collider)) return true;
        return !Zones.IsFree(to);
    }
}
