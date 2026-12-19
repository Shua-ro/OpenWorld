using UnityEngine;

public class Aggro : MonoBehaviour
{
    public bool inAggroZone = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            inAggroZone = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            inAggroZone = false;
    }
}