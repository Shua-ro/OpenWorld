using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Two pages of the menu, drawn here in its style: the keys of the control mode that is on (Settings > Keys), and the question at a new game which
/// mode to play in. GameMenu makes it. The keys themselves are in <see cref="KeyBinds"/>.
/// </summary>
public class ControlsScreen : MonoBehaviour
{
    enum Page { None, Keys, Waiting, Swap, Mode }

    class Box
    {
        public RectTransform rect;
        public Image border;
        public TMP_Text words, value;
    }

    static readonly Color Cyan = new Color32(108, 207, 227, 255), Grey = new Color32(62, 60, 75, 255), Gold = new Color32(255, 206, 122, 255);
    static readonly Color Hot = new Color32(214, 250, 255, 255), Dim = new Color32(150, 146, 150, 255), Light = new Color32(226, 214, 200, 255);
    static readonly Color Plate = new Color32(28, 30, 38, 255), Night = new Color32(14, 18, 34, 255);

    const int Lines = 10;            // rows in a column; two columns
    const float RowStep = 21f, RowHeight = 18f, ColumnWide = 226f, Top = 58f;

    TMP_FontAsset font;
    GameObject keysPage, modePage;
    TMP_Text title, message;
    readonly List<Box> rows = new();
    Box reset, back;
    Box[] modes;
    RectTransform[] keyBoxes, swapBoxes, modeBoxes;
    readonly MenuChooser chooser = new();
    Page page;
    int asked, wanted;               // the row that waits for a key, and the key that is in use
    Action<bool> answered;           // the mode question: true = chosen, false = Esc

    public bool IsOpen => page != Page.None;

    /// <summary>like: a text of the menu, for its font.</summary>
    public static ControlsScreen Make(Transform canvas, TMP_Text like)
    {
        var rect = NewRect("Controls", canvas);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var screen = rect.gameObject.AddComponent<ControlsScreen>();
        screen.font = like.font;
        screen.Build();
        return screen;
    }

    // ------------------------------------------------------------ the keys

    public void OpenKeys()
    {
        Show(Page.Keys);
        chooser.Begin(0);
        Say(null);
        Draw();
    }

    /// <summary>Once a frame while it is open.</summary>
    public void Tick()
    {
        switch (page)
        {
            case Page.Keys: KeysInput(); break;
            case Page.Waiting: WaitForKey(); break;
            case Page.Swap: SwapInput(); break;
            case Page.Mode: ModeInput(); break;
        }
    }

    void KeysInput()
    {
        if (GameInput.CancelPressed) { Close(); return; }
        int count = KeyBinds.Rows.Length;
        // To the other column. Everything else goes down the list.
        int side = GameInput.MenuRightPressed ? Lines : GameInput.MenuLeftPressed ? -Lines : 0;
        if (side != 0)
        {
            int to = chooser.Selected >= count ? chooser.Selected == count ? count + 1 : count : chooser.Selected + side;
            if (to >= 0 && to < count + 2) { chooser.Selected = to < count || chooser.Selected >= count ? to : count - 1; Sfx.Play(Sound.MenuMove); Draw(); }
        }
        if (!chooser.Choose(keyBoxes, Draw)) return;
        Sfx.Play(Sound.Click);
        if (chooser.Selected == count) { KeyBinds.Reset(); Say("The usual keys are back"); Draw(); return; }
        if (chooser.Selected == count + 1) { Close(); return; }
        asked = chooser.Selected;
        page = Page.Waiting; // from the next frame on, so this click isn't taken for the new key
        Say($"Press the new key for \"{KeyBinds.Rows[asked].words}\"      Esc  Cancel");
        Draw();
    }

    void WaitForKey()
    {
        if (GameInput.CancelPressed) { BackToKeys(null); return; }
        int code = KeyBinds.JustPressed();
        if (code == 0) return;
        var row = KeyBinds.Rows[asked];
        GameKey user = KeyBinds.UserOf(code);
        if (user == row.key) { BackToKeys(null); return; }
        if (user == GameKey.None) { KeyBinds.Change(row.key, code); BackToKeys(null); return; }
        wanted = code;
        page = Page.Swap;
        string other = Array.Find(KeyBinds.Rows, r => r.key == user).words;
        Say($"{KeyBinds.NameOf(code)} is already \"{other}\". Swap the two keys?");
        chooser.Begin(0);
        Sfx.Play(Sound.MenuMove);
        Draw();
    }

    void SwapInput()
    {
        if (GameInput.CancelPressed) { BackToKeys(null); return; }
        int side = GameInput.MenuRightPressed ? 1 : GameInput.MenuLeftPressed ? 0 : -1;
        if (side >= 0 && side != chooser.Selected) { chooser.Selected = side; Sfx.Play(Sound.MenuMove); Draw(); }
        if (!chooser.Choose(swapBoxes, Draw)) return;
        if (chooser.Selected == 0) KeyBinds.Change(KeyBinds.Rows[asked].key, wanted);
        BackToKeys(null);
    }

    void BackToKeys(string words)
    {
        Sfx.Play(Sound.Click);
        page = Page.Keys;
        chooser.Begin(asked);
        Say(words);
        Draw();
    }

    void Say(string words)
    {
        message.text = words ?? "Enter or click  Change      Esc  Back";
        message.color = words != null ? Gold : Dim;
    }

    // ------------------------------------------------------------ which mode

    /// <summary>The question at a new game. The answer is kept in the settings.</summary>
    public void AskMode(Action<bool> then)
    {
        answered = then;
        Show(Page.Mode);
        chooser.Begin(GameSettings.MouseMode ? 1 : 0);
        Draw();
    }

    void ModeInput()
    {
        bool leaves = GameInput.CancelPressed;
        if (!leaves && !chooser.Choose(modeBoxes, Draw, sideways: true)) return;
        Sfx.Play(Sound.Click);
        if (!leaves) GameSettings.MouseMode = chooser.Selected == 1;
        Close();
        answered(!leaves);
    }

    // ------------------------------------------------------------ all

    void Show(Page next)
    {
        page = next;
        gameObject.SetActive(true);
        keysPage.SetActive(next != Page.Mode);
        modePage.SetActive(next == Page.Mode);
        if (next != Page.Keys) return;
        int count = KeyBinds.Rows.Length;
        keyBoxes = new RectTransform[count + 2];
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].rect.gameObject.SetActive(i < count);
            if (i < count) keyBoxes[i] = rows[i].rect;
        }
        keyBoxes[count] = reset.rect;
        keyBoxes[count + 1] = back.rect;
        title.text = GameSettings.MouseMode ? "MOUSE KEYS" : "WASD KEYS";
    }

    void Close()
    {
        page = Page.None;
        gameObject.SetActive(false);
        Sfx.Play(Sound.Click);
    }

    void Draw()
    {
        if (page == Page.Mode)
        {
            for (int i = 0; i < 2; i++) Look(modes[i], i == chooser.Selected);
            return;
        }
        var list = KeyBinds.Rows;
        for (int i = 0; i < list.Length; i++)
        {
            bool waits = page == Page.Waiting && i == asked, on = page == Page.Keys ? i == chooser.Selected : i == asked;
            rows[i].words.text = list[i].words;
            rows[i].value.text = waits ? "..." : KeyBinds.NameOf(KeyBinds.Of(list[i].key));
            Look(rows[i], on);
            rows[i].value.color = waits ? Gold : on ? Hot : KeyBinds.Of(list[i].key) == list[i].usual ? Light : Gold; // gold: changed by the player
        }
        bool swap = page == Page.Swap;
        reset.words.text = swap ? "Swap" : "Usual keys";
        back.words.text = swap ? "Keep as it is" : "Back";
        reset.rect.gameObject.SetActive(page != Page.Waiting);
        back.rect.gameObject.SetActive(page != Page.Waiting);
        Look(reset, swap ? chooser.Selected == 0 : page == Page.Keys && chooser.Selected == list.Length);
        Look(back, swap ? chooser.Selected == 1 : page == Page.Keys && chooser.Selected == list.Length + 1);
    }

    static void Look(Box box, bool on)
    {
        box.border.color = on ? Cyan : Grey;
        box.words.color = on ? Hot : Dim;
        if (box.value != null) box.value.color = on ? Hot : Light;
    }

    // ------------------------------------------------------------ its parts, on the menu's 640 x 360

    void Build()
    {
        var shade = NewRect("Shade", transform).gameObject.AddComponent<Image>();
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        shade.color = Night;

        var keys = Middle("Keys");
        keysPage = keys.gameObject;
        title = Text(keys, "", 160, 14, 320, 32, 32, Light, TextAlignmentOptions.Center);
        for (int i = 0; i < 2 * Lines; i++)
            rows.Add(Row(keys, i < Lines ? 640f / 2f - ColumnWide - 6f : 640f / 2f + 6f, Top + i % Lines * RowStep, ColumnWide));
        reset = Row(keys, 320 - 156, 278, 150, false);
        back = Row(keys, 320 + 6, 278, 150, false);
        swapBoxes = new[] { reset.rect, back.rect };
        message = Text(keys, "", 60, 306, 520, 16, 16, Dim, TextAlignmentOptions.Center);

        var mode = Middle("Mode");
        modePage = mode.gameObject;
        Text(mode, "HOW DO YOU WANT TO PLAY?", 60, 70, 520, 32, 32, Light, TextAlignmentOptions.Center);
        modes = new[]
        {
            Mode(mode, 92, "WASD", "W A S D  walks\nLeft click  attacks\n1 to 5  uses skill tomes\nQ  drinks a potion"),
            Mode(mode, 326, "MOUSE", "Left click  walks and uses\nRight click  attacks\nQ W E R T  uses skill tomes\n1 and 2  drink potions"),
        };
        modeBoxes = new[] { modes[0].rect, modes[1].rect };
        Text(mode, "You can change this and every key in the settings", 60, 276, 520, 16, 16, Dim, TextAlignmentOptions.Center);
        Text(mode, "A D  Choose      Enter  Start      Esc  Back", 60, 300, 520, 16, 16, Dim, TextAlignmentOptions.Center);
        gameObject.SetActive(false);
    }

    RectTransform Middle(string name)
    {
        var r = NewRect(name, transform);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(640, 360);
        return r;
    }

    Box Row(Transform parent, float x, float y, float wide, bool value = true)
    {
        var box = Framed(parent, x, y, wide, RowHeight);
        box.words = Text(box.rect, "", value ? 8 : 0, 0, value ? wide - 90 : wide, RowHeight, 16, Dim, value ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
        if (value) box.value = Text(box.rect, "", wide - 108, 0, 100, RowHeight, 16, Light, TextAlignmentOptions.Right);
        return box;
    }

    Box Mode(Transform parent, float x, string name, string words)
    {
        var box = Framed(parent, x, 124, 222, 134);
        box.words = Text(box.rect, name, 0, 10, 222, 32, 32, Dim, TextAlignmentOptions.Center);
        box.value = Text(box.rect, words, 0, 48, 222, 76, 16, Light, TextAlignmentOptions.Center);
        return box;
    }

    static Box Framed(Transform parent, float x, float y, float w, float h)
    {
        var rect = NewRect("Box", parent);
        Place(rect, x, y, w, h);
        var box = new Box { rect = rect, border = rect.gameObject.AddComponent<Image>() };
        var fill = NewRect("Plate", rect).gameObject.AddComponent<Image>();
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = Vector2.one;
        fill.rectTransform.offsetMax = -Vector2.one;
        fill.color = Plate;
        return box;
    }

    TMP_Text Text(Transform parent, string words, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions align)
    {
        var t = NewRect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        Place(t.rectTransform, x, y, w, h);
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.text = words;
        return t;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var r = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }.GetComponent<RectTransform>();
        r.SetParent(parent, false);
        return r;
    }

    static void Place(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }
}
