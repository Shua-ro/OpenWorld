using UnityEngine;

/// <summary>
/// The area around the player that picks up items and lets you talk to NPCs (F).
/// (This used to be "InteractablePlayerAreaCollider".)
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    Collider2D nearbyNpc;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Npc")) { nearbyNpc = other; return; }
        if (!other.CompareTag("Item")) return;

        ItemPickup pickup = other.GetComponent<ItemPickup>();
        if (pickup == null || pickup.IsTaken || HotbarManager.Instance == null) return;

        if (HotbarManager.Instance.TooManyPotions(pickup.item))
        {
            Refuse("You can carry " + HotbarManager.MaxPotions + " potions");
            return;
        }

        if (HotbarManager.Instance.AddItem(pickup.item))
        {
            pickup.Taken();
            // Story/tutorial hooks, e.g. "Picked_Weapon" starts the equip tip.
            if (pickup.item.equipSlot != EquipSlot.None) StoryFlags.Set("Picked_" + pickup.item.equipSlot);
            Destroy(other.gameObject);
            Sfx.Play(Sound.Pickup);
        }
        else Refuse("Your bag is full");
    }

    // It stays on the ground.
    void Refuse(string why)
    {
        Vector3 at = Player.Instance != null ? Player.Instance.transform.position : transform.position;
        FloatingText.Show(at + new Vector3(0f, 1.1f), why, new Color32(220, 220, 225, 255));
        Sfx.Play(Sound.Refused);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other == nearbyNpc) nearbyNpc = null;
    }

    // Input is read in Update (not the physics step) so one F press opens it exactly once.
    void Update()
    {
        var dialogue = DialogueSystem.Instance;
        if (nearbyNpc == null || dialogue == null || dialogue.IsOpen) return;
        if (dialogue.ClosedFrame == Time.frameCount) return; // the F that closed it
        if (GamePause.IsPaused) return; // the bag or skill tree is open
        if (GameInput.InteractPressed) dialogue.EnterDialogue(nearbyNpc);
    }
}
