using UnityEngine;

public class RespawnManager : MonoBehaviour
{
    public GameObject respawnScreen;
    public Player player;
    public Transform respawnPoint;

    void Start()
    {
        if (player == null)
        {
            player = GetComponent<Player>();
        }

        if (respawnScreen != null)
        {
            respawnScreen.SetActive(false);
        }
    }

    /* void Update()
    {
        if (player.health <= 0)
        {
            ShowRespawnScreen();
        }
    } */

    public void ShowRespawnScreen()
    {
        Debug.Log("ShowRespawnScreen called. respawnScreen null? " + (respawnScreen == null));
        if (respawnScreen != null)
        {
            respawnScreen.SetActive(true);
        }
        Time.timeScale = 0f;
    }


    public void Respawn()
    {
        player.health = 100f;

        Die die = player.GetComponent<Die>();
        if (die != null)
        {
            die.health = 100f;
        }

        if (respawnPoint != null)
        {
            player.transform.position = respawnPoint.position;
        }
        respawnScreen.SetActive(false);
        Time.timeScale = 1f;
    }
}