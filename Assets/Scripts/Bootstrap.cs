using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    void Start()
    {
        // Additive = "load this ON TOP OF, don't replace, whatever's already loaded"
        SceneManager.LoadScene("WorldMap", LoadSceneMode.Additive);
        SceneManager.LoadScene("UI", LoadSceneMode.Additive);
    }
}