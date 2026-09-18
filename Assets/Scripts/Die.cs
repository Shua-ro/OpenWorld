using UnityEngine;

public class Die : MonoBehaviour
{
    public float health = 100f;
    private RespawnManager respawnManager;

    void Start()
    {
        if (CompareTag("Player"))
        {
            respawnManager = FindFirstObjectByType<RespawnManager>(FindObjectsInactive.Include);
        }
    }

    public void TakeDamage(float amount)
    {
        health -= amount;

        if (health <= 0f)
        {
            Die_();
        }
    }

    private void Die_()
    {

        if (CompareTag("Player") && respawnManager != null)
        {
            respawnManager.ShowRespawnScreen();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}