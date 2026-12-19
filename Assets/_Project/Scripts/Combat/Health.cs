using UnityEngine;

public class Die : MonoBehaviour
{
    public float health;
    private RespawnManager respawnManager;
    public MobDrops mobdrops;
    public int expWhenKilled;
    public Experience playerExperience;
    void Start()
    {
        if (CompareTag("Player"))
        {
            respawnManager = FindAnyObjectByType<RespawnManager>(FindObjectsInactive.Include);

        }
        playerExperience = Player.Instance.GetComponent<Experience>();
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
            playerExperience.addExperience(expWhenKilled);
            mobdrops.itemDrop();
            Destroy(gameObject);
        }
    }
}