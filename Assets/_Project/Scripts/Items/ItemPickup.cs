using UnityEngine;

/// <summary>
/// Put on an item lying in the world (tag "Item"). PlayerInteractor picks it up
/// and adds <see cref="item"/> to the hotbar.
/// </summary>
public class ItemPickup : MonoBehaviour
{
    public Item item;
}
