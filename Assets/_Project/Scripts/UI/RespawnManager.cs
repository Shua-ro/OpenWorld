using UnityEngine;

/// <summary>
/// Shows the "you died" screen when the player's Health raises Died,
/// and puts the player back at the RespawnPoint with full health.
/// </summary>
public class RespawnManager : MonoBehaviour
{
    public GameObject respawnScreen;

    Transform respawnPoint;
    Health playerHealth;

    void Start()
    {
        GameObject point = GameObject.FindWithTag("RespawnPoint");
        if (point != null) respawnPoint = point.transform;

        if (respawnScreen != null)
            respawnScreen.SetActive(false);

        if (Player.Instance != null)
        {
            playerHealth = Player.Instance.Health;
            playerHealth.Died += OnPlayerDied;
        }
    }

    void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.Died -= OnPlayerDied;
    }

    void OnPlayerDied(Health _) => ShowRespawnScreen();

    public void ShowRespawnScreen()
    {
        if (respawnScreen != null)
            respawnScreen.SetActive(true);
        GamePause.Request(this);
    }

    // Wired to the Respawn button in the UI scene: keep this name.
    public void Respawn()
    {
        if (playerHealth != null)
            playerHealth.ResetToFull();

        if (respawnPoint != null && Player.Instance != null)
            Player.Instance.transform.position = respawnPoint.position;

        if (respawnScreen != null)
            respawnScreen.SetActive(false);
        GamePause.Release(this);
    }
}
