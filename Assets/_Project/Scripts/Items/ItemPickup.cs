using UnityEngine;

/// <summary>
/// Put on an item lying in the world (tag "Item"). PlayerInteractor picks it up
/// and adds <see cref="item"/> to the hotbar.
/// </summary>
public class ItemPickup : MonoBehaviour
{
    public Item item;
    [Tooltip("For something there is only one of: any unique name. Once picked up it never comes back, also after leaving the zone. Empty = it returns with its zone.")]
    public string onceId;

    string TakenFlag => "Taken_" + onceId;

    void Awake()
    {
        if (string.IsNullOrEmpty(onceId) || !StoryFlags.Has(TakenFlag)) return;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    /// <summary>Called when the player picks it up.</summary>
    public void Taken()
    {
        if (!string.IsNullOrEmpty(onceId)) StoryFlags.Set(TakenFlag);
    }
}
