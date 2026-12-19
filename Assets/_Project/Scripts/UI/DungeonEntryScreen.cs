using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The "enter the dungeon?" screen. Its button loads the dungeon scene.
/// (This used to be "EnterTheD".)
/// </summary>
public class DungeonEntryScreen : MonoBehaviour
{
    public GameObject screenPanel;
    public Button actionButton;

    [Header("Scene to load (drag scene asset here in Editor)")]
    public string sceneToLoad = "DungeonScene";

#if UNITY_EDITOR
    [SerializeField] UnityEditor.SceneAsset sceneAsset;
    void OnValidate()
    {
        if (sceneAsset != null)
            sceneToLoad = sceneAsset.name;
    }
#endif

    void Start()
    {
        if (screenPanel != null)
            screenPanel.SetActive(false);

        if (actionButton != null)
            actionButton.onClick.AddListener(EnterDungeon);
    }

    public void ShowScreen()
    {
        if (screenPanel != null)
            screenPanel.SetActive(true);
        GamePause.Request(this);
    }

    public void HideScreen()
    {
        if (screenPanel != null)
            screenPanel.SetActive(false);
        GamePause.Release(this);
    }

    void EnterDungeon()
    {
        Debug.Log($"Loading scene: {sceneToLoad}");

        if (screenPanel != null)
            screenPanel.SetActive(false);

        // Nothing from the old scene should keep the game paused.
        GamePause.ReleaseAll();

        // Note: this replaces every loaded scene (including UI). See ARCHITECTURE.md, Phase 2.
        SceneManager.LoadScene(sceneToLoad);
    }
}
