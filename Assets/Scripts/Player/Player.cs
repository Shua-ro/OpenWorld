using UnityEngine;

[System.Serializable]
public class Player : MonoBehaviour
{
    public static Player Instance;
    public float health = 100f;
    public GameObject playerPrefab;
    public float currentExp = 0;
    public int currentLevel = 1;
    void Awake()
    {
        Instance = this;
    }
}
