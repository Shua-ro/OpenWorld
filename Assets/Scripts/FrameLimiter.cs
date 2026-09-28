using UnityEngine;

public class FrameLimiter : MonoBehaviour
{
    public int targetFPS = 144;
    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFPS;
    }
}
