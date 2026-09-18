using Unity.VisualScripting;
using UnityEngine;


public class InteractablePlayerAreaCollider : MonoBehaviour
{
    public HotbarManager hotbarManager;

    void OnTriggerEnter2D(Collider2D other)
    {

        if (other.CompareTag("Item"))
        {
            ItemPickup pickup = other.GetComponent<ItemPickup>();
            hotbarManager.AddItem(pickup.item);
            Destroy(other.gameObject);
        }
    }

}
