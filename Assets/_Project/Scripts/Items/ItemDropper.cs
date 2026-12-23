using UnityEngine;

/// <summary>Puts items into the world. An item keeps its rarity and lines on the ground.</summary>
public static class ItemDropper
{
    public const float DropDistance = 1.5f;

    /// <summary>This exact item, lying at a place in the current zone. False if it has no prefab in the Item Database.</summary>
    public static bool Spawn(Item item, Vector3 at)
    {
        if (item == null) return false;
        GameObject prefab = ItemLookup.FindPrefab(item.itemName);
        if (prefab == null)
        {
            Debug.LogWarning($"No prefab in the hotbar's Item Database for '{item.itemName}', so it can't be dropped.");
            return false;
        }
        Object.Instantiate(prefab, at, Quaternion.identity).GetComponentInChildren<ItemPickup>(true).item = item;
        return true;
    }

    /// <summary>Returns false (and drops nothing) if there is a wall there: it could never be picked up again.</summary>
    public static bool DropInFrontOfPlayer(Item item)
    {
        Player player = Player.Instance;
        if (item == null || player == null) return false;

        Vector2 facing = player.Movement != null ? player.Movement.lastDirection : Vector2.down;
        Vector2 from = player.transform.position, to = from + facing * DropDistance;
        if (IsBlocked(from, to))
        {
            FloatingText.Show(from + new Vector2(0f, 1.1f), "No room to drop it", new Color32(220, 220, 225, 255));
            Sfx.Play(Sound.Refused);
            return false;
        }
        return Spawn(item, new Vector3(to.x, to.y, player.transform.position.z));
    }

    static bool IsBlocked(Vector2 from, Vector2 to)
    {
        foreach (var hit in Physics2D.LinecastAll(from, to))
            if (Zones.IsSolid(hit.collider)) return true;
        return !Zones.IsFree(to);
    }
}
