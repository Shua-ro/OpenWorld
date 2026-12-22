using UnityEngine;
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
        if (screenPanel != null)
            screenPanel.SetActive(false);
        Zones.Travel(sceneToLoad);
    }
}
