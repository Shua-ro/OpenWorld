using UnityEngine;

public class RespawnManager : MonoBehaviour
{
    public GameObject respawnScreen;
    private Transform respawnPoint;

    void Start()
    {
        respawnPoint = GameObject.FindWithTag("RespawnPoint").transform;

        if (respawnScreen != null)
        {
            respawnScreen.SetActive(false);
        }
    }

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
        Player.Instance.health = 100f;

        Die die = Player.Instance.GetComponent<Die>();
        if (die != null)
        {
            die.health = 100f;
        }

        if (respawnPoint != null)
        {
            Player.Instance.transform.position = respawnPoint.position;
        }
        respawnScreen.SetActive(false);
        Time.timeScale = 1f;
    }
}