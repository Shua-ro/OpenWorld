using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One face of a conversation: a new expression fades in over the old one, and whoever only listens is dark.
/// Built by Tools > OpenWorld > Build Dialogue UI. DialogueSystem tells it what to show and calls Tick.
/// </summary>
public class SpeakerFace : MonoBehaviour
{
    [Header("Set by the builder")]
    public Image face;
    public Image old;       // the expression before, on top while it fades away
    public Image shade;     // over a listener; empty for thoughts

    public const float Size = 96f; // the window; pictures cut for it (the hero's and Elda's faces) are scaled down to fill it
    // The part of a 768x768 painting that shows: head and shoulders.
    const float CropLeft = 100f, CropTop = 30f, CropSize = 560f, PaintingSize = 768f;
    const int MinPixels = 256; // smaller pictures are world sprites: not shown
    const float ListenerShade = 0.55f, FadeTime = 0.2f;

    static readonly Color NewGround = new Color32(47, 73, 123, 255); // behind the faces with the new portraits

    float shadeGoal;
    Image ground;      // the window behind the pictures
    Color classicGround;
    FaceStars stars; // beside the hero's proud face, while he speaks

    public static bool Fits(Sprite picture) =>
        picture != null && (Mathf.Approximately(picture.rect.height, Size) || picture.rect.height >= MinPixels);

    public void Hide() => gameObject.SetActive(false);

    /// <summary>Only a dark shape: nobody has seen this one yet, or it is dark.</summary>
    public static readonly Color Shape = Color.black;
    /// <summary>Hardly to be seen: he himself, when it is dark.</summary>
    public static readonly Color VeryDark = new Color(0.17f, 0.18f, 0.27f);

    public void Show(Sprite picture, bool speaks) => Show(picture, speaks, Color.white);

    /// <param name="tint">White, or <see cref="Shape"/>, or <see cref="VeryDark"/>.</param>
    public void Show(Sprite picture, bool speaks, Color tint)
    {
        bool fresh = !gameObject.activeSelf;
        gameObject.SetActive(true);
        Ground();
        if (fresh) Alpha(old, 0f);
        else if (face.sprite != picture || face.color != tint) { Put(old, face.sprite); old.color = face.color; Alpha(old, 1f); }
        Put(face, picture);
        face.color = tint;
        Twinkle(speaks && tint == Color.white && picture != null && picture.name == FaceStars.Face);
        shadeGoal = speaks ? 0f : ListenerShade;
        if (fresh && shade != null) Alpha(shade, shadeGoal);
    }

    /// <summary>A listener's face that changes in one frame. bright: not dimmed, so that it can be seen.</summary>
    public void Snap(Sprite picture, bool bright)
    {
        gameObject.SetActive(true);
        Ground();
        Alpha(old, 0f);
        Put(face, picture);
        face.color = Color.white;
        Twinkle(false); // it listens
        shadeGoal = bright ? 0f : ListenerShade;
        if (shade != null) Alpha(shade, shadeGoal);
    }

    // Blue with the new portraits, as built with the classic ones.
    void Ground()
    {
        if (ground == null)
        {
            ground = face.transform.parent.GetComponent<Image>();
            if (ground == null) return;
            classicGround = ground.color;
        }
        ground.color = GameSettings.NewPortraits ? NewGround : classicGround;
    }

    // Made the first time they are needed, over the pictures and under the listener's shade.
    void Twinkle(bool on)
    {
        if (stars == null)
        {
            if (!on) return;
            stars = FaceStars.In((RectTransform)face.transform.parent);
            stars.transform.SetSiblingIndex(Mathf.Max(face.transform.GetSiblingIndex(), old.transform.GetSiblingIndex()) + 1);
        }
        stars.Show(on);
    }

    public void Tick(float dt)
    {
        stars?.Tick(dt);
        if (old.color.a > 0f) Alpha(old, Mathf.MoveTowards(old.color.a, 0f, dt / FadeTime));
        if (shade != null) Alpha(shade, Mathf.MoveTowards(shade.color.a, shadeGoal, dt / FadeTime * ListenerShade));
    }

    static void Put(Image image, Sprite picture)
    {
        bool painting = picture != null && picture.rect.height >= PaintingSize;
        float scale = Size / CropSize;
        var r = image.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.sizeDelta = Vector2.one * (painting ? PaintingSize * scale : Size);
        r.anchoredPosition = painting ? new Vector2(-CropLeft, CropTop) * scale : Vector2.zero;
        image.sprite = picture;
    }

    static void Alpha(Image image, float a)
    {
        var c = image.color; c.a = a; image.color = c;
        image.enabled = a > 0f;
    }
}
