using UnityEngine;

[System.Serializable]
public class Player : MonoBehaviour
{
    public static Player Instance;
    public float health = 100f;
    public GameObject playerPrefab;

    void Awake()
    {
        Instance = this;
    }
}
