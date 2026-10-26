using UnityEngine;
using UnityEngine.UI;

public class SimpleButtonScreen : MonoBehaviour
{
    public GameObject screenPanel;
    public Button actionButton;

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
        Debug.Log("Button was clicked! Doing something cool...");
        DoSomething();
    }

    private void DoSomething()
    {
        Debug.Log("DoSomething() executed - this is your custom logic here!");
        // Add your custom logic here
        // Example: HideScreen(); // Uncomment to close screen on click
    }
}