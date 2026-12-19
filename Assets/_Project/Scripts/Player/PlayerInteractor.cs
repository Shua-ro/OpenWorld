using UnityEngine;
using UnityEngine.InputSystem;


public class InteractablePlayerAreaCollider : MonoBehaviour
{


    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Item"))
        {
            ItemPickup pickup = other.GetComponent<ItemPickup>();
            if (HotbarManager.Instance.AddItem(pickup.item))
                Destroy(other.gameObject);
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Npc"))
        {
            if (Keyboard.current.fKey.isPressed)
            {
                Debug.Log("Talking to an NPC");
                DialougeSystem.Instance.EnterDialouge(other);

            }

        }

    }

}
