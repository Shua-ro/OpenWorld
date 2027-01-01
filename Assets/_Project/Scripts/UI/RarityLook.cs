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

    /// <summary>A name on the ground: which comes first in a list, its plate, words and edge (clear = none).</summary>
    public static (int order, Color32 plate, Color32 words, Color32 edge) Plate(Item item)
    {
        if (item.Rarity == Rarity.Unique) return Row(1, 196, 72, 36, 255, 240, 226, 255, 214, 190);
        Grade? grade = ManaStones.GradeOf(item);
        if (grade == Grade.S) return Row(2, 236, 226, 196, 52, 40, 30, 255, 255, 255);
        if (grade == Grade.A) return Row(3, 150, 40, 62, 255, 228, 228, 244, 128, 140);
        if (grade == Grade.B) return Row(4, 104, 56, 150, 240, 226, 255, 190, 138, 240);
        if (grade == Grade.C) return Row(5, 38, 78, 156, 222, 234, 255, 120, 170, 255);
        if (item.Rarity == Rarity.Rare) return Row(6, 126, 92, 20, 255, 236, 168, 255, 214, 84);
        if (grade == Grade.D) return Row(7, 36, 104, 62, 218, 250, 220, 122, 214, 134);
        if (item.Rarity == Rarity.Magic) return Row(8, 36, 50, 92, 176, 206, 255, 120, 170, 255);
        if (item.isTome) return Row(9, 92, 66, 42, 250, 232, 206, 206, 164, 112);
        if (grade == Grade.E) return Row(10, 52, 92, 84, 214, 246, 234, 128, 206, 184);
        if (grade == Grade.F) return Row(11, 44, 58, 66, 206, 224, 230, 104, 132, 144);
        if (item.itemName == "SlimeCore" || item.itemName == "SwallowedIron") return Row(12, 66, 50, 84, 232, 216, 246, 150, 118, 184);
        return PlainPlate;
    }

    public static (int order, Color32 plate, Color32 words, Color32 edge) PlainPlate =>
        (13, new Color32(28, 30, 38, 235), new Color32(226, 222, 214, 255), Clear);

    static (int, Color32, Color32, Color32) Row(int order, byte r, byte g, byte b, byte wr, byte wg, byte wb, byte er, byte eg, byte eb) =>
        (order, new Color32(r, g, b, 245), new Color32(wr, wg, wb, 255), new Color32(er, eg, eb, 255));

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
