using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A face over the whole picture, under the conversation box, coming slowly closer. What happens behind it nobody sees.
/// One of the faces of the conversation box is used, so it needs no art of its own.
/// </summary>
public class FaceCloseUp : MonoBehaviour
{
    const float Shown = 0.92f;                 // this share of the face's width fills the screen
    static readonly Vector2 Eyes = new Vector2(0.56f, 0.6f); // where they are in the picture, from its lower left
    const float EyesAt = 0.66f, Closer = 0.07f, Seconds = 9f; // height on the screen; how much closer it comes, in how long
    static readonly Color Back = new Color32(47, 52, 76, 255), Night = new Color(0.8f, 0.82f, 0.95f);

    CanvasGroup all;
    RectTransform face;
    float age;

    public static FaceCloseUp Open(Sprite picture)
    {
        var go = new GameObject("FaceCloseUp", typeof(Canvas), typeof(CanvasGroup));
        var up = go.AddComponent<FaceCloseUp>();
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = DialogueSystem.Instance.DialogueSys.GetComponentInParent<Canvas>(true).rootCanvas.sortingOrder - 1;
        up.all = go.GetComponent<CanvasGroup>();
        up.all.alpha = 0f;
        up.all.blocksRaycasts = false;

        var back = Part(go.transform, "Back", null, Back).rectTransform;
        back.anchorMin = Vector2.zero;
        back.anchorMax = Vector2.one;
        back.offsetMin = back.offsetMax = Vector2.zero;
        up.face = Part(go.transform, "Face", picture, Night).rectTransform;
        up.face.pivot = Eyes;
        up.face.anchorMin = up.face.anchorMax = new Vector2(0.5f, EyesAt);
        up.face.anchoredPosition = Vector2.zero;
        up.LateUpdate();
        return up;
    }

    static Image Part(Transform parent, string name, Sprite picture, Color color)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = picture;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void LateUpdate()
    {
        age += Time.unscaledDeltaTime;
        float size = Screen.width / Shown * (1f + Closer * Mathf.SmoothStep(0f, 1f, age / Seconds));
        face.sizeDelta = new Vector2(size, size);
    }

    /// <summary>1 = covers everything, 0 = gone.</summary>
    public IEnumerator Fade(float to, float seconds)
    {
        float from = all.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            all.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        all.alpha = to;
    }
}
