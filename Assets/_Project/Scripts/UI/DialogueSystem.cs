using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Global NPC conversation box. Built by Tools > OpenWorld > Build Dialogue UI.
/// The words are text files (<see cref="Talks"/>); scenes play one with StoryScene.Say(id), NPCs with <see cref="NpcDialogue"/>.
/// Pauses the game, hides the HUD, types text out, shows choices, asks the hero's name, sets story flags.
/// The hero's face is on the left, the other one on the right; whoever listens is dark. A thought, a line that begins with "(",
/// has no box: only his face and the words over a dark fade. Someone without a face gets a small bubble over his figure.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }
    public static event Action Started, Ended;

    [Header("UI (set by the builder)")]
    public GameObject DialogueSys;          // everything: shown while talking
    public CanvasGroup talk, think;         // the box with its faces, and the thoughts without one
    public SpeakerFace heroFace, otherFace, thinkFace;
    public RectTransform nameTab, textPanel;
    public TMP_Text nameText, bodyText, thoughtText;
    public RectTransform continueArrow, thoughtArrow;
    public RawImage edges, darkness;        // darker away from the speakers; under a thought
    public RectTransform bubble;            // over a speaker without a face
    public RectTransform choicePanel;
    public Image[] choiceRows = new Image[0];
    public TMP_Text[] choiceTexts = new TMP_Text[0];
    public NameEntry nameEntry;
    [Tooltip("Faded out while talking (the HUD / hotbar canvas).")]
    public CanvasGroup[] hideWhileTalking = new CanvasGroup[0];

    [Header("Feel")]
    public float secondsPerChar = 0.035f;
    public Color choiceHighlight = new Color(1f, 0.85f, 0.55f, 0.6f);

    public bool IsOpen { get; private set; }
    /// <summary>The line on show, from 0, counted in the order of the file.</summary>
    public int Line => line.number;
    /// <summary>One more with every line that comes on, also when a jump shows the same one again.</summary>
    public int Shown { get; private set; }
    /// <summary>The marks that came with the line on show.</summary>
    public readonly System.Collections.Generic.List<string> Marks = new();
    /// <summary>Frame the box closed on, so the same F press doesn't reopen it.</summary>
    public int ClosedFrame { get; private set; } = -1;

    Talk data;
    string endFlag;
    TalkLine line;
    int step;                // where the talk goes on after this line
    readonly System.Collections.Generic.List<TalkChoice> choices = new(); // of this line, those that can be picked now
    int visible, selected, openedFrame;
    float typeTimer;
    Sound voice;             // whose blips the text makes
    float voiceVolume;
    int sinceBlip;
    bool recorded;           // this line is spoken: no blips
    float pace = 1f;         // of the letters: a spoken line ends together with its text
    bool typing;
    float beat;              // seconds left of the face before the words (@before)
    float hold;              // seconds the line stays at least (a glare, @listener)
    Vector2 arrowHome, thoughtArrowHome;

    float read;               // seconds since the line was complete, when it goes on by itself
    bool ByItself => data != null && data.auto > 0f;
    bool thinking;            // this line is a thought
    float shown, rise, mix;   // how far it has come in, how far up, and from talk (0) to thought (1)
    Transform figure;         // who speaks when there is no face
    SpriteRenderer figureLook;
    Vector2 middle;           // of the light, in canvas units
    // Faces seen since the zone was loaded: whoever takes part again is there from the first line on.
    Person other;
    // The portrait each one has shown last in this talk (by Person.faces), for the small figure in the world.
    readonly System.Collections.Generic.Dictionary<string, Sprite> worn = new();
    const float Pause = 4f; // seconds a story scene may be quiet between two pieces of one talk
    Sprite otherPicture, heroPicture;
    bool otherHere, heroHere, otherHidden; // hidden: a dark shape while the name is still "???"
    float closedAt = float.NegativeInfinity;
    Canvas canvas;

    TMP_Text Words => thinking ? thoughtText : bodyText;
    RectTransform Arrow => thinking ? thoughtArrow : continueArrow;

    void Awake()
    {
        Instance = this;
        canvas = GetComponent<Canvas>();
        SceneManager.sceneLoaded += ForgetFaces;
    }

    void OnDestroy() => SceneManager.sceneLoaded -= ForgetFaces;

    void ForgetFaces(Scene scene, LoadSceneMode mode) { other = null; otherPicture = heroPicture = null; closedAt = float.NegativeInfinity; worn.Clear(); }

    /// <summary>In a scene, before a talk with somebody else: the last one to talk with him isn't beside him any more.</summary>
    public void ForgetOther() { other = null; otherPicture = null; }

    bool SceneGoesOn => StoryScene.Running && Time.unscaledTime - closedAt < Pause;

    /// <summary>The portrait this one is wearing right now, or null: no talk, or no face.</summary>
    public Sprite Wearing(string whose) => (IsOpen || SceneGoesOn) && worn.TryGetValue(whose, out var face) ? face : null;

    void Wear(TalkLine l, Sprite picture)
    {
        if (!l.person.IsHero && !string.IsNullOrEmpty(l.person.faces))
            worn[l.person.faces] = !l.unknown && SpeakerFace.Fits(picture) ? picture : null;
    }

    void Start()
    {
        if (DialogueSys != null) DialogueSys.SetActive(false);
        arrowHome = continueArrow.anchoredPosition;
        thoughtArrowHome = thoughtArrow.anchoredPosition;
        edges.texture = EdgesPicture();
        darkness.texture = DarknessPicture();
    }

    // ------------------------------------------------------------ open / close

    /// <summary>F beside an NPC. Nothing happens if they have nothing to say.</summary>
    public void EnterDialogue(Collider2D npc)
    {
        var one = npc.GetComponentInParent<NpcDialogue>();
        if (one != null) StartDialogue(one.Current, one.transform);
    }

    /// <param name="who">The figure of someone without a face: it gets the bubble.</param>
    /// <param name="flagAtEnd">A story flag for when it was played to its end, not broken off.</param>
    public void StartDialogue(Talk talk, Transform who = null, string flagAtEnd = null)
    {
        if (IsOpen || RespawnManager.IsDying || talk == null || talk.lines.Count == 0) return;
        data = talk;
        endFlag = flagAtEnd;
        line = talk.lines[0];
        if (!SceneGoesOn) worn.Clear();
        IsOpen = true;
        openedFrame = Time.frameCount;
        figure = who;
        figureLook = who != null ? who.GetComponentInChildren<SpriteRenderer>() : null;
        bubble.gameObject.SetActive(false); // the last talk may have ended with it
        MeetFaces();
        if (shown <= 0f) { rise = 0f; heroFace.Hide(); otherFace.Hide(); thinkFace.Hide(); middle = Middle(); }
        if (DialogueSys != null) DialogueSys.SetActive(true);
        foreach (var g in hideWhileTalking) if (g != null) { g.alpha = 0f; g.blocksRaycasts = false; }
        if (!ByItself) GamePause.Request(this);
        edges.enabled = !ByItself; // the picture goes on: only darker behind the words
        Sfx.Play(Sound.WindowOpen);
        Started?.Invoke();
        step = 0;
        Continue(first: true);
    }

    // Wired to the old quit button in the UI scene: keep this name.
    public void QuitDialogue()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Sfx.Hush();
        ClosedFrame = Time.frameCount;
        closedAt = Time.unscaledTime;
        Sfx.Play(Sound.WindowClose);
        if (nameEntry != null) nameEntry.Close();
        SetChoices(false);
        foreach (var g in hideWhileTalking) if (g != null) { g.alpha = 1f; g.blocksRaycasts = true; }
        GamePause.Release(this);
        Ended?.Invoke();
    }

    /// <summary>Closed and gone in the same frame: for death and travelling. QuitDialogue lets it fade.</summary>
    public void CloseNow()
    {
        QuitDialogue();
        shown = 0f;
        if (DialogueSys != null) DialogueSys.SetActive(false);
    }

    // ------------------------------------------------------------ flow

    // On from this step to the next spoken line. What stands between is done when the talk gets there.
    void Continue(bool first = false)
    {
        Marks.Clear();
        for (int done = 0; step < data.steps.Count; done++)
        {
            if (done > 1000) { Debug.LogError($"[Talks] {data.id} goes round in circles."); break; }
            var now = data.steps[step++];
            switch (now.kind)
            {
                case TalkStep.Kind.Line: ShowLine(now.line, first); return;
                case TalkStep.Kind.Mark: Marks.Add(now.word); break;
                case TalkStep.Kind.Set: StoryFlags.Set(now.word); break;
                case TalkStep.Kind.End: step = data.steps.Count; break;
                case TalkStep.Kind.GoTo: if (now.when == null || now.when.Holds) step = StepOf(now.word); break;
            }
        }
        Finished();
    }

    int StepOf(string label) => label == TalkParser.End ? data.steps.Count : data.labels[label];

    // Played to its end, not broken off by a skip, a death or travelling.
    void Finished()
    {
        StoryFlags.Set(endFlag);
        if (data.once) StoryFlags.Set(data.PlayedFlag);
        QuitDialogue();
    }

    void ShowLine(TalkLine l, bool first)
    {
        if (!first) Sfx.Play(Sound.Click); // the first line comes with the box opening
        line = l;
        Shown++;
        choices.Clear();
        choices.AddRange(l.choices.FindAll(c => c.when == null || c.when.Holds));

        // Who it is goes by the line ("You"), never by the name shown: the player may be called Elda too.
        bool playerTalks = l.person.IsHero;
        string words = HeroName.Fill(l.IsThought ? $"<i>{l.text}</i>" : l.text);
        bool wasThinking = thinking;
        thinking = l.IsThought;
        if (first && shown <= 0f) mix = thinking ? 1f : 0f;

        beat = thinking ? 0f : l.beat;
        var picture = beat > 0f ? Talks.FaceOf(l, l.before) : Talks.FaceOf(l);
        bool hasFace = SpeakerFace.Fits(picture);
        Wear(l, picture);
        if (hasFace && playerTalks) heroPicture = picture;
        else if (hasFace) { otherPicture = picture; other = l.person; otherHere = true; otherHidden = l.unknown; }
        if (thinking) { if (hasFace) thinkFace.Show(picture, true, playerTalks ? HisTint : HerTint); else thinkFace.Hide(); PlaceChoices(96); }
        else
        {
            nameText.text = playerTalks ? HeroName.Speaker : l.unknown ? "???" : l.person.shows;
            // Nobody listens beside a speaker without a face: the name would seem to belong to the wrong one.
            bool left = hasFace && (playerTalks || heroHere && heroPicture != null), right = hasFace && (!playerTalks || otherHere);
            if (left) heroFace.Show(heroPicture, playerTalks, HisTint); else heroFace.Hide();
            if (right) otherFace.Show(otherPicture, !playerTalks, HerTint); else otherFace.Hide();
            Arrange(left, right, hasFace && !playerTalks);
            // Her face beside his words, changed at once: a glare only he sees.
            if (l.listens != "" && right && other != null && SpeakerFace.Fits(Talks.FaceOf(other, l.listens)))
            {
                var listening = Talks.FaceOf(other, l.listens);
                otherFace.Snap(listening, l.glare > 0f);
                if (l.glare <= 0f) otherPicture = listening; // a glare is gone with the next line
                else hold = l.glare;
            }
            nameTab.gameObject.SetActive(nameText.text != ""); // no name: the narrator, or something written
        }
        bubble.gameObject.SetActive(!thinking && !hasFace && !playerTalks && !l.person.silent && figureLook != null);

        foreach (var (who, name) in l.emotes)
            if (figure != null && who == l.person.id && string.IsNullOrEmpty(l.person.faces)) Emote.Show(figure, name);
            else Emote.Show(Talks.Somebody(who), name);

        if (l.glare <= 0f) hold = 0f;
        FitWords(words);
        voice = l.person.sound;
        voiceVolume = l.person.silent ? 0f : thinking ? 0.65f : 1f; // nobody is talking
        sinceBlip = LettersPerBlip;
        if (beat > 0f) recorded = false; else SpeakLine();
        visible = 0; typing = true; read = 0f;
        typeTimer = shown < 1f ? -0.25f : thinking != wasThinking ? -0.15f : 0f; // the box first, then the words
        SetChoices(false);
        continueArrow.gameObject.SetActive(false);
        thoughtArrow.gameObject.SetActive(false);
        if (recorded) typeTimer = Mathf.Max(typeTimer, -0.1f);
        if (l.askName && HeroName.Known) FinishTyping(); // "No, wait.": straight back to typing
    }

    // Now his own face, and the words.
    void EndBeat()
    {
        beat = 0f;
        var picture = Talks.FaceOf(line);
        Wear(line, picture);
        if (SpeakerFace.Fits(picture))
        {
            if (line.person.IsHero) heroFace.Show(heroPicture = picture, true, HisTint);
            else otherFace.Show(otherPicture = picture, true, HerTint);
        }
        SpeakLine();
        typeTimer = -0.15f;
    }

    Color HisTint => data.dark && !line.lit ? SpeakerFace.VeryDark : Color.white;
    Color HerTint => otherHidden || data.dark ? SpeakerFace.Shape : Color.white;

    // Who is there from the first line on: he always, someone else only if he has shown his face here before.
    // A scene tells one talk in several pieces: right after the last piece both are still there, whoever has the words.
    const float SameTalk = 10f; // seconds

    void MeetFaces()
    {
        heroHere = otherHere = false;
        otherHidden = data.lines.Exists(l => l.unknown); // the next talk shows the face
        Sprite first = null;
        foreach (var l in data.lines)
        {
            if (!l.person.IsHero) { otherHere |= otherPicture != null && l.person == other; continue; }
            if (first == null && SpeakerFace.Fits(Talks.FaceOf(l))) first = Talks.FaceOf(l);
        }
        if (heroPicture == null) heroPicture = first;
        heroHere = first != null;
        if (Time.unscaledTime - closedAt < SameTalk) { heroHere |= heroPicture != null; otherHere |= otherPicture != null; }
    }

    const float FaceSpace = 105f; // what a face takes from the box's end

    void Arrange(bool left, bool right, bool nameRight)
    {
        textPanel.offsetMin = new Vector2(left ? FaceSpace + 16 : 20, textPanel.offsetMin.y);
        textPanel.offsetMax = new Vector2(right ? -FaceSpace - 16 : -20, textPanel.offsetMax.y);
        nameText.fontSize = PixelSize(IdealPixels);
        float width = Mathf.Ceil(nameText.GetPreferredValues(nameText.text).x) + 16;
        nameTab.sizeDelta = new Vector2(width, nameTab.sizeDelta.y);
        nameTab.anchorMin = nameTab.anchorMax = nameTab.pivot = new Vector2(nameRight ? 1f : 0f, 1f);
        nameTab.anchoredPosition = new Vector2(nameRight ? -FaceSpace - 12 : left ? FaceSpace + 12 : 12, nameTab.anchoredPosition.y);
        PlaceChoices(right ? 126 : 96);
    }

    // Choices and the name entry stand above the box, or above the face on the right.
    void PlaceChoices(float above)
    {
        choicePanel.anchoredPosition = new Vector2(choicePanel.anchoredPosition.x, above);
        if (nameEntry != null) ((RectTransform)nameEntry.transform).anchoredPosition = new Vector2(choicePanel.anchoredPosition.x, above);
    }

    // The font stays sharp at whole screen pixels per dot: about 1.33 canvas units each, 4 pixels at 1920x1080.
    int IdealPixels => Mathf.Max(1, Mathf.RoundToInt(canvas.scaleFactor * 4f / 3f));
    float PixelSize(int pixels) => 16f * pixels / canvas.scaleFactor;

    // As big as the font likes to be, smaller only if a long line would not fit.
    void FitWords(string words)
    {
        var text = Words;
        text.text = words;
        text.maxVisibleCharacters = 0;
        var room = text.rectTransform.rect;
        for (int pixels = IdealPixels; pixels >= 1; pixels--)
        {
            text.fontSize = PixelSize(pixels);
            if (text.GetPreferredValues(words, room.width, 0f).y <= room.height) break;
        }
        text.ForceMeshUpdate();
    }

    // ------------------------------------------------------------ movement and light (unscaled: the game is paused)

    const float ComeIn = 0.35f, GoOut = 0.2f, Slowly = 0.6f, Change = 0.25f, Rise = 20f;
    const float HeadAt = 0.7f; // the top of the hair in a picture of a person: above it the cell is empty

    void Animate()
    {
        if (!DialogueSys.activeSelf) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        shown = Mathf.MoveTowards(shown, IsOpen ? 1f : 0f, dt / (ByItself ? Slowly : IsOpen ? ComeIn : GoOut));
        if (shown <= 0f && !IsOpen) { DialogueSys.SetActive(false); return; }
        if (IsOpen) rise = Mathf.MoveTowards(rise, 1f, dt / ComeIn);
        mix = Mathf.MoveTowards(mix, thinking ? 1f : 0f, dt / Change);
        Draw();
        heroFace.Tick(dt); otherFace.Tick(dt); thinkFace.Tick(dt);
        middle = Vector2.Lerp(middle, Middle(), 1f - Mathf.Exp(-8f * dt));
    }

    void Draw()
    {
        float there = Smooth(shown), thought = Smooth(mix);
        var all = DialogueSys.GetComponent<CanvasGroup>();
        all.alpha = there;
        all.blocksRaycasts = IsOpen;
        talk.alpha = 1f - thought;
        think.alpha = thought;
        ((RectTransform)talk.transform).anchoredPosition = new Vector2(0f, (Smooth(rise) - 1f) * Rise);

        Vector2 size = ((RectTransform)canvas.transform).rect.size, light = new Vector2(748f, 532f); // the whole picture of the light
        edges.uvRect = new Rect(0.5f - middle.x / light.x, 0.5f - middle.y / light.y, size.x / light.x, size.y / light.y);
        if (bubble.gameObject.activeSelf && figureLook != null)
        {
            var body = figureLook.bounds;
            Vector2 head = OnCanvas(new Vector3(body.center.x, body.min.y + body.size.y * HeadAt, 0f));
            head.y = Mathf.Min(head.y, size.y - 20f); // he may stand at the edge of the picture
            bubble.anchoredPosition = head + Vector2.up * (Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f ? 3f : 4f);
        }
    }

    static float Smooth(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

    Vector2 OnCanvas(Vector3 place)
    {
        var lens = Camera.main;
        return lens == null ? ((RectTransform)canvas.transform).rect.size / 2f : (Vector2)lens.WorldToScreenPoint(place) / canvas.scaleFactor;
    }

    // Between him and the figure that speaks.
    Vector2 Middle()
    {
        if (Player.Instance == null) return ((RectTransform)canvas.transform).rect.size / 2f;
        Vector2 him = OnCanvas(Player.Instance.transform.position);
        return bubble.gameObject.activeSelf && figureLook != null ? (him + OnCanvas(figureLook.bounds.center)) / 2f : him;
    }

    // Clear in the middle, darker outside. It is stretched, and its rim goes on past the picture.
    static Texture2D EdgesPicture()
    {
        const int N = 128;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float far = new Vector2(x + 0.5f - N / 2f, y + 0.5f - N / 2f).magnitude / (N / 2f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.27f, 0.75f, far))));
            }
        t.Apply();
        return t;
    }

    static Texture2D DarknessPicture()
    {
        const int N = 64;
        var t = new Texture2D(1, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < N; y++) t.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.48f, 1f, (y + 0.5f) / N))));
        t.Apply();
        return t;
    }

    void FinishTyping()
    {
        typing = false;
        for (int i = visible; i < Words.textInfo.characterCount; i++) if (!recorded && IsBlocked(i)) { Sfx.Play(Sound.Static); break; } // he skipped to the end
        Words.maxVisibleCharacters = int.MaxValue;
        bool hasChoices = choices.Count > 0, asks = line.askName && nameEntry != null;
        SetChoices(hasChoices);
        if (asks) nameEntry.Open(HeroName.Value);
        Arrow.gameObject.SetActive(!hasChoices && !asks && !ByItself);
    }

    /// <summary>Wired to each choice row's button.</summary>
    public void Choose(int index)
    {
        if (!IsOpen || typing) return;
        if (index < 0 || index >= choices.Count) return;
        var picked = choices[index];
        StoryFlags.Set(picked.setFlag);
        step = StepOf(picked.goTo);
        Continue();
    }

    void SetChoices(bool show)
    {
        // A row clicked earlier stays "selected" in Unity's UI, and Enter would press it again.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        int count = show ? Mathf.Min(choices.Count, choiceRows.Length) : 0;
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
        Animate();
        if (!IsOpen || Time.frameCount == openedFrame || SkipBox.HasKeys) return;

        if (GameInput.CancelPressed && data.canLeave && !ByItself) { Finished(); return; }

        if (hold > 0f) hold -= Time.unscaledDeltaTime;

        if (beat > 0f)
        {
            if ((beat -= Time.unscaledDeltaTime) <= 0f || GameInput.AdvancePressed || GameInput.ClickPressed) EndBeat();
            return;
        }

        if (typing)
        {
            typeTimer += Time.unscaledDeltaTime;
            while (typing && typeTimer >= Delay() * pace)
            {
                typeTimer -= Delay() * pace;
                visible++;
                Words.maxVisibleCharacters = visible;
                Speak();
                if (visible >= Words.textInfo.characterCount) FinishTyping();
            }
            if (typing && !ByItself && (GameInput.AdvancePressed || GameInput.ClickPressed)) { shown = rise = 1f; mix = thinking ? 1f : 0f; Draw(); FinishTyping(); }
        }
        else if (ByItself)
        {
            if ((read += Time.unscaledDeltaTime) >= data.auto && !(recorded && Sfx.Speaking)) Continue();
            return;
        }
        else if (nameEntry != null && nameEntry.IsOpen)
        {
            string name = nameEntry.Tick();
            if (name == null) return;
            HeroName.Set(name);
            nameEntry.Close();
            Continue();
        }
        else if (choicePanel != null && choicePanel.gameObject.activeSelf)
        {
            int count = Mathf.Min(choices.Count, choiceRows.Length);
            if (GameInput.MenuUpPressed) { selected = (selected + count - 1) % count; Highlight(); Sfx.Play(Sound.MenuMove); }
            if (GameInput.MenuDownPressed) { selected = (selected + 1) % count; Highlight(); Sfx.Play(Sound.MenuMove); }
            if (GameInput.AdvancePressed) Choose(selected); // mouse uses the row buttons
        }
        else if (hold <= 0f && (GameInput.AdvancePressed || GameInput.ClickPressed)) Continue();

        Arrow.anchoredPosition = (thinking ? thoughtArrowHome : arrowHome) + Vector2.down * (Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? 0f : 2f);
    }

    const int LettersPerBlip = 2;
    const char Blocked = '\u25A0'; // the word that won't come out: static instead of his voice

    bool IsBlocked(int letter) => Words.textInfo.characterInfo[letter].character == Blocked;

    // The voice: a blip every second letter, none for spaces and marks.
    void Speak()
    {
        sinceBlip++;
        var info = Words.textInfo;
        if (visible <= info.characterCount && IsBlocked(visible - 1))
        {
            if (visible < 2 || !IsBlocked(visible - 2)) Sfx.Play(Sound.Static);
            return;
        }
        if (recorded || voiceVolume <= 0f || sinceBlip < LettersPerBlip || visible > info.characterCount || !char.IsLetterOrDigit(info.characterInfo[visible - 1].character)) return;
        sinceBlip = 0;
        Sfx.Play(voice, voiceVolume);
    }

    // The recording, if there is one: Resources/Voice, named after the conversation and the line. Every other line keeps its blips.
    void SpeakLine()
    {
        Sfx.Hush();
        var clip = Sfx.Recording(data.id, line.number);
        recorded = clip != null;
        pace = 1f;
        if (!recorded) return;
        Sfx.Say(clip, thinking);
        float normal = 0f;
        for (visible = 0; visible < Words.textInfo.characterCount; visible++) normal += Delay();
        visible = 0;
        if (normal > 0f) pace = clip.length / normal;
    }

    // Short pause after punctuation so sentences breathe.
    float Delay()
    {
        if (visible == 0) return secondsPerChar;
        var info = Words.textInfo;
        if (visible > info.characterCount) return secondsPerChar;
        char c = info.characterInfo[visible - 1].character;
        return c == '.' || c == '!' || c == '?' ? secondsPerChar * 8 : c == ',' ? secondsPerChar * 4 : secondsPerChar;
    }
}
