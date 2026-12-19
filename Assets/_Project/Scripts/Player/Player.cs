using UnityEngine;

[System.Serializable]
public class Player : MonoBehaviour
{
    public static Player Instance;
    public GameObject playerPrefab;
    void Awake()
    {
        Instance = this;
    }
}
