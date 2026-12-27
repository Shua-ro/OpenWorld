using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The blue text box of the screen, in the middle of the view: a title, a line under it, then the lines one by
/// one. It knows nothing about the words or the picture in the world: yield return box.Play("TITLE", "a line", "another").
/// The caller holds the pause. Made for 208x96 with two lines; sizes come from Tools/Redesign/Level_Screen/BRIEF.md.
/// Marks in a line, for longer screens:
///   ""            a gap between two groups
///   "#NAME"       a name, as bright as the title
///   "Label:\tvalue"  two columns, the label dimmer; nothing before the tab puts the value under the one above
///   "*word*"      stands out
/// </summary>
public class ScreenBox : MonoBehaviour
{
    [Header("Set by Build Clearing")]
    public Sprite box;
    public Sprite divider;
    public TMP_FontAsset font;
    [Tooltip("The least it is. It grows by itself with the number of lines: two are 96 high.")]
    public Vector2 plateSize = new Vector2(208f, 96f);

    [Tooltip("Above 0 it closes by itself, this many seconds after its last line, and no key does anything.")]
    public float closesAfter;
    [Tooltip("So far above the middle, in its own pixels: when he must stay visible.")]
    public float lift;

    const float DividerWidth = 136f, DividerTop = 35f, LinePause = 0.35f;
    const float Rest = 1f; // seconds without keys after it opens, and again once all lines are there: quick presses must not close it unread
    const float TitleFoot = 27f, FirstFoot = 53f, LineStep = 18f, LastFoot = 25f; // where the letters stand, from the top of the box; the last from its bottom
    const int Short = 3; // lines; behind more of them the plate is twice as dense, or the world shows through the words
    const float Gap = 9f, ColumnGap = 10f;
    static readonly Color32 TitleInk = new(0xE2, 0xF7, 0xFF, 255), LineInk = new(0xBE, 0xE2, 0xFF, 255), Edge = new(0x0E, 0x28, 0x7C, 255), LabelInk = new(0x9A, 0xC2, 0xF0, 255);
    const string StandsOut = "<color=#FFD86B>";
    static readonly Vector2[] Around = { Vector2.left, Vector2.right, Vector2.up, Vector2.down, Vector2.zero }; // the letters themselves last

    GameObject canvas;
    CanvasScaler scaler;
    RectTransform plate;
    Vector2 size; // of the plate now

    public bool IsOpen => canvas != null;

    /// <summary>Done when the player has read it. The dialogue key first shows all lines. When the hint under the box comes, it closes it.</summary>
    public IEnumerator Play(string title, params string[] lines)
    {
        Hide();
        float last = FirstFoot - LineStep;
        foreach (string line in lines) last += line == "" ? Gap : LineStep;
        size = new Vector2(plateSize.x, Mathf.Max(plateSize.y, last + LastFoot));
        Build(lines.Length > Short);
        Write(title, 32f, TitleFoot, TitleInk);
        var rows = Rows(lines);
        foreach (var row in rows) row.SetActive(false);
        Sfx.Play(Sound.WindowOpen);

        var hint = Write(GameInput.ConfirmKey + "  Continue", 16f, size.y + 16f, LabelInk); // under the box
        hint.SetActive(false);

        int shown = 0;
        float wait = 0f, rest = Rest;
        yield return null; // not with the key that closed the conversation
        while (IsOpen)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            rest -= dt;
            bool pressed = closesAfter <= 0f && rest <= 0f && (GameInput.AdvancePressed || GameInput.ClickPressed);
            if (shown == rows.Count)
            {
                if (pressed) break;
                if (closesAfter > 0f) { if (rest <= 0f) break; }
                else if (rest <= 0f) hint.SetActive(true);
            }
            else
            {
                wait += dt;
                while (shown < rows.Count && (pressed || wait >= LinePause))
                {
                    wait -= LinePause;
                    rows[shown++].SetActive(true);
                }
                if (shown == rows.Count) rest = closesAfter > 0f ? closesAfter : Rest;
            }
            yield return null;
        }
        if (closesAfter > 0f) Sfx.Play(Sound.WindowClose);
        Hide();
    }

    // A gap is a row too: the next group comes a little later.
    List<GameObject> Rows(string[] lines)
    {
        // The two columns together stand in the middle.
        float labels = 0f, values = 0f;
        foreach (string line in lines)
        {
            int tab = line.IndexOf('\t');
            if (tab < 0) continue;
            labels = Mathf.Max(labels, Width(line.Substring(0, tab)));
            values = Mathf.Max(values, Width(line.Substring(tab + 1)));
        }
        float left = Mathf.Round((size.x - labels - ColumnGap - values) / 2f);

        var rows = new List<GameObject>();
        float foot = FirstFoot;
        foreach (string line in lines)
        {
            int tab = line.IndexOf('\t');
            if (line == "") rows.Add(Row("Gap", foot));
            else if (line[0] == '#') rows.Add(Write(line.Substring(1), 16f, foot, TitleInk));
            else if (tab < 0) rows.Add(Write(line, 16f, foot, LineInk));
            else
            {
                var row = Row(line, foot);
                Letters(row.transform, line.Substring(0, tab), 16f, LabelInk, left);
                Letters(row.transform, line.Substring(tab + 1), 16f, LineInk, left + labels + ColumnGap);
                rows.Add(row);
            }
            foot += line == "" ? Gap : LineStep;
        }
        return rows;
    }

    float Width(string text)
    {
        var t = new GameObject("Measure", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(plate, false);
        t.font = font;
        t.fontSize = 16f;
        float width = t.GetPreferredValues(Marked(text, false), 10000f, 0f).x;
        Destroy(t.gameObject);
        return Mathf.Ceil(width);
    }

    // *word* in its own colour, or only without the stars: the outline stays dark.
    static string Marked(string text, bool ink) => Regex.Replace(text, @"\*(.+?)\*", ink ? StandsOut + "$1</color>" : "$1");

    public void Hide()
    {
        if (canvas != null) Destroy(canvas);
        canvas = null;
    }

    void Update() { if (IsOpen) Fit(); }

    // Whole pixels, like TipBox. The corner is placed and not the middle, which lies between two pixels in a window of an odd size.
    void Fit()
    {
        int scale = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
        scaler.scaleFactor = scale;
        Vector2 left = new Vector2(Screen.width, Screen.height) - size * scale;
        plate.anchoredPosition = new Vector2(Mathf.Floor(left.x / 2f), Mathf.Floor(left.y / 2f) + lift * scale) / scale;
    }

    void Build(bool dense)
    {
        canvas = new GameObject("ScreenBox");
        canvas.transform.SetParent(transform, false);
        var c = canvas.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 400; // over the HUD, under the tips and the black of ScreenFade
        scaler = canvas.AddComponent<CanvasScaler>();
        scaler.referencePixelsPerUnit = box.pixelsPerUnit; // or the borders come out at the wrong size

        // The same light dim as behind a conversation, so the world doesn't blink between the two.
        var dim = Picture(canvas.transform, null, Image.Type.Simple);
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        dim.anchorMin = dim.offsetMin = dim.offsetMax = Vector2.zero;
        dim.anchorMax = Vector2.one;

        plate = Picture(canvas.transform, box, Image.Type.Tiled); // tiled: stretching would blur the scan lines
        plate.anchorMin = plate.anchorMax = plate.pivot = Vector2.zero;
        plate.sizeDelta = size;
        Fit();
        if (dense)
        {
            var second = Picture(plate, box, Image.Type.Tiled);
            second.anchorMin = second.offsetMin = second.offsetMax = Vector2.zero;
            second.anchorMax = Vector2.one;
        }
        var line = Picture(plate, divider, Image.Type.Sliced);
        line.anchorMin = line.anchorMax = line.pivot = new Vector2(0.5f, 1f);
        line.anchoredPosition = new Vector2(0f, -DividerTop);
        line.sizeDelta = new Vector2(DividerWidth, divider.rect.height);
    }

    static RectTransform Picture(Transform parent, Sprite sprite, Image.Type type)
    {
        var image = new GameObject(sprite != null ? sprite.name : "Dim", typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.type = type;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    GameObject Write(string text, float letters, float foot, Color ink)
    {
        var row = Row(text, foot);
        Letters(row.transform, text, letters, ink);
        return row;
    }

    GameObject Row(string text, float foot)
    {
        var row = new GameObject(text, typeof(RectTransform));
        var place = (RectTransform)row.transform;
        place.SetParent(plate, false);
        place.anchorMin = place.anchorMax = place.pivot = new Vector2(0.5f, 1f);
        place.anchoredPosition = new Vector2(0f, -foot);
        place.sizeDelta = Vector2.zero;
        return row;
    }

    // Four dark copies around the letters make the outline: the font is pixels, so it has none of its own.
    // left = where they begin, from the left side of the box; without it they stand in the middle.
    void Letters(Transform row, string text, float letters, Color ink, float? left = null)
    {
        foreach (var side in Around)
        {
            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(row, false);
            t.rectTransform.sizeDelta = new Vector2(size.x - 28f, 0f);
            t.rectTransform.anchoredPosition = side + Vector2.right * (left.HasValue ? left.Value - 14f : 0f);
            t.font = font;
            t.fontSize = letters;
            t.color = side == Vector2.zero ? ink : (Color)Edge;
            t.alignment = left.HasValue ? TextAlignmentOptions.BaselineLeft : TextAlignmentOptions.Baseline;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.text = Marked(text, side == Vector2.zero);
        }
    }
}
