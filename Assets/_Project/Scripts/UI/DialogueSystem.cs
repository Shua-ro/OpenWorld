using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Global NPC conversation box. Built by Tools > OpenWorld > Build Dialogue UI.
/// Start one with StartDialogue(npc) (PlayerInteractor does this on F).
/// Pauses the game, hides the HUD, types text out, shows choices, asks the hero's name, sets story flags.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }
    public static event Action Started, Ended;

    [Header("UI (set by the builder)")]
    public GameObject DialogueSys;          // the whole box: shown while talking
    public GameObject portraitFrame;        // the bordered box on the left
    public Image face;                      // whoever is speaking, inside it
    [Tooltip("Smaller pictures (world sprites) are not shown: only the faces made for the frame and the big paintings.")]
    public int minPortraitPixels = 256;
    public RectTransform nameTab, textPanel;
    public TMP_Text nameText, bodyText;
    public RectTransform continueArrow;
    public RectTransform choicePanel;
    public Image[] choiceRows = new Image[0];
    public TMP_Text[] choiceTexts = new TMP_Text[0];
    public NameEntry nameEntry;
    [Tooltip("Faded out while talking (the HUD / hotbar canvas).")]
    public CanvasGroup[] hideWhileTalking = new CanvasGroup[0];

    [Header("Feel")]
    public float secondsPerChar = 0.035f;
    public Color choiceHighlight = new Color(1f, 0.85f, 0.55f, 0.6f);
    [Tooltip("Used by NPCs without an NpcDialogue.")]
    public DialogueData fallbackDialogue;

    public bool IsOpen { get; private set; }
    /// <summary>The line on show, from 0. A story scene changes poses with it.</summary>
    public int Line => line;
    /// <summary>Frame the box closed on, so the same F press doesn't reopen it.</summary>
    public int ClosedFrame { get; private set; } = -1;

    DialogueData data;
    string npcName;
    Sprite npcPortrait;
    int line, visible, selected, openedFrame;
    float typeTimer;
    Sound voice;             // whose blips the text makes
    float voiceVolume;
    int sinceBlip;
    bool typing;
    Vector2 arrowHome;

    void Awake() => Instance = this;

    void Start()
    {
        if (DialogueSys != null) DialogueSys.SetActive(false);
        if (continueArrow != null) arrowHome = continueArrow.anchoredPosition;
    }

    // ------------------------------------------------------------ open / close

    /// <summary>Old entry point (collider of an NPC tagged "Npc").</summary>
    public void EnterDialogue(Collider2D npc)
    {
        var talk = npc.GetComponentInParent<NpcDialogue>();
        if (talk != null) { StartDialogue(talk); return; }
        var sr = npc.GetComponentInParent<SpriteRenderer>();
        StartDialogue(fallbackDialogue, npc.name, sr != null ? sr.sprite : null);
    }

    /// <summary>Nothing happens if this NPC has nothing to say.</summary>
    public void StartDialogue(NpcDialogue npc) => StartDialogue(npc.Current, npc.DisplayName, npc.Portrait);

    public void StartDialogue(DialogueData dialogue, string speakerName, Sprite portrait)
    {
        if (IsOpen || RespawnManager.IsDying || dialogue == null || dialogue.lines.Length == 0) return;
        data = dialogue; npcName = speakerName; npcPortrait = portrait;
        IsOpen = true;
        openedFrame = Time.frameCount;
        if (DialogueSys != null) DialogueSys.SetActive(true);
        foreach (var g in hideWhileTalking) if (g != null) { g.alpha = 0f; g.blocksRaycasts = false; }
        GamePause.Request(this);
        Sfx.Play(Sound.WindowOpen);
        Started?.Invoke();
        ShowLine(0);
    }

    // Wired to the old quit button in the UI scene: keep this name.
    public void QuitDialogue()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        Sfx.Play(Sound.WindowClose);
        if (nameEntry != null) nameEntry.Close();
        if (DialogueSys != null) DialogueSys.SetActive(false);
        foreach (var g in hideWhileTalking) if (g != null) { g.alpha = 1f; g.blocksRaycasts = true; }
        GamePause.Release(this);
        Ended?.Invoke();
    }

    // ------------------------------------------------------------ flow

    void ShowLine(int index)
    {
        if (index < 0 || index >= data.lines.Length) { QuitDialogue(); return; }
        if (index != 0) Sfx.Play(Sound.Click); // the first line comes with the box opening
        line = index;
        var l = data.lines[line];
        StoryFlags.Set(l.setFlag);

        // Who it is goes by the line ("You"), never by the name shown: the player may be called Elda too.
        bool playerTalks = l.speaker == "You";
        if (nameText != null) nameText.text = playerTalks ? HeroName.Speaker : string.IsNullOrEmpty(l.speaker) ? npcName : l.speaker;
        ShowFace(playerTalks || l.portrait != null ? l.portrait : npcPortrait);
        if (bodyText != null) { bodyText.text = HeroName.Fill(l.text); bodyText.maxVisibleCharacters = 0; bodyText.ForceMeshUpdate(); }
        string who = string.IsNullOrEmpty(l.speaker) ? npcName : l.speaker;
        bool elda = who == "???" ? (npcName + data.name).Contains("Elda") : who != null && who.Contains("Elda"); // "???" until she says her name
        voice = playerTalks ? Sound.VoiceHero : elda ? Sound.VoiceElda : Sound.VoiceOther;
        bool thought = bodyText != null && bodyText.textInfo.characterCount > 0 && bodyText.textInfo.characterInfo[0].character == '(';
        voiceVolume = who == "Tip" || who == "Stone" ? 0f : thought ? 0.65f : 1f; // nobody is talking
        sinceBlip = LettersPerBlip;
        visible = 0; typeTimer = 0f; typing = true;
        SetChoices(false);
        if (continueArrow != null) continueArrow.gameObject.SetActive(false);
        if (l.askName && HeroName.Known) FinishTyping(); // "No, wait.": straight back to typing
    }

    const float FaceSize = 96f; // the window; pictures cut for it (the hero's and Elda's faces) are scaled down to fill it
    // The part of a 768x768 painting that shows: head and shoulders.
    const float CropLeft = 100f, CropTop = 30f, CropSize = 560f, PaintingSize = 768f;

    void ShowFace(Sprite picture)
    {
        if (face == null) return;
        bool shown = picture != null && (Mathf.Approximately(picture.rect.height, FaceSize) || picture.rect.height >= minPortraitPixels);
        bool small = shown && picture.rect.height < PaintingSize; // cut for the frame
        portraitFrame.SetActive(shown);
        if (shown)
        {
            float scale = FaceSize / CropSize;
            var r = face.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = Vector2.one * (small ? FaceSize : PaintingSize * scale);
            r.anchoredPosition = small ? Vector2.zero : new Vector2(-CropLeft, CropTop) * scale;
            face.sprite = picture;
        }
        // Without a face the name and the text take the whole box.
        nameTab.anchoredPosition = new Vector2(shown ? 118 : 8, shown ? 12 : 16);
        textPanel.anchoredPosition = new Vector2(shown ? 118 : 12, -10);
        float width = shown ? 478 : 584;
        textPanel.sizeDelta = new Vector2(width, textPanel.sizeDelta.y);
        bodyText.rectTransform.sizeDelta = new Vector2(width - 28, bodyText.rectTransform.sizeDelta.y);
        arrowHome.x = width - 28;
        continueArrow.anchoredPosition = arrowHome;
    }

    void FinishTyping()
    {
        typing = false;
        for (int i = visible; i < bodyText.textInfo.characterCount; i++) if (IsBlocked(i)) { Sfx.Play(Sound.Static); break; } // he skipped to the end
        if (bodyText != null) bodyText.maxVisibleCharacters = int.MaxValue;
        bool hasChoices = data.lines[line].choices.Length > 0, asks = data.lines[line].askName && nameEntry != null;
        SetChoices(hasChoices);
        if (asks) nameEntry.Open(HeroName.Value);
        if (continueArrow != null) continueArrow.gameObject.SetActive(!hasChoices && !asks);
    }

    void Next()
    {
        var l = data.lines[line];
        if (l.endHere) QuitDialogue(); else ShowLine(line + 1);
    }

    /// <summary>Wired to each choice row's button.</summary>
    public void Choose(int index)
    {
        if (!IsOpen || typing) return;
        var choices = data.lines[line].choices;
        if (index < 0 || index >= choices.Length) return;
        StoryFlags.Set(choices[index].setFlag);
        ShowLine(choices[index].goTo); // -1 ends
    }

    void SetChoices(bool show)
    {
        // A row clicked earlier stays "selected" in Unity's UI, and Enter would press it again.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        var choices = data.lines[line].choices;
        int count = show ? Mathf.Min(choices.Length, choiceRows.Length) : 0;
        if (choicePanel != null)
        {
            choicePanel.gameObject.SetActive(count > 0);
            choicePanel.sizeDelta = new Vector2(choicePanel.sizeDelta.x, 12 + count * 18);
        }
        for (int i = 0; i < choiceRows.Length; i++)
        {
            choiceRows[i].gameObject.SetActive(i < count);
            if (i < count) choiceTexts[i].text = HeroName.Fill(choices[i].text);
        }
        selected = 0;
        Highlight();
    }

    void Highlight()
    {
        for (int i = 0; i < choiceRows.Length; i++)
            choiceRows[i].color = i == selected ? choiceHighlight : Color.clear;
    }

    // ------------------------------------------------------------ input + typing (unscaled: the game is paused)

    void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        if (GameInput.CancelPressed && !data.mustFinish) { QuitDialogue(); return; }

        if (typing)
        {
            typeTimer += Time.unscaledDeltaTime;
            while (typing && typeTimer >= Delay())
            {
                typeTimer -= Delay();
                visible++;
                bodyText.maxVisibleCharacters = visible;
                Speak();
                if (visible >= bodyText.textInfo.characterCount) FinishTyping();
            }
            if (typing && (GameInput.AdvancePressed || GameInput.ClickPressed)) FinishTyping();
        }
        else if (nameEntry != null && nameEntry.IsOpen)
        {
            string name = nameEntry.Tick();
            if (name == null) return;
            HeroName.Set(name);
            nameEntry.Close();
            Next();
        }
        else if (choicePanel != null && choicePanel.gameObject.activeSelf)
        {
            int count = Mathf.Min(data.lines[line].choices.Length, choiceRows.Length);
            if (GameInput.MenuUpPressed) { selected = (selected + count - 1) % count; Highlight(); Sfx.Play(Sound.MenuMove); }
            if (GameInput.MenuDownPressed) { selected = (selected + 1) % count; Highlight(); Sfx.Play(Sound.MenuMove); }
            if (GameInput.AdvancePressed) Choose(selected); // mouse uses the row buttons
        }
        else if (GameInput.AdvancePressed || GameInput.ClickPressed) Next();

        if (continueArrow != null && continueArrow.gameObject.activeSelf)
            continueArrow.anchoredPosition = arrowHome + Vector2.down * (Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? 0f : 2f);
    }

    const int LettersPerBlip = 2;
    const char Blocked = '\u25A0'; // the word that won't come out: static instead of his voice

    bool IsBlocked(int letter) => bodyText.textInfo.characterInfo[letter].character == Blocked;

    // The voice: a blip every second letter, none for spaces and marks.
    void Speak()
    {
        sinceBlip++;
        var info = bodyText.textInfo;
        if (visible <= info.characterCount && IsBlocked(visible - 1))
        {
            if (visible < 2 || !IsBlocked(visible - 2)) Sfx.Play(Sound.Static);
            return;
        }
        if (voiceVolume <= 0f || sinceBlip < LettersPerBlip || visible > info.characterCount || !char.IsLetterOrDigit(info.characterInfo[visible - 1].character)) return;
        sinceBlip = 0;
        Sfx.Play(voice, voiceVolume);
    }

    // Short pause after punctuation so sentences breathe.
    float Delay()
    {
        if (visible == 0 || bodyText == null) return secondsPerChar;
        var info = bodyText.textInfo;
        if (visible > info.characterCount) return secondsPerChar;
        char c = info.characterInfo[visible - 1].character;
        return c == '.' || c == '!' || c == '?' ? secondsPerChar * 8 : c == ',' ? secondsPerChar * 4 : secondsPerChar;
    }
}
