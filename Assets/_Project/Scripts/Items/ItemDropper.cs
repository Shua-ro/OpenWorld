using UnityEngine;

/// <summary>
/// Spawns an item back into the world in front of the player.
/// Shared by the hotbar, inventory and crafting grid (each used to have its own copy).
/// </summary>
public static class ItemDropper
{
    public const float DropDistance = 1.5f;

    /// <summary>Returns false (and drops nothing) if there is no world prefab for this item.</summary>
    public static bool DropInFrontOfPlayer(Item item)
    {
        if (item == null) return false;

        GameObject prefab = ItemLookup.FindPrefab(item.itemName);
        if (prefab == null)
        {
            Debug.LogWarning($"No prefab in the hotbar's Item Database for '{item.itemName}', so it can't be dropped.");
            return false;
        }

        Player player = Player.Instance;
        if (player == null) return false;

        Vector2 facing = player.Movement != null ? player.Movement.lastDirection : Vector2.down;
        Vector3 position = player.transform.position + (Vector3)(facing * DropDistance);
        Object.Instantiate(prefab, position, Quaternion.identity);
        return true;
    }
}
