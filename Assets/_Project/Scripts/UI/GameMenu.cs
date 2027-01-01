using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pause menu (Esc) and the settings, which the title opens too; TitleScreen has the title's own pages. W/S or arrows choose, A/D change a setting, F/Enter/Space or a click confirms.
/// Lives in the Bootstrap scene; built by Tools > OpenWorld > Build Game Menu.
/// </summary>
public class GameMenu : MonoBehaviour
{
    public static GameMenu Instance { get; private set; }
    /// <summary>The title or the pause menu is up (or closed this very frame).</summary>
    public static bool IsOpen => Instance != null && Instance.open;

    [Serializable]
    public class Row
    {
        public RectTransform box;
        public Image border;
        public TMP_Text middle, top, bottom, action;
    }

    [Header("Set by the builder")]
    public CanvasScaler scaler;
    public TitleScreen title;
    public GameObject pausePanel, settingsPanel;
    public Row[] pauseRows;             // Resume, Settings, menu, quit
    public Row[] settingsRows;          // Sound, Music, Screen, Back (the rest is added in Awake). There top and bottom are the < and >, action is the value
    public Image[] musicPips;            // the same for the music
    public Image[] volumePips;          // each in its own box, which takes the click
    public TMP_Text pauseNote;

    static readonly Color Cyan = new Color32(108, 207, 227, 255), Grey = new Color32(62, 60, 75, 255), Edge = new Color32(112, 96, 84, 255), Red = new Color32(226, 110, 98, 255);
    static readonly Color Hot = new Color32(214, 250, 255, 255), Dim = new Color32(150, 146, 150, 255);

    bool open, busyBefore;
    int cameFrom; // cameFrom: the row that opened the settings
    readonly MenuChooser chooser = new();
    RectTransform[] pauseBoxes, settingsBoxes;

    // The settings from the top, as Awake puts them together.
    const int SoundRow = 0, MusicRow = 1, ScreenRow = 2, GraphicsRow = 3, PortraitRow = 4, WarningRow = 5, ControlsRow = 6, KeysRow = 7, BackRow = 8;

    /// <summary>The page of the keys, and the question for the control mode at a new game.</summary>
    public ControlsScreen Controls { get; private set; }

    /// <summary>What was picked on the title screen: the slot, and its save (null = new game).</summary>
    public int PickedSlot { get; private set; } = -1;
    public SaveData PickedSave { get; private set; }
    /// <summary>The class for a new game.</summary>
    public Hero PickedHero { get; private set; }

    void Awake()
    {
        Instance = this;
        title.gameObject.SetActive(false);
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        AddRow("Graphics", "Graphics");
        AddRow("Portraits", "Portraits");
        AddRow("Warning", "Skip warning");
        AddRow("Controls", "Controls");
        AddRow("Keys", "Keys");
        PlaceSettings();
        Controls = ControlsScreen.Make(transform, settingsRows[0].middle);
        pauseBoxes = Boxes(pauseRows);
        settingsBoxes = Boxes(settingsRows);
    }

    static RectTransform[] Boxes(Row[] rows) => Array.ConvertAll(rows, r => r.box);

    // A copy of the Screen row over Back, so the built menu in the Bootstrap scene stays as it is.
    void AddRow(string name, string words)
    {
        Row screen = settingsRows[ScreenRow], back = settingsRows[^1];
        var box = Instantiate(screen.box, screen.box.parent);
        box.name = name;
        TMP_Text Part(string part) => box.Find(part).GetComponent<TMP_Text>();
        var row = new Row { box = box, border = box.GetComponent<Image>(), middle = Part("Text"), top = Part("Less"), bottom = Part("More"), action = Part("Value") };
        row.middle.text = words;

        var rows = new System.Collections.Generic.List<Row>(settingsRows);
        rows.Insert(rows.Count - 1, row);
        settingsRows = rows.ToArray();
    }

    // Four rows more than built: closer together, and the hint stays over the hotbar.
    void PlaceSettings()
    {
        const float First = 82f, Step = 26f; // from the middle of the screen
        void Down(RectTransform r, float y) => r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
        for (int i = 0; i < settingsRows.Length; i++) Down(settingsRows[i].box, First - Step * i);
        var page = settingsRows[0].box.parent;
        if (page.Find("Name") is RectTransform name) Down(name, 140f);
        if (page.Find("Hint") is RectTransform hint) Down(hint, First - Step * settingsRows.Length - 2f);
    }

    // By something that Esc must not interrupt. The wave lesson waits as long as he likes, so there the menu opens.
    static bool Paused => GamePause.IsPaused && !WaveLesson.Frozen;

    void LateUpdate() => busyBefore = open || Paused || Zones.Travelling || RespawnManager.IsDying;

    // ------------------------------------------------------------ title

    /// <summary>Shows the title and waits until a game is picked. Leaves the screen black.</summary>
    public IEnumerator Title()
    {
        open = true;
        Fit();
        ScreenFade.Set(0f); // the title covers everything itself
        yield return title.Run(this);
        PickedSlot = title.PickedSlot;
        PickedSave = title.PickedSave;
        PickedHero = title.PickedHero;
        ScreenFade.Set(1f);
        open = false;
    }

    // ------------------------------------------------------------ pause

    void Update()
    {
        if (OnTitle) return; // TitleScreen runs it
        if (open)
        {
            Fit();
            if (settingsPanel.activeSelf) { SettingsInput(); return; }
            if (GameInput.CancelPressed) { StartCoroutine(Resume()); return; }
            if (!pausePanel.activeSelf || !chooser.Choose(pauseBoxes, Draw)) return;
            if (chooser.Selected == 0) { StartCoroutine(Resume()); return; }
            if (chooser.Selected == 1) { OpenSettings(); return; }
            if (!SaveNow()) { Sfx.Play(Sound.Refused); return; } // stay, or the progress would be gone
            Sfx.Play(Sound.Click);
            if (chooser.Selected == 2) Zones.BackToTitle();
            else Quit();
            return;
        }
        if (!GameInput.CancelPressed) return;
        if (busyBefore)
        {
            // Esc closes what is open; the skill tree and dialogue listen for it themselves.
            var bag = InventoryManager.Instance;
            if (TradeWindow.IsOpen) { if (!TradeWindow.Instance.CancelQuestion()) TradeWindow.Instance.Close(); }
            else if (bag != null && bag.IsOpen && !CraftScreen.CancelQuestion()) bag.CloseInventory();
            return;
        }
        if (Paused || Zones.Current == null || StoryScene.Running) return;

        GamePause.Request(this);
        chooser.Begin(0);
        SaveNow();
        Sfx.Play(Sound.WindowOpen);
        Show(pausePanel);
    }

    bool SaveNow()
    {
        var saver = SaveGame.Instance;
        bool testing = saver.Slot < 0, saved = testing || saver.Save();
        pauseNote.text = testing ? "Testing one scene: nothing is saved" : saved ? "Progress saved" : "Couldn't save! Is the disk full?";
        pauseNote.color = saved ? Dim : Red;
        return saved;
    }

    IEnumerator Resume()
    {
        Sfx.Play(Sound.WindowClose);
        pausePanel.SetActive(false);
        yield return null; // or the same key press would also dash, or use the altar
        open = false;
        GamePause.Release(this);
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // SaveGame saves on the way out
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------ settings

    bool OnTitle => title.gameObject.activeSelf;
    /// <summary>The title is up.</summary>
    public static bool AtTitle => Instance != null && Instance.OnTitle;
    public bool SettingsOpen => settingsPanel.activeSelf;

    public void OpenSettings()
    {
        Sfx.Play(Sound.Click);
        cameFrom = chooser.Selected;
        chooser.Begin(0);
        if (!OnTitle) pausePanel.SetActive(false); // what is behind shows through
        settingsPanel.SetActive(true);
        DrawSettings();
        Draw();
    }

    void CloseSettings()
    {
        Sfx.Play(Sound.Click);
        settingsPanel.SetActive(false);
        if (!OnTitle) pausePanel.SetActive(true);
        chooser.Begin(cameFrom);
        Draw();
    }

    public void SettingsInput()
    {
        if (Controls.IsOpen) { Controls.Tick(); return; }
        if (GameInput.CancelPressed) { CloseSettings(); return; }

        bool confirmed = chooser.Choose(settingsBoxes, Draw), clicked = GameInput.ClickPressed;
        int step = GameInput.MenuRightPressed ? 1 : GameInput.MenuLeftPressed ? -1 : 0;
        if (clicked && chooser.Selected != KeysRow && chooser.Selected != BackRow)
        {
            if (Over(settingsRows[chooser.Selected].top.rectTransform)) step = -1;
            else if (Over(settingsRows[chooser.Selected].bottom.rectTransform)) step = 1;
        }

        if (chooser.Selected == SoundRow)
        {
            int before = GameSettings.Volume, volume = Picked(volumePips, before + step, clicked);
            if (volume != before) { GameSettings.Volume = volume; Sfx.Play(Sound.Click); } // hear how loud it is now
        }
        else if (chooser.Selected == MusicRow)
        {
            int before = GameSettings.MusicVolume, volume = Picked(musicPips, before + step, clicked);
            if (volume != before) { GameSettings.MusicVolume = volume; Sfx.Play(Sound.Click); }
        }
        else if (chooser.Selected == ScreenRow && (step != 0 || confirmed)) { GameSettings.ToggleFullscreen(); Sfx.Play(Sound.Click); }
        else if (chooser.Selected == GraphicsRow && (step != 0 || confirmed)) { GameSettings.HighGraphics = !GameSettings.HighGraphics; Sfx.Play(Sound.Click); }
        else if (chooser.Selected == PortraitRow && (step != 0 || confirmed)) { GameSettings.NewPortraits = !GameSettings.NewPortraits; Sfx.Play(Sound.Click); }
        else if (chooser.Selected == WarningRow && (step != 0 || confirmed)) {
            if (OnTitle) Sfx.Play(Sound.Refused); // it belongs to a save, and none is loaded here
            else { GameSettings.AffinityWarning = !GameSettings.AffinityWarning; Sfx.Play(Sound.Click); }
        }
        else if (chooser.Selected == ControlsRow && (step != 0 || confirmed)) { GameSettings.MouseMode = !GameSettings.MouseMode; Sfx.Play(Sound.Click); }
        else if (chooser.Selected == KeysRow && confirmed) { Sfx.Play(Sound.Click); Controls.OpenKeys(); return; }
        else if (chooser.Selected == BackRow && confirmed) { CloseSettings(); return; }

        DrawSettings(); // every frame: the screen changes a frame later, and Alt+Enter does it too
    }

    void DrawSettings()
    {
        for (int i = 0; i < settingsRows.Length - 1; i++) // all but Back have a value
        {
            bool on = i == chooser.Selected;
            settingsRows[i].top.enabled = settingsRows[i].bottom.enabled = on && i != KeysRow;
            settingsRows[i].action.color = on ? Hot : Dim;
        }
        DrawPips(volumePips, SoundRow, GameSettings.Volume);
        DrawPips(musicPips, MusicRow, GameSettings.MusicVolume);
        settingsRows[ScreenRow].action.text = GameSettings.Fullscreen ? "Fullscreen" : "Window";
        settingsRows[GraphicsRow].action.text = GameSettings.HighGraphics ? "High" : "Low";
        settingsRows[PortraitRow].action.text = GameSettings.NewPortraits ? "New" : "Classic";
        settingsRows[WarningRow].action.text = OnTitle ? "In game" : GameSettings.AffinityWarning ? "On" : "Off";
        settingsRows[ControlsRow].action.text = GameSettings.MouseMode ? "Mouse" : "WASD";
        settingsRows[KeysRow].action.text = "Change";
    }

    // The step asked for: by A and D, or a click on a pip.
    static int Picked(Image[] pips, int volume, bool clicked)
    {
        for (int i = 0; clicked && i < pips.Length; i++)
            if (Over((RectTransform)pips[i].transform.parent)) volume = i + 1;
        return Mathf.Clamp(volume, 0, GameSettings.MaxVolume);
    }

    void DrawPips(Image[] pips, int row, int volume)
    {
        for (int i = 0; i < pips.Length; i++) pips[i].color = i >= volume ? Grey : chooser.Selected == row ? Cyan : Dim;
        settingsRows[row].action.text = volume == 0 ? "Off" : volume.ToString();
    }

    // ------------------------------------------------------------ all

    void Show(GameObject panel)
    {
        open = true;
        Fit();
        panel.SetActive(true);
        Draw();
    }

    // Whole screen pixels per art pixel, like the pixel-perfect camera.
    public void Fit() => scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));

    static bool Over(RectTransform box) => MenuChooser.Over(box);

    void Draw()
    {
        var rows = SettingsOpen ? settingsRows : pauseRows;
        for (int i = 0; i < rows.Length; i++)
        {
            bool on = i == chooser.Selected;
            rows[i].border.color = on ? Cyan : Edge;
            rows[i].middle.color = on ? Hot : Dim;
        }
    }
}
