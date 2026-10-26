using UnityEngine;

public class EnterDungeon : MonoBehaviour
{
    public GameObject dungeonCanvas;
    public KeyCode interactKey = KeyCode.F;

    private bool playerInRange = false;
    private GameObject player;

    void Start()
    {
        if (dungeonCanvas != null)
        {
            dungeonCanvas.SetActive(false);
        }

        player = GameObject.FindWithTag("Player");
    }

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(interactKey))
        {
            ToggleDungeonCanvas();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            Debug.Log("Player entered dungeon trigger - Press F to enter");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (dungeonCanvas != null)
            {
                dungeonCanvas.SetActive(false);
            }
            Debug.Log("Player left dungeon trigger");
        }
    }

    public void ToggleDungeonCanvas()
    {
        if (dungeonCanvas != null)
        {
            bool isActive = !dungeonCanvas.activeSelf;
            dungeonCanvas.SetActive(isActive);

            if (isActive)
            {
                Time.timeScale = 0f;
                Debug.Log("Dungeon canvas opened");
            }
            else
            {
                Time.timeScale = 1f;
                Debug.Log("Dungeon canvas closed");
            }
        }
    }

    public void CloseDungeonCanvas()
    {
        if (dungeonCanvas != null)
        {
            dungeonCanvas.SetActive(false);
            Time.timeScale = 1f;
        }
    }
}