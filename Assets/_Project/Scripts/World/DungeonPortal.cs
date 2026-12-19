using UnityEngine;
using UnityEngine.InputSystem;

public class EnterDungeon : MonoBehaviour
{
    [Tooltip("Optional: drag canvas here. If empty, auto-finds by name 'DungeonCanvas'")]
    public GameObject dungeonCanvas;
    public string canvasName = "DungeonCanvas";

    private bool playerInRange = false;
    private GameObject player;

    void Start()
    {
        // Auto-find canvas if not assigned
        if (dungeonCanvas == null)
        {
            dungeonCanvas = GameObject.Find(canvasName);
            if (dungeonCanvas == null)
            {
                var allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
                foreach (var c in allCanvases)
                {
                    if (c.gameObject.name == canvasName)
                    {
                        dungeonCanvas = c.gameObject;
                        break;
                    }
                }
            }
        }

        if (dungeonCanvas != null)
        {
            dungeonCanvas.SetActive(false);
        }

        player = GameObject.FindWithTag("Player");
    }

    void Update()
    {
        if (playerInRange && Keyboard.current.fKey.wasPressedThisFrame)
        {
            ToggleDungeonCanvas();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        CheckPlayerEnter(other.gameObject);
    }

    private void OnTriggerExit(Collider other)
    {
        CheckPlayerExit(other.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerEnter(other.gameObject);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        CheckPlayerExit(other.gameObject);
    }

    private void CheckPlayerEnter(GameObject obj)
    {
        if (obj.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void CheckPlayerExit(GameObject obj)
    {
        if (obj.CompareTag("Player"))
        {
            playerInRange = false;
            if (dungeonCanvas != null)
            {
                dungeonCanvas.SetActive(false);
            }
        }
    }

    public void ToggleDungeonCanvas()
    {
        if (dungeonCanvas != null)
        {
            bool isActive = !dungeonCanvas.activeSelf;
            dungeonCanvas.SetActive(isActive);

            if (isActive)
                Time.timeScale = 0f;
            else
                Time.timeScale = 1f;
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