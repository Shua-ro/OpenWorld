using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pictures behind the title pages: the world at sunset with its clouds, or a save's hero. Knows no menu rules.
/// Runs in unscaled time (the game is paused here). With Graphics on Low nothing moves.
/// </summary>
public class TitleBackdrop : MonoBehaviour
{
    [Serializable]
    public class Cloud
    {
        public RectTransform box;
        public float start, speed;  // in the world's own pixels, and pixels a second
    }

    [Header("Set by the builder")]
    public CanvasScaler scaler;
    public RectTransform world;     // 320x180, its children in the same pixels
    public Cloud[] clouds;
    public Image[] glitter, windows; // a window's image is the dark that covers it
    public Image[] pictures;        // two, to fade from one hero to the next

    const float WorldWidth = 320f, WorldHeight = 180f, FadeTime = 0.25f;

    Sprite shown;
    int front;                      // the picture that is wanted; the other one is on its way out
    float clock;

    /// <summary>Fades to this picture; null = the sunset world.</summary>
    public void Show(Sprite picture, bool atOnce = false)
    {
        if (picture != shown)
        {
            shown = picture;
            front = 1 - front;
            if (picture != null)
            {
                if (pictures[front].sprite != picture) Alpha(front, 0f); // else it was still fading out: back from there
                pictures[front].sprite = picture;
                pictures[front].transform.SetAsLastSibling();
            }
        }
        if (!atOnce) return;
        Alpha(front, shown != null ? 1f : 0f);
        Alpha(1 - front, 0f);
    }

    void Alpha(int i, float alpha)
    {
        pictures[i].color = new Color(1f, 1f, 1f, alpha);
        pictures[i].enabled = alpha > 0f;
    }

    void LateUpdate()
    {
        Cover();
        Fade();
        if (GameSettings.HighGraphics) clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        foreach (Cloud cloud in clouds)
        {
            // Out on the right = back in on the left. Whole pixels only.
            float width = cloud.box.sizeDelta.x;
            float x = Mathf.Repeat(cloud.start + width + clock * cloud.speed, WorldWidth + width) - width;
            cloud.box.anchoredPosition = new Vector2(Mathf.Floor(x), cloud.box.anchoredPosition.y);
        }
        int step = (int)(clock * 4f);
        for (int i = 0; i < glitter.Length; i++) glitter[i].enabled = (step + 5 * i) % 16 < 2;
        step = (int)(clock * 8f / 3f);
        for (int i = 0; i < windows.Length; i++) windows[i].enabled = (step + 7 * i) % 23 == 0;
    }

    void Fade()
    {
        float step = Time.unscaledDeltaTime / FadeTime;
        float now = Mathf.MoveTowards(pictures[front].color.a, shown != null ? 1f : 0f, step);
        Alpha(front, now);
        // Under a new picture the old one stays until it is covered; for the sunset it fades itself.
        float old = pictures[1 - front].color.a;
        Alpha(1 - front, shown == null ? Mathf.MoveTowards(old, 0f, step) : now >= 1f ? 0f : old);
    }

    // The board is a whole number of screen pixels and can be smaller than the window; the pictures cover all of it.
    void Cover()
    {
        float unit = scaler.scaleFactor;
        int pixel = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Screen.width / WorldWidth, Screen.height / WorldHeight)));
        world.localScale = new Vector3(pixel / unit, pixel / unit, 1f);
        world.anchoredPosition = new Vector2(Mathf.Floor((Screen.width - WorldWidth * pixel) / 2f), -Mathf.Floor((Screen.height - WorldHeight * pixel) / 2f)) / unit;

        foreach (Image picture in pictures)
        {
            if (picture.sprite == null) continue;
            Vector2 size = picture.sprite.rect.size;
            picture.rectTransform.sizeDelta = size * Mathf.Max(Screen.width / size.x, Screen.height / size.y) / unit;
        }
    }
}
