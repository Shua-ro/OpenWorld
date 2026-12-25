using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fades the whole screen to black and back. Works while the game is paused.
/// Use from a coroutine: yield return ScreenFade.To(1f, 0.15f);
/// The black overlay is created the first time it's needed.
/// </summary>
public class ScreenFade : MonoBehaviour
{
    static ScreenFade instance;
    Image black;

    static ScreenFade Get()
    {
        if (instance != null) return instance;
        var go = new GameObject("ScreenFade", typeof(Canvas), typeof(Image));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000; // above every other UI
        instance = go.AddComponent<ScreenFade>();
        instance.black = go.GetComponent<Image>();
        instance.black.raycastTarget = false;
        Set(0f);
        return instance;
    }

    /// <summary>Mostly black: nothing can be read now.</summary>
    public static bool IsDark => instance != null && instance.black.color.a > 0.5f;

    public static void Set(float alpha)
    {
        var f = Get();
        f.black.color = new Color(0f, 0f, 0f, alpha);
        f.black.enabled = alpha > 0f;
    }

    public static IEnumerator To(float alpha, float seconds)
    {
        float from = Get().black.color.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            Set(Mathf.Lerp(from, alpha, t / seconds));
            yield return null;
        }
        Set(alpha);
    }
}
