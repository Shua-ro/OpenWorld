using UnityEngine;

/// <summary>
/// The dungeon portal in the world. Press F while standing in it to open the
/// dungeon canvas. (This used to be "EnterDungeon".)
/// </summary>
public class DungeonPortal : MonoBehaviour
{
    [Tooltip("Optional: drag canvas here. If empty, auto-finds by name 'DungeonCanvas'")]
    public GameObject dungeonCanvas;
    public string canvasName = "DungeonCanvas";

    bool playerInRange;

    void Start()
    {
        if (dungeonCanvas == null)
            dungeonCanvas = FindIncludingInactive(canvasName);

        if (dungeonCanvas != null)
            dungeonCanvas.SetActive(false);
    }

    void Update()
    {
        if (playerInRange && !RespawnManager.IsDying && !GameMenu.IsOpen && GameInput.InteractPressed)
            ToggleDungeonCanvas();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInRange = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            CloseDungeonCanvas();
        }
    }

    public void ToggleDungeonCanvas()
    {
        if (dungeonCanvas == null) return;

        if (dungeonCanvas.activeSelf) CloseDungeonCanvas();
        else OpenDungeonCanvas();
    }

    public void OpenDungeonCanvas()
    {
        if (dungeonCanvas == null) return;
        dungeonCanvas.SetActive(true);
        GamePause.Request(this);
    }

    public void CloseDungeonCanvas()
    {
        if (dungeonCanvas != null)
            dungeonCanvas.SetActive(false);
        GamePause.Release(this);
    }

    // The canvas lives in another scene (UI) and starts hidden, so GameObject.Find can't see it.
    static GameObject FindIncludingInactive(string name)
    {
        GameObject found = GameObject.Find(name);
        if (found != null) return found;

        foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (canvas.gameObject.name == name && canvas.gameObject.scene.IsValid())
                return canvas.gameObject;
        }
        return null;
    }
}
