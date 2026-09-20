using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;


public class InteractablePlayerAreaCollider : MonoBehaviour
{
    public HotbarManager hotbarManager;
    public int ItemsOnSlot;

    void OnTriggerEnter2D(Collider2D other)
    {

        if (other.CompareTag("Item") && ItemsOnSlot < 5)
        {
            ItemsOnSlot++;
            ItemPickup pickup = other.GetComponent<ItemPickup>();
            hotbarManager.AddItem(pickup.item);
            Destroy(other.gameObject);
        }


    }
    public DialougeSystem dialogue;
    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Npc"))
        {
            if (Keyboard.current.fKey.isPressed)
            {
                Debug.Log("Talking to an NPC");
                dialogue.EnterDialouge(other);

            }

        }

    }

}
