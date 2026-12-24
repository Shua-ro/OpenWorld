using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The blue text box of the screen, in the middle of the view: a title, a line under it, then the lines one by
/// one. It knows nothing about the words or the picture in the world: yield return box.Play("TITLE", "a line", "another").
/// The caller holds the pause. Made for 208x96 with two lines; sizes come from Tools/Redesign/Level_Screen/BRIEF.md.
/// </summary>
public class ScreenBox : MonoBehaviour
{
    [Header("Set by Build Clearing")]
    public Sprite box;
    public Sprite divider;
    public TMP_FontAsset font;
    [Tooltip("Two lines need a height of 96, each more 18.")]
    public Vector2 plateSize = new Vector2(208f, 96f);

    const float DividerWidth = 136f, DividerTop = 35f, LinePause = 0.35f;
    const float TitleFoot = 27f, FirstFoot = 53f, LineStep = 18f; // where the letters stand, from the top of the box
    static readonly Color32 TitleInk = new(0xE2, 0xF7, 0xFF, 255), LineInk = new(0xBE, 0xE2, 0xFF, 255), Edge = new(0x0E, 0x28, 0x7C, 255);
    static readonly Vector2[] Around = { Vector2.left, Vector2.right, Vector2.up, Vector2.down, Vector2.zero }; // the letters themselves last

    GameObject canvas;
    CanvasScaler scaler;
    RectTransform plate;

    public bool IsOpen => canvas != null;

    /// <summary>Done when the player has read it. The dialogue key first shows all lines, then closes it.</summary>
    public IEnumerator Play(string title, params string[] lines)
    {
        Hide();
        Build();
        Write(title, 32f, TitleFoot, TitleInk);
        var rows = new List<GameObject>();
        for (int i = 0; i < lines.Length; i++) rows.Add(Write(lines[i], 16f, FirstFoot + i * LineStep, LineInk));
        foreach (var row in rows) row.SetActive(false);
        Sfx.Play(Sound.WindowOpen);

        int shown = 0;
        float wait = 0f;
        yield return null; // not with the key that closed the conversation
        while (IsOpen)
        {
            bool pressed = GameInput.AdvancePressed || GameInput.ClickPressed;
            if (shown == rows.Count) { if (pressed) break; }
            else
            {
                wait += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                while (shown < rows.Count && (pressed || wait >= LinePause))
                {
                    wait -= LinePause;
                    rows[shown++].SetActive(true);
                }
            }
            yield return null;
        }
        Hide();
    }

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
        Vector2 left = new Vector2(Screen.width, Screen.height) - plateSize * scale;
        plate.anchoredPosition = new Vector2(Mathf.Floor(left.x / 2f), Mathf.Floor(left.y / 2f)) / scale;
    }

    void Build()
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
        plate.sizeDelta = plateSize;
        Fit();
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

    // Four dark copies around the letters make the outline: the font is pixels, so it has none of its own.
    GameObject Write(string text, float size, float foot, Color ink)
    {
        var row = new GameObject(text, typeof(RectTransform));
        var place = (RectTransform)row.transform;
        place.SetParent(plate, false);
        place.anchorMin = place.anchorMax = place.pivot = new Vector2(0.5f, 1f);
        place.anchoredPosition = new Vector2(0f, -foot);
        place.sizeDelta = Vector2.zero;
        foreach (var side in Around)
        {
            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(place, false);
            t.rectTransform.sizeDelta = new Vector2(plateSize.x - 28f, 0f);
            t.rectTransform.anchoredPosition = side;
            t.font = font;
            t.fontSize = size;
            t.color = side == Vector2.zero ? ink : (Color)Edge;
            t.alignment = TextAlignmentOptions.Baseline;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.text = text;
        }
        return row;
    }
}
