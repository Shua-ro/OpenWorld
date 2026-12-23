using UnityEngine;
using UnityEngine.UI;

/// <summary>Plays an item's icon frames in a slot. SlotGridView adds it to the slots that need it.</summary>
public class IconFrames : MonoBehaviour
{
    Image image;
    Sprite[] frames;

    /// <summary>Null or empty frames = the icon stands still.</summary>
    public static void Show(Image image, Sprite[] frames)
    {
        bool moves = frames != null && frames.Length > 1;
        if (!image.TryGetComponent(out IconFrames player))
        {
            if (!moves) return;
            player = image.gameObject.AddComponent<IconFrames>();
            player.image = image;
        }
        player.frames = frames;
        player.enabled = moves;
    }

    // The bag pauses the game, so this uses real time.
    void Update() => image.sprite = SpriteLoop.At(frames, Time.unscaledTime);
}
