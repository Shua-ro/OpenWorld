using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The stars that twinkle beside the hero's proud face in the conversation box (Tools/Redesign/Hero_Faces/BRIEF.md).
/// <see cref="SpeakerFace"/> makes them inside its window, which cuts them off, and turns them on and off. 1 pixel of a star is 1 UI unit.
/// </summary>
public class FaceStars : MonoBehaviour
{
    /// <summary>The face they belong to.</summary>
    public const string Face = "Swordsman_proud";
    const string Sheet = "Proud_Stars"; // in Resources: five frames in a row, dot, plus, small, big, thin

    const float Step = 0.1f, Round = 2.4f; // seconds for one frame, and from one start of a star to its next
    const int FramesPerRise = 3;           // a star floats up 1 unit after every third frame

    static readonly int[] Big = { 0, 1, 2, 3, 4, 1, 0 }, Small = { 0, 1, 2, 1, 0 };
    // Where the middle pixel of each is, from the top left of the window, when it starts and what it shows.
    static readonly (int x, int y, float at, int[] frames)[] Classic =
    {
        (13, 20, 0f, Big), (88, 62, 0.45f, Big), (20, 46, 0.9f, Small), (27, 8, 1.35f, Small), (89, 14, 1.6f, Small),
    };
    // The close-up face fills the window: its stars sit on the hair, clear of the face.
    static readonly (int x, int y, float at, int[] frames)[] Close =
    {
        (11, 14, 0f, Big), (84, 24, 0.45f, Big), (9, 42, 0.9f, Small), (30, 8, 1.35f, Small), (72, 8, 1.6f, Small),
    };
    static (int x, int y, float at, int[] frames)[] Places => GameSettings.NewPortraits ? Close : Classic;

    Image[] stars;
    Sprite[] frames;
    float time;

    public static FaceStars In(RectTransform window)
    {
        var box = new GameObject("Stars", typeof(RectTransform)).GetComponent<RectTransform>();
        box.gameObject.layer = window.gameObject.layer;
        box.SetParent(window, false);
        box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one;
        box.offsetMin = box.offsetMax = Vector2.zero;
        var made = box.gameObject.AddComponent<FaceStars>();
        made.Build();
        return made;
    }

    void Build()
    {
        frames = Resources.LoadAll<Sprite>(Sheet);
        System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        stars = new Image[Places.Length];
        for (int i = 0; i < stars.Length; i++)
        {
            var star = new GameObject("Star", typeof(RectTransform)).AddComponent<Image>();
            star.gameObject.layer = gameObject.layer;
            star.raycastTarget = false;
            var r = star.rectTransform;
            r.SetParent(transform, false);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(17f, 17f);
            stars[i] = star;
        }
        gameObject.SetActive(false);
    }

    /// <summary>On from the start of the round; off at once.</summary>
    public void Show(bool on)
    {
        if (on == gameObject.activeSelf) return;
        gameObject.SetActive(on);
        time = 0f;
        if (on) Draw();
    }

    public void Tick(float dt)
    {
        if (!gameObject.activeSelf) return;
        time += dt;
        Draw();
    }

    void Draw()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            var place = Places[i];
            float since = time - place.at;
            int frame = since < 0f ? -1 : (int)(since % Round / Step + 0.001f);
            bool there = frame >= 0 && frame < place.frames.Length && frames.Length > place.frames[frame];
            stars[i].enabled = there;
            if (!there) continue;
            stars[i].sprite = frames[place.frames[frame]];
            // Half a unit: 17 pixels have their middle in the middle of one.
            stars[i].rectTransform.anchoredPosition = new Vector2(place.x + 0.5f, -(place.y + 0.5f) + frame / FramesPerRise);
        }
    }
}
