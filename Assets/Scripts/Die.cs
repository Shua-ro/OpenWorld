using UnityEngine;

public class Die : MonoBehaviour
{
    public float health = 100f;
    private RespawnManager respawnManager;
    public MobDrops mobdrops;
    void Start()
    {
        if (CompareTag("Player"))
        {
            respawnManager = FindAnyObjectByType<RespawnManager>(FindObjectsInactive.Include);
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
            mobdrops.itemDrop();
            Destroy(gameObject);
        }
    }
}