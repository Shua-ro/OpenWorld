using UnityEngine;
using UnityEngine.UI;

/// <summary>What each rarity looks like: its colours, and the frame around an item in a slot.</summary>
public static class RarityLook
{
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    /// <summary>For slots and dark backgrounds. Common has none.</summary>
    public static Color32 Bright(Rarity r) =>
        r == Rarity.Magic ? new Color32(120, 170, 255, 255) :
        r == Rarity.Rare ? new Color32(255, 214, 84, 255) :
        r == Rarity.Unique ? new Color32(255, 112, 72, 255) : Clear;

    /// <summary>For names on the ground.</summary>
    public static Color32 OnGround(Rarity r) => r == Rarity.Common ? new Color32(226, 222, 214, 255) : Bright(r);

    /// <summary>For text on the light tooltip.</summary>
    public static Color32 OnPaper(Rarity r) =>
        r == Rarity.Magic ? new Color32(44, 84, 182, 255) :
        r == Rarity.Rare ? new Color32(160, 104, 8, 255) :
        r == Rarity.Unique ? new Color32(184, 72, 24, 255) : new Color32(62, 46, 38, 255);

    /// <summary>The colour of a damage type on the light tooltip.</summary>
    public static Color32 OnPaper(Element e) =>
        e == Element.Fire ? new Color32(186, 60, 20, 255) :
        e == Element.Ice ? new Color32(28, 104, 150, 255) :
        e == Element.Wind ? new Color32(44, 116, 72, 255) :
        e == Element.Lightning ? new Color32(122, 70, 168, 255) : new Color32(62, 46, 38, 255);

    /// <summary>Makes (once) and colours the frame behind a slot's icon. Common and empty slots have none.</summary>
    public static void Frame(ref Image frame, Image icon, Rarity rarity)
    {
        if (frame == null)
        {
            if (rarity == Rarity.Common || icon == null) return;
            var made = new GameObject("slot_rarity", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)made.transform;
            rect.SetParent(icon.transform.parent, false);
            rect.SetSiblingIndex(icon.transform.GetSiblingIndex()); // right behind the icon
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2f, 2f);
            rect.offsetMax = new Vector2(-2f, -2f);
            frame = made.GetComponent<Image>();
            frame.sprite = FrameSprite();
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
        }
        frame.enabled = rarity != Rarity.Common;
        frame.color = Bright(rarity);
    }

    static Sprite frameSprite;

    // A white 2 px edge around a faint middle; the Image gives it its colour.
    static Sprite FrameSprite()
    {
        if (frameSprite != null) return frameSprite;
        const int Size = 6, Edge = 2;
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
            {
                bool middle = x >= Edge && x < Size - Edge && y >= Edge && y < Size - Edge;
                texture.SetPixel(x, y, new Color32(255, 255, 255, (byte)(middle ? 50 : 255)));
            }
        texture.Apply();
        frameSprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one / 2f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * Edge);
        frameSprite.hideFlags = HideFlags.HideAndDontSave;
        return frameSprite;
    }
}
