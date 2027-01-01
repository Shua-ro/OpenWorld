using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The three title pages: the main menu, the hero cards for a new game, and the saved games.
/// GameMenu.Title() runs it and takes the answer. Built by Tools > OpenWorld > Build Game Menu.
/// The classes come from HeroClasses.asset.
/// </summary>
public class TitleScreen : MonoBehaviour
{
    enum Page { Main, Heroes, Load }

    /// <summary>A text and its hard shadow.</summary>
    [Serializable]
    public class Label
    {
        public TMP_Text text, shadow;

        public void Set(string words, Color color)
        {
            text.text = shadow.text = words;
            text.color = color;
        }
    }

    [Serializable]
    public class Card
    {
        public RectTransform box;
        public Image edge, line, fill, glow, shadow, portrait;
        public GameObject window;       // the portrait before the sunset
        public Label mark, title, weapon;
    }

    [Serializable]
    public class Slot
    {
        public RectTransform box;
        public Image edge, fill, glow;
        public Label top, bottom, middle, action, delete;
    }

    [Header("Set by the builder")]
    public HeroClasses classes;
    public TitleBackdrop backdrop;
    public GameObject mainPage, mainWords, heroesPage, loadPage;
    public RectTransform[] mainRows;    // New game, Load game, Settings, Quit
    public Label[] mainLabels;
    public RectTransform marker;        // gold bar and glow beside the chosen row
    public Card[] cards;
    public Label sentence;
    public Slot[] slots;
    public Label full;                  // "All three slots are full"
    public RectTransform heroesBack, loadBack; // the words "Esc  Back", for the mouse

    static readonly Color Gold = new Color32(255, 206, 122, 255), GoldText = new Color32(255, 232, 176, 255);
    static readonly Color Cream = new Color32(250, 236, 214, 255), Soft = new Color32(214, 196, 206, 255);
    static readonly Color Off = new Color32(116, 102, 124, 255), OffChosen = new Color32(156, 142, 156, 255);
    static readonly Color CardEdge = new Color32(112, 96, 132, 255), CardFill = new Color32(32, 24, 50, 255), CardFillOn = new Color32(40, 28, 60, 255), Later = new Color32(160, 146, 176, 255);
    static readonly Color White = new Color32(240, 248, 255, 255), Light = new Color32(226, 228, 232, 255), Dim = new Color32(180, 188, 210, 255), Empty = new Color32(140, 150, 176, 255);
    static readonly Color SlotEdge = new Color32(74, 84, 116, 255), SlotFill = new Color32(22, 28, 50, 255), SlotFillOn = new Color32(10, 18, 40, 255);
    static readonly Color Violet = new Color32(186, 190, 255, 255), Red = new Color32(226, 110, 98, 255);

    const float RowStep = 36f, CardLift = 14f, LiftTime = 0.12f, BobTime = 4f;
    static readonly float[] CardRest = { 92f, 88f, 92f, 92f }; // when nothing moves

    readonly SaveFiles.State[] states = new SaveFiles.State[SaveFiles.Slots];
    readonly SaveData[] saves = new SaveData[SaveFiles.Slots];
    readonly MenuChooser chooser = new();
    RectTransform[] cardBoxes, slotBoxes;
    Vector2[] cardHome, labelHome;
    float[] lift;
    Vector2 markerHome;
    GameMenu menu;
    Page page, heroesFrom;
    int deleting = -1, newSlot;
    bool picked, showFull;

    public int PickedSlot { get; private set; }
    public SaveData PickedSave { get; private set; }    // null = a new game
    public Hero PickedHero { get; private set; }

    void Awake()
    {
        cardBoxes = Array.ConvertAll(cards, c => c.box);
        slotBoxes = Array.ConvertAll(slots, s => s.box);
        cardHome = Array.ConvertAll(cards, c => c.box.anchoredPosition);
        labelHome = Array.ConvertAll(mainLabels, l => ((RectTransform)l.text.transform.parent).anchoredPosition);
        markerHome = marker.anchoredPosition;
        lift = new float[cards.Length];
        skies = new Sprite[cards.Length];
        DrawFaces();
    }

    Sprite[] skies; // the sunset behind each card's classic portrait

    /// <summary>The portraits on the class cards, as <see cref="GameSettings.NewPortraits"/> says.</summary>
    public void DrawFaces()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            var entry = classes.entries[i];
            bool classic = !GameSettings.NewPortraits && entry.classicPortrait != null;
            var face = classic ? entry.classicPortrait : entry.portrait;
            cards[i].window.SetActive(face != null);
            cards[i].portrait.sprite = face;
            // The classic one stands in the sunset; the close-up is whole, 2 units for each of its drawn pixels, on a blue mat.
            bool close = !classic && entry.classicPortrait != null;
            var r = cards[i].portrait.rectTransform;
            r.sizeDelta = Vector2.one * (close ? 96f : 108f);
            r.anchoredPosition = close ? new Vector2(4f, -11f) : new Vector2(-2f, -10f);
            if (cards[i].window.transform.Find("Sky") is Transform sky)
            {
                var image = sky.GetComponent<Image>();
                if (skies[i] == null) skies[i] = image.sprite;
                image.sprite = close ? null : skies[i];
                image.color = close ? new Color32(47, 73, 123, 255) : Color.white;
            }
            cards[i].mark.Set(face != null ? "" : "?", cards[i].mark.text.color);
        }
    }

    /// <summary>Shows the title until a game is picked.</summary>
    public IEnumerator Run(GameMenu owner)
    {
        menu = owner;
        picked = false;
        gameObject.SetActive(true);
        ReadSlots();
        Open(Page.Main, AnySave ? 1 : 0);
        backdrop.Show(null, true);
        while (!picked)
        {
            // One page takes input per frame: a page that opens now sees the next key press, not this one.
            menu.Fit();
            if (menu.Controls.IsOpen && !menu.SettingsOpen) menu.Controls.Tick(); // which control mode, at a new game
            else if (menu.SettingsOpen)
            {
                menu.SettingsInput();
                if (!menu.SettingsOpen) Open(Page.Main, 2);
            }
            else if (page == Page.Main) MainInput();
            else if (page == Page.Heroes) HeroesInput();
            else LoadInput();
            MoveCards();
            yield return null;
        }
        gameObject.SetActive(false);
    }

    void Open(Page next, int selected)
    {
        page = next;
        deleting = -1;
        showFull = false;
        mainPage.SetActive(next == Page.Main);
        mainWords.SetActive(true);
        heroesPage.SetActive(next == Page.Heroes);
        loadPage.SetActive(next == Page.Load);
        chooser.Begin(selected);
        for (int i = 0; i < lift.Length; i++) lift[i] = i == selected ? 1f : 0f;
        Draw();
    }

    void Draw()
    {
        if (page == Page.Main) DrawMain();
        else if (page == Page.Heroes) DrawHeroes();
        else DrawLoad();
    }

    // ------------------------------------------------------------ saves

    void ReadSlots()
    {
        for (int i = 0; i < saves.Length; i++) states[i] = SaveFiles.Read(i, out saves[i]);
    }

    // One that can't be read counts too: it can still be deleted.
    bool AnySave => Array.Exists(states, s => s != SaveFiles.State.Empty);
    int FirstEmpty => Array.IndexOf(states, SaveFiles.State.Empty);

    int Newest()
    {
        int best = -1;
        for (int i = 0; i < saves.Length; i++)
            if (saves[i] != null && (best < 0 || string.CompareOrdinal(saves[i].savedAt, saves[best].savedAt) > 0)) best = i;
        return best >= 0 ? best : Mathf.Max(0, Array.FindIndex(states, s => s != SaveFiles.State.Empty));
    }

    // ------------------------------------------------------------ main menu

    void MainInput()
    {
        if (!chooser.Choose(mainRows, Draw)) return;
        if (chooser.Selected == 1 && !AnySave) { Sfx.Play(Sound.Refused); return; }
        if (chooser.Selected == 2) { menu.OpenSettings(); mainWords.SetActive(false); return; }
        if (chooser.Selected == 3) { GameMenu.Quit(); return; }

        Sfx.Play(Sound.Click);
        if (chooser.Selected == 0 && FirstEmpty >= 0) { NewGame(FirstEmpty, Page.Main); return; }
        bool noRoom = chooser.Selected == 0; // never over an old game
        Open(Page.Load, Newest());
        showFull = noRoom;
        Draw();
    }

    void DrawMain()
    {
        backdrop.Show(null);
        for (int i = 0; i < mainLabels.Length; i++)
        {
            bool on = i == chooser.Selected, off = i == 1 && !AnySave;
            ((RectTransform)mainLabels[i].text.transform.parent).anchoredPosition = labelHome[i] + (on ? new Vector2(12f, 0f) : Vector2.zero);
            mainLabels[i].text.color = off ? (on ? OffChosen : Off) : on ? GoldText : Soft;
        }
        marker.anchoredPosition = markerHome + Vector2.down * (RowStep * chooser.Selected);
    }

    // ------------------------------------------------------------ hero cards

    void NewGame(int slot, Page from)
    {
        newSlot = slot;
        heroesFrom = from;
        Open(Page.Heroes, Mathf.Max(0, Array.FindIndex(classes.entries, e => e.playable)));
    }

    void HeroesInput()
    {
        if (GameInput.CancelPressed || (GameInput.ClickPressed && MenuChooser.Over(heroesBack)))
        {
            Sfx.Play(Sound.Click);
            if (heroesFrom == Page.Load) Open(Page.Load, newSlot);
            else Open(Page.Main, 0);
            return;
        }
        if (!chooser.Choose(cardBoxes, Draw, sideways: true)) return;
        var entry = classes.entries[chooser.Selected];
        if (!entry.playable) { Sfx.Play(Sound.Refused); return; }
        Sfx.Play(Sound.Click);
        menu.Controls.AskMode(chosen => { if (chosen) Pick(newSlot, null, entry.hero); });
    }

    void DrawHeroes()
    {
        backdrop.Show(null);
        for (int i = 0; i < cards.Length; i++)
        {
            Card card = cards[i];
            var entry = classes.entries[i];
            bool on = i == chooser.Selected;
            card.edge.color = card.line.color = on ? Gold : CardEdge;
            card.fill.color = on ? CardFillOn : CardFill;
            card.glow.enabled = on;
            card.shadow.color = new Color(1f, 1f, 1f, on ? 1f : 0.88f);
            card.title.Set(entry.title, on ? GoldText : Soft);
            card.weapon.Set(entry.playable ? entry.weapon : "Coming later", on ? Cream : Later);
        }
        var chosen = classes.entries[chooser.Selected];
        sentence.Set(chosen.playable ? chosen.sentence : "Coming later", Cream);
    }

    void MoveCards()
    {
        if (page != Page.Heroes) return;
        bool moving = GameSettings.HighGraphics;
        float unit = menu.scaler.scaleFactor;
        for (int i = 0; i < cards.Length; i++)
        {
            float goal = i == chooser.Selected ? 1f : 0f;
            lift[i] = moving ? Mathf.MoveTowards(lift[i], goal, Time.unscaledDeltaTime / LiftTime) : goal;
            // Up and down by 2, each out of step with the next.
            float y = moving ? 90f + 2f * Mathf.Sin((Time.unscaledTime / BobTime + i * 0.3f) * 2f * Mathf.PI) : CardRest[i % CardRest.Length];
            y -= CardLift * Mathf.SmoothStep(0f, 1f, lift[i]);
            cards[i].box.anchoredPosition = cardHome[i] + Vector2.down * (Mathf.Round(y * unit) / unit);
        }
    }

    // ------------------------------------------------------------ saved games

    void LoadInput()
    {
        int selected = chooser.Selected;
        if (deleting >= 0)
        {
            // Needs its own key, and a double click lands on Keep: nobody deletes a hero by accident.
            bool yes = GameInput.ClickPressed && MenuChooser.Over(slots[deleting].action.text.rectTransform);
            if (GameInput.DeletePressed || yes) { SaveFiles.Delete(deleting); ReadSlots(); showFull = false; }
            else if (!GameInput.CancelPressed && !GameInput.ClickPressed) return;
            deleting = -1;
            Draw();
            Sfx.Play(Sound.Click);
            return;
        }
        if (GameInput.CancelPressed || (GameInput.ClickPressed && MenuChooser.Over(loadBack)))
        {
            Sfx.Play(Sound.Click);
            Open(Page.Main, AnySave ? 1 : 0);
            return;
        }

        bool filled = states[selected] != SaveFiles.State.Empty;
        bool clickedDelete = GameInput.ClickPressed && MenuChooser.Over(slots[selected].delete.text.rectTransform);
        if (filled && (GameInput.DeletePressed || clickedDelete)) { deleting = selected; Draw(); Sfx.Play(Sound.Click); return; }

        if (!chooser.Choose(slotBoxes, Draw)) return;
        selected = chooser.Selected;
        SaveData save = saves[selected];
        if (states[selected] == SaveFiles.State.Empty) { Sfx.Play(Sound.Click); NewGame(selected, Page.Load); }
        else if (save == null) Sfx.Play(Sound.Refused); // only Delete works on it
        else Pick(selected, save, (Hero)save.hero);
    }

    void DrawLoad()
    {
        SaveData chosen = saves[chooser.Selected];
        backdrop.Show(chosen != null ? classes.Of((Hero)chosen.hero)?.savePicture : null);
        full.Set(showFull ? "All three slots are full. Delete one first." : "", Gold);
        for (int i = 0; i < slots.Length; i++) DrawSlot(slots[i], i, i == chooser.Selected);
    }

    void DrawSlot(Slot slot, int i, bool on)
    {
        SaveData save = saves[i];
        var entry = save != null ? classes.Of((Hero)save.hero) : null;
        bool asking = deleting == i, filled = states[i] != SaveFiles.State.Empty;
        Color accent = asking ? Red : entry != null ? entry.accent : Violet;
        slot.edge.color = on ? accent : SlotEdge;
        slot.fill.color = on ? SlotFillOn + new Color(accent.r, accent.g, accent.b, 0f) * 0.12f : SlotFill;
        slot.glow.enabled = on;
        slot.glow.color = accent;

        string name = save != null ? HeroName.Clean(save.heroName) : "";
        if (name == "") name = entry != null ? entry.title : "Hero";
        slot.top.Set(save != null ? $"{name}  Level {save.level}" : "", on ? White : Light);
        slot.bottom.Set(asking ? "Delete for good?" : save != null ? $"{Zones.NameOf(save.zone)}  {Played(save.seconds)}" : "", asking ? Red : Dim);
        slot.action.Set(asking ? "Del  Yes, delete" : save != null && on ? "F  Continue" : "", White);
        slot.delete.Set(asking ? "Keep" : filled && on ? "Delete" : "", asking ? White : Dim);
        slot.middle.Set(asking || save != null ? "" : states[i] == SaveFiles.State.Newer ? "Save from a newer version"
                      : filled ? "This save can't be read" : "Empty", on ? White : Empty);
    }

    static string Played(float seconds)
    {
        int minutes = Mathf.Max(1, (int)(seconds / 60f));
        return minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60} min";
    }

    void Pick(int slot, SaveData save, Hero hero)
    {
        Sfx.Play(Sound.Click);
        PickedSlot = slot;
        PickedSave = save;
        PickedHero = hero;
        picked = true;
    }
}
