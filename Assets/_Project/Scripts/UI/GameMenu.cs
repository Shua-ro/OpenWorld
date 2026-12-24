using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The title screen (pick one of three saved heroes or start a new game) and the pause menu (Esc), and the
/// settings both open. W/S or arrows choose, A/D change a setting, F/Enter/Space or a click confirms.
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
        public Image border;            // empty for the plain "Quit"
        public TMP_Text middle, top, bottom, action, delete;
    }

    [Header("Set by the builder")]
    public CanvasScaler scaler;
    public GameObject titlePanel, pausePanel, settingsPanel;
    public Row[] titleRows, pauseRows;  // title: the slots, Settings, Quit. Pause: Resume, Settings, menu, quit
    public Row[] settingsRows;          // Sound, Screen, Back (Graphics is added in Awake). There top and bottom are the < and >, action is the value
    public Image[] volumePips;          // each in its own box, which takes the click
    public TMP_Text pauseNote;
    public Image glow, air, hero;
    public Sprite[] airFrames, heroFrames;
    public Vector2 heroCell;            // top left of the hero's cell

    static readonly Color Cyan = new Color32(108, 207, 227, 255), Grey = new Color32(62, 60, 75, 255), Red = new Color32(226, 110, 98, 255);
    static readonly Color Hot = new Color32(214, 250, 255, 255), Normal = new Color32(226, 214, 200, 255), Dim = new Color32(150, 146, 150, 255);

    static readonly Color SettingsSolid = new Color32(14, 18, 34, 255), SettingsClear = new Color32(14, 18, 34, 200);

    bool open, busyBefore;
    int deleting = -1, cameFrom; // cameFrom: the row that opened the settings
    readonly MenuChooser chooser = new();
    RectTransform[] titleBoxes, pauseBoxes, settingsBoxes;
    readonly SaveFiles.State[] states = new SaveFiles.State[SaveFiles.Slots];
    readonly SaveData[] saves = new SaveData[SaveFiles.Slots];

    /// <summary>What was picked on the title screen: the slot, and its save (null = new game).</summary>
    public int PickedSlot { get; private set; } = -1;
    public SaveData PickedSave { get; private set; }
    /// <summary>The class for a new game.</summary>
    public Hero PickedHero { get; private set; }

    void Awake()
    {
        Instance = this;
        titlePanel.SetActive(false);
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        AddGraphicsRow();
        titleBoxes = Boxes(titleRows);
        pauseBoxes = Boxes(pauseRows);
        settingsBoxes = Boxes(settingsRows);
    }

    static RectTransform[] Boxes(Row[] rows) => Array.ConvertAll(rows, r => r.box);

    // A copy of the Screen row under it, so the built menu in the Bootstrap scene stays as it is.
    void AddGraphicsRow()
    {
        Row screen = settingsRows[1], back = settingsRows[2];
        var box = Instantiate(screen.box, screen.box.parent);
        box.name = "Graphics";
        TMP_Text Part(string part) => box.Find(part).GetComponent<TMP_Text>();
        var row = new Row { box = box, border = box.GetComponent<Image>(), middle = Part("Text"), top = Part("Less"), bottom = Part("More"), action = Part("Value") };
        row.middle.text = "Graphics";

        Vector2 down = new Vector2(0f, back.box.anchoredPosition.y < screen.box.anchoredPosition.y ? screen.box.anchoredPosition.y - settingsRows[0].box.anchoredPosition.y : 0f);
        box.anchoredPosition += down;
        back.box.anchoredPosition += down;
        var hint = box.parent.Find("Hint") as RectTransform;
        if (hint != null) hint.anchoredPosition += down;
        settingsRows = new[] { settingsRows[0], screen, row, back };
    }

    void LateUpdate() => busyBefore = open || GamePause.IsPaused || Zones.Travelling || RespawnManager.IsDying;

    // ------------------------------------------------------------ title

    /// <summary>Shows the title and waits until a slot is picked. Leaves the screen black.</summary>
    public IEnumerator Title()
    {
        PickedSlot = -1;
        ReadSlots();
        chooser.Begin(Newest());
        Show(titlePanel);
        ScreenFade.Set(0f); // the panel covers everything itself
        while (PickedSlot < 0)
        {
            Fit();
            AnimateAltar();
            if (settingsPanel.activeSelf) SettingsInput();
            else TitleInput();
            yield return null;
        }
        ScreenFade.Set(1f);
        titlePanel.SetActive(false);
        open = false;
    }

    void ReadSlots()
    {
        for (int i = 0; i < saves.Length; i++) states[i] = SaveFiles.Read(i, out saves[i]);
    }

    int Newest()
    {
        int best = -1;
        for (int i = 0; i < saves.Length; i++)
            if (saves[i] != null && (best < 0 || string.CompareOrdinal(saves[i].savedAt, saves[best].savedAt) > 0)) best = i;
        for (int i = 0; best < 0 && i < saves.Length; i++)
            if (states[i] == SaveFiles.State.Empty) best = i;
        return Mathf.Max(0, best);
    }

    void TitleInput()
    {
        if (deleting >= 0)
        {
            // Needs its own key, and a double click lands on Keep: nobody deletes a hero by accident.
            bool yes = GameInput.ClickPressed && Over(titleRows[deleting].action.rectTransform);
            if (GameInput.DeletePressed || yes) { SaveFiles.Delete(deleting); ReadSlots(); deleting = -1; Draw(); Sfx.Play(Sound.Click); }
            else if (GameInput.CancelPressed || GameInput.ClickPressed) { deleting = -1; Draw(); Sfx.Play(Sound.Click); }
            return;
        }

        bool filled = chooser.Selected < saves.Length && states[chooser.Selected] != SaveFiles.State.Empty;
        bool overDelete = filled && Over(titleRows[chooser.Selected].delete.rectTransform);
        if (filled && (GameInput.DeletePressed || (overDelete && GameInput.ClickPressed))) { deleting = chooser.Selected; Draw(); Sfx.Play(Sound.Click); return; }

        if (!chooser.Choose(titleBoxes, Draw)) return;
        if (chooser.Selected == saves.Length) { OpenSettings(); return; }
        if (chooser.Selected > saves.Length) { Quit(); return; }
        if (saves[chooser.Selected] == null && states[chooser.Selected] != SaveFiles.State.Empty) { Sfx.Play(Sound.Refused); return; } // only Delete works on it
        Sfx.Play(Sound.Click);
        PickedSave = saves[chooser.Selected];
        PickedSlot = chooser.Selected;
    }

    void AnimateAltar()
    {
        bool slot = chooser.Selected < saves.Length;
        glow.enabled = air.enabled = slot;
        air.sprite = airFrames[(int)(Time.unscaledTime * 8f) % airFrames.Length];
        hero.enabled = slot && saves[chooser.Selected] != null && deleting < 0;
        ShowHero(heroFrames[(int)(Time.unscaledTime * 8f) % heroFrames.Length]);
    }

    void ShowHero(Sprite frame)
    {
        if (hero.sprite != frame) hero.sprite = frame;
    }

    // ------------------------------------------------------------ pause

    void Update()
    {
        if (titlePanel.activeSelf) return; // Title() runs it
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
            if (bag != null && bag.IsOpen && !CraftScreen.CancelQuestion()) bag.CloseInventory();
            return;
        }
        if (GamePause.IsPaused || Zones.Current == null || StoryScene.Running) return;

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

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // SaveGame saves on the way out
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------ settings

    void OpenSettings()
    {
        Sfx.Play(Sound.Click);
        cameFrom = chooser.Selected;
        chooser.Begin(0);
        // The title stays underneath (it runs this); the pause menu steps aside, the game shows through.
        bool title = titlePanel.activeSelf;
        if (!title) pausePanel.SetActive(false);
        settingsPanel.GetComponent<Image>().color = title ? SettingsSolid : SettingsClear;
        settingsPanel.SetActive(true);
        DrawSettings();
        Draw();
    }

    void CloseSettings()
    {
        Sfx.Play(Sound.Click);
        settingsPanel.SetActive(false);
        if (!titlePanel.activeSelf) pausePanel.SetActive(true);
        chooser.Begin(cameFrom);
        Draw();
    }

    void SettingsInput()
    {
        if (GameInput.CancelPressed) { CloseSettings(); return; }

        bool confirmed = chooser.Choose(settingsBoxes, Draw), clicked = GameInput.ClickPressed;
        int step = GameInput.MenuRightPressed ? 1 : GameInput.MenuLeftPressed ? -1 : 0;
        if (clicked && chooser.Selected < 3)
        {
            if (Over(settingsRows[chooser.Selected].top.rectTransform)) step = -1;
            else if (Over(settingsRows[chooser.Selected].bottom.rectTransform)) step = 1;
        }

        if (chooser.Selected == 0)
        {
            int before = GameSettings.Volume, volume = before + step;
            for (int i = 0; clicked && i < volumePips.Length; i++)
                if (Over((RectTransform)volumePips[i].transform.parent)) volume = i + 1;
            volume = Mathf.Clamp(volume, 0, GameSettings.MaxVolume);
            if (volume != before) { GameSettings.Volume = volume; Sfx.Play(Sound.Click); } // hear how loud it is now
        }
        else if (chooser.Selected == 1 && (step != 0 || confirmed)) { GameSettings.ToggleFullscreen(); Sfx.Play(Sound.Click); }
        else if (chooser.Selected == 2 && (step != 0 || confirmed)) { GameSettings.HighGraphics = !GameSettings.HighGraphics; Sfx.Play(Sound.Click); }
        else if (chooser.Selected == 3 && confirmed) { CloseSettings(); return; }

        DrawSettings(); // every frame: the screen changes a frame later, and Alt+Enter does it too
    }

    void DrawSettings()
    {
        for (int i = 0; i < 3; i++)
        {
            bool on = i == chooser.Selected;
            settingsRows[i].top.enabled = settingsRows[i].bottom.enabled = on;
            settingsRows[i].action.color = on ? Hot : Dim;
        }
        int volume = GameSettings.Volume;
        for (int i = 0; i < volumePips.Length; i++) volumePips[i].color = i >= volume ? Grey : chooser.Selected == 0 ? Cyan : Dim;
        settingsRows[0].action.text = volume == 0 ? "Off" : volume.ToString();
        settingsRows[1].action.text = GameSettings.Fullscreen ? "Fullscreen" : "Window";
        settingsRows[2].action.text = GameSettings.HighGraphics ? "High" : "Low";
    }

    // ------------------------------------------------------------ all

    void Show(GameObject panel)
    {
        open = true;
        deleting = -1;
        Fit();
        panel.SetActive(true);
        Draw();
    }

    // Whole screen pixels per art pixel, like the pixel-perfect camera.
    void Fit() => scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));

    static bool Over(RectTransform box) => MenuChooser.Over(box);

    void Draw()
    {
        bool settings = settingsPanel.activeSelf, title = titlePanel.activeSelf && !settings;
        var rows = settings ? settingsRows : title ? titleRows : pauseRows;
        for (int i = 0; i < rows.Length; i++)
        {
            Row row = rows[i];
            bool on = i == chooser.Selected;
            if (row.border != null) row.border.color = !on ? Grey : deleting == i ? Red : Cyan;
            row.middle.color = on ? Hot : Dim;
            if (title && i < saves.Length) DrawSlot(row, i, on);
        }
    }

    void DrawSlot(Row row, int i, bool on)
    {
        SaveData save = saves[i];
        bool asking = deleting == i, filled = states[i] != SaveFiles.State.Empty;
        string name = save != null ? HeroName.Clean(save.heroName) : "";
        row.top.text = save == null ? "" : name != "" ? $"{name}  Level {save.level}" : $"Level {save.level} Swordsman";
        row.top.color = on ? Hot : Normal;
        row.bottom.text = asking ? "Delete for good?" : save != null ? $"{Zones.NameOf(save.zone)}  {Played(save.seconds)}" : "";
        row.bottom.color = asking ? Red : Dim;
        row.action.text = asking ? "Del  Yes, delete" : save != null && on ? "F  Continue" : "";
        row.delete.text = asking ? "Keep" : filled && on ? "Delete" : "";
        row.delete.color = asking ? Hot : Dim;
        row.middle.text = asking || save != null ? "" : states[i] == SaveFiles.State.Newer ? "Save from a newer version"
                        : filled ? "This save can't be read" : "New game";
    }

    static string Played(float seconds)
    {
        int minutes = Mathf.Max(1, (int)(seconds / 60f));
        return minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60} min";
    }
}
