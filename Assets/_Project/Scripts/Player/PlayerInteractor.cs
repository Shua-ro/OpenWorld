using UnityEngine;

/// <summary>
/// The area around the player that picks up items and lets you talk to NPCs.
/// (This used to be "InteractablePlayerAreaCollider".)
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Item")) return;

        ItemPickup pickup = other.GetComponent<ItemPickup>();
        if (pickup == null || HotbarManager.Instance == null) return;

        if (HotbarManager.Instance.AddItem(pickup.item))
            Destroy(other.gameObject);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Npc")) return;

        if (GameInput.InteractHeld && DialogueSystem.Instance != null)
            DialogueSystem.Instance.EnterDialogue(other);
    }
}
