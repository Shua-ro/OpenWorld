using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class EnterTheD : MonoBehaviour
{
    public GameObject screenPanel;
    public Button actionButton;

    [Header("Scene to load (drag scene asset here in Editor)")]
    public string sceneToLoad = "DungeonScene";

#if UNITY_EDITOR
    [SerializeField] private UnityEditor.SceneAsset sceneAsset;
    void OnValidate()
    {
        if (sceneAsset != null)
            sceneToLoad = sceneAsset.name;
    }
#endif

    void Start()
    {
        if (screenPanel != null)
        {
            screenPanel.SetActive(false);
        }

        if (actionButton != null)
        {
            actionButton.onClick.AddListener(OnButtonClicked);
        }
    }

    public void ShowScreen()
    {
        if (screenPanel != null)
        {
            screenPanel.SetActive(true);
        }
        Time.timeScale = 0f;
    }

    public void HideScreen()
    {
        if (screenPanel != null)
        {
            screenPanel.SetActive(false);
        }
        Time.timeScale = 1f;
    }

    private void OnButtonClicked()
    {
        DoSomething();
    }

    private void DoSomething()
    {
        Debug.Log($"Loading scene: {sceneToLoad}");

        // Resume time before scene change
        Time.timeScale = 1f;

        // Hide screen
        if (screenPanel != null)
        {
            screenPanel.SetActive(false);
        }

        // Load the dungeon scene
        SceneManager.LoadScene(sceneToLoad);
    }
}