using UnityEngine;

/// <summary>The three small marks of the quest log and the HUD list, drawn in code. '#' rim, 'o' fill; the tick has one colour.</summary>
public static class QuestMarks
{
    public static readonly Color32 Rim = new(26, 20, 32, 255), Yellow = new(255, 216, 61, 255);

    static readonly string[] ArrowRows = { "##.....", "#o##...", "#ooo##.", "#ooooo#", "#ooo##.", "#o##...", "##....." },
        DiamondRows = { "...#...", "..#o#..", ".#ooo#.", "#ooooo#", ".#ooo#.", "..#o#..", "...#..." },
        TickRows = { "......##", ".....##.", "#...##..", "##.##...", ".###....", "..#....." };

    static Sprite arrow;

    public static Sprite Arrow => arrow != null ? arrow : arrow = Draw(ArrowRows, Rim, Yellow);
    public static Sprite Diamond(Color32 rim, Color32 fill) => Draw(DiamondRows, rim, fill);
    public static Sprite Tick(Color32 colour) => Draw(TickRows, colour, colour);

    static Sprite Draw(string[] rows, Color32 rim, Color32 fill)
    {
        int w = rows[0].Length, h = rows.Length;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                t.SetPixel(x, h - 1 - y, rows[y][x] switch { '#' => rim, 'o' => fill, _ => new Color32(0, 0, 0, 0) });
        t.Apply();
        var sprite = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
