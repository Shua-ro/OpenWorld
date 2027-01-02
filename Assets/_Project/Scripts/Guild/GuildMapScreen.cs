using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Guild's map (card 105), which a clerk opens with <see cref="Show"/>: the land around Ashford, fog over the rest, and the open gates.
/// Click one or go through them with WASD for its details, F or Enter rides there. Dragging moves the map. What he has cleared is paid as it opens.
/// Rules: <see cref="GuildGates"/>. Lives in the UI scene; built by Tools > OpenWorld > Build Guild Map.
/// </summary>
public class GuildMapScreen : MonoBehaviour
{
    public static GuildMapScreen Instance { get; private set; }
    /// <summary>The map is up (or closed this very frame).</summary>
    public static bool IsOpen => Instance != null && Instance.open;

    [Header("Set by the builder")]
    public CanvasScaler scaler;
    public GameObject panel;
    public RectTransform map, gateRoot, closeBox;
    public Image land;
    [Tooltip("Fog around Ashford, then around the Caldmere Empire.")]
    public Sprite[] stages;
    [Tooltip("F to S four times: open, chosen, cleared, locked.")]
    public Sprite[] icons;
    public TMP_Text standing;
    [Header("The sheet")]
    public RectTransform sheet;
    public RectTransform enter, notNow;
    public Image portal;
    public TMP_Text title, rank, state, seen, party, stones, pay, yourRank, enterText;
    [Header("What the Guild paid")]
    public RectTransform paidBox;
    public TMP_Text paid;

    static readonly Vector2 Opening = new(640f, 176f), Size = new(1280f, 960f), Screen_ = new(640f, 360f);
    static readonly Vector2 IconSize = new(34f, 42f), IconFoot = new(17f, 36f);
    static readonly Color Ink = new Color32(62, 46, 38, 255), Red = new Color32(150, 36, 40, 255), Cream = new Color32(245, 236, 226, 255), Dim = new Color32(150, 146, 150, 255);
    const float SheetEdge = 214f, Margin = 40f, Glide = 900f, PaidSeconds = 7f, Frame = 0.07f;
    const int RankCount = 7;

    readonly List<(GuildGate gate, Image icon)> shown = new();
    GuildGate chosen;
    Sprite[] idle;
    Vector2 view, goal, dragFrom; // view: the map's point in the upper left corner
    bool open, held, dragged;
    int openedFrame;
    float paidUntil;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (open) GamePause.Release(this);
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ open and close

    /// <summary>At a clerk's desk. False before he has his card.</summary>
    public bool Show()
    {
        if (open) return true;
        if (!StoryFlags.Has(GuildGates.Registered)) return false;
        var got = GuildGates.CollectPay();
        GuildGates.Refresh();

        open = true;
        openedFrame = Time.frameCount;
        held = dragged = false;
        chosen = null;
        view = goal = Opening;
        bool empire = GuildGates.HisRank >= Grade.C;
        land.sprite = stages[empire ? 1 : 0];
        foreach (var (_, icon) in shown) Destroy(icon.gameObject);
        shown.Clear();
        foreach (var gate in GuildGates.Book.gates) shown.Add((gate, Icon(gate)));
        standing.text = empire ? "C Rank" : $"D Rank: {GuildGates.Book.points} of {GuildRules.PointsForC} points for C Rank";
        ShowPaid(got);

        GamePause.Request(this);
        Fit();
        panel.SetActive(true);
        Draw();
        Sfx.Play(Sound.WindowOpen);
        return true;
    }

    public void Close()
    {
        if (!open || !panel.activeSelf) return;
        panel.SetActive(false);
        idle = null; // or the big pictures would stay in memory
        portal.sprite = null;
        if (isActiveAndEnabled) StartCoroutine(LetGo());
        else { open = false; GamePause.Release(this); }
    }

    IEnumerator LetGo()
    {
        yield return null; // or the click or key that closed it would also swing
        open = false;
        GamePause.Release(this);
    }

    void ShowPaid(GuildGates.Paid got)
    {
        paidUntil = got.gates > 0 ? Time.unscaledTime + PaidSeconds : 0f;
        paidBox.gameObject.SetActive(got.gates > 0);
        if (got.gates == 0) return;
        string points = got.points == 1 ? "1 point" : got.points + " points";
        paid.text = $"{(got.gates == 1 ? "Gate" : got.gates + " gates")} cleared: {Money.Coins(got.bronze)}, {points}{(got.rankUp ? ". You are C Rank now!" : "")}";
        paidBox.sizeDelta = new Vector2(Mathf.Ceil((paid.GetPreferredValues(paid.text).x + 20f) / 2f) * 2f, paidBox.sizeDelta.y);
        Sfx.Play(Sound.QuestDone);
    }

    // ------------------------------------------------------------ input

    void Update()
    {
        if (!open || !panel.activeSelf) return;
        Fit();
        if (Time.unscaledTime > paidUntil && paidBox.gameObject.activeSelf) paidBox.gameObject.SetActive(false);
        if (idle != null) portal.sprite = idle[(int)(Time.unscaledTime / Frame) % idle.Length];
        if (Time.frameCount == openedFrame) return; // the F or click that opened it

        if (GameInput.CancelPressed)
        {
            if (chosen != null) Choose(null);
            else CloseIt();
            return;
        }
        Mouse();
        if (!panel.activeSelf) return;

        Vector2 way = GameInput.MenuUpPressed ? Vector2.up : GameInput.MenuDownPressed ? Vector2.down
            : GameInput.MenuLeftPressed ? Vector2.left : GameInput.MenuRightPressed ? Vector2.right : Vector2.zero;
        if (way != Vector2.zero) Step(way);
        if (GameInput.AdvancePressed && chosen != null) { Enter(); return; }

        if (view == goal) return;
        view = Vector2.MoveTowards(view, goal, Glide * Time.unscaledDeltaTime);
        Place();
    }

    void CloseIt()
    {
        Sfx.Play(Sound.WindowClose);
        Close();
    }

    void Mouse()
    {
        Vector2 at = GameInput.PointerPosition;
        if (GameInput.ClickPressed)
        {
            if (Over(closeBox, at)) { CloseIt(); return; }
            if (chosen != null && Over(sheet, at))
            {
                if (Over(enter, at)) Enter();
                else if (Over(notNow, at)) Choose(null);
                return;
            }
            held = true;
            dragged = false;
            dragFrom = at;
        }
        if (!held) return;
        if (GameInput.ClickHeld)
        {
            Vector2 moved = (at - dragFrom) / scaler.scaleFactor;
            if (!dragged && moved.magnitude < 3f) return;
            dragged = true;
            dragFrom = at;
            view = goal = Kept(view + new Vector2(-moved.x, moved.y));
            Place();
            return;
        }
        held = false;
        if (dragged) return;
        foreach (var (gate, icon) in shown)
            if (Over(icon.rectTransform, at)) { Choose(gate); return; }
    }

    static bool Over(RectTransform box, Vector2 at) => RectTransformUtility.RectangleContainsScreenPoint(box, at, null);

    // The nearest one that way; a bit to the side counts double. The first time the one nearest to Ashford's middle.
    void Step(Vector2 way)
    {
        GuildGate best = null;
        float least = float.MaxValue;
        Vector2 from = chosen != null ? chosen.At : view + Screen_ / 2f;
        foreach (var (gate, _) in shown)
        {
            Vector2 d = gate.At - from;
            d.y = -d.y;
            float along = Vector2.Dot(d, way), aside = Mathf.Abs(d.x * way.y) + Mathf.Abs(d.y * way.x);
            float far = chosen != null ? along + 2f * aside : d.magnitude;
            if (gate == chosen || chosen != null && along <= 0f || far >= least) continue;
            (least, best) = (far, gate);
        }
        if (best != null) Choose(best);
    }

    void Choose(GuildGate gate)
    {
        if (gate == chosen) return;
        chosen = gate;
        Sfx.Play(Sound.MenuMove);
        if (gate != null)
        {
            // Into the part the sheet leaves free.
            goal = view;
            goal.x = Mathf.Clamp(goal.x, gate.At.x - (Screen_.x - Margin), gate.At.x - (SheetEdge + Margin));
            goal.y = Mathf.Clamp(goal.y, gate.At.y - (Screen_.y - Margin), gate.At.y - (Margin + IconSize.y));
            goal = Kept(goal);
        }
        Draw();
    }

    void Enter()
    {
        if (!GuildGates.RideTo(chosen)) { Sfx.Play(Sound.Refused); return; } // the journey closes the map
        Sfx.Play(Sound.Travel);
    }

    // ------------------------------------------------------------ drawing

    // Whole screen pixels per art pixel, like the pixel-perfect camera.
    void Fit() => scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));

    static Vector2 Kept(Vector2 at) => new(Mathf.Clamp(at.x, 0f, Size.x - Screen_.x), Mathf.Clamp(at.y, 0f, Size.y - Screen_.y));

    void Place() => map.anchoredPosition = new Vector2(-Mathf.Round(view.x), Mathf.Round(view.y));

    Image Icon(GuildGate gate)
    {
        var rect = (RectTransform)new GameObject(gate.Name, typeof(RectTransform)) { layer = gateRoot.gameObject.layer }.transform;
        rect.SetParent(gateRoot, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(gate.At.x - IconFoot.x, IconFoot.y - gate.At.y);
        rect.sizeDelta = IconSize;
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;

        var letter = Instantiate(standing, rect);
        letter.name = "Rank";
        letter.text = gate.posted.ToString();
        letter.alignment = TextAlignmentOptions.Center;
        letter.rectTransform.anchoredPosition = new Vector2(1f, -35f);
        letter.rectTransform.sizeDelta = new Vector2(IconSize.x, 16f);
        return image;
    }

    void Draw()
    {
        foreach (var (gate, icon) in shown)
            icon.sprite = icons[(int)gate.posted + RankCount * (gate.cleared ? 2 : GuildGates.IsLocked(gate) ? 3 : gate == chosen ? 1 : 0)];
        Place();
        sheet.gameObject.SetActive(chosen != null);
        idle = null;
        if (chosen == null) return;

        var look = GuildGateLook.Of(chosen.posted);
        if (look != null) idle = look.idle;
        portal.enabled = idle != null;
        if (idle != null) portal.sprite = idle[0];
        bool can = GuildGates.CanEnter(chosen), bad = System.Array.IndexOf(GuildRules.Bad, chosen.lastParty) >= 0;
        title.text = chosen.Name.ToUpperInvariant();
        rank.text = Ranks.Name(chosen.posted);
        rank.color = look != null ? look.ink : Ink;
        state.text = chosen.cleared ? "Cleared" : can ? "Open" : $"For {Ranks.Name(chosen.posted)}";
        state.color = can || chosen.cleared ? Ink : Red;
        seen.text = chosen.Layout.seen;
        party.text = chosen.lastParty;
        party.color = bad ? Red : Ink;
        stones.text = GuildRules.StoneWords(chosen.posted);
        pay.text = Money.Coins(GuildRules.Pay(chosen.posted));
        yourRank.text = "You are " + Ranks.Name(GuildGates.HisRank);
        enterText.text = GameInput.ConfirmKey + "  Enter";
        enterText.color = can ? Cream : Dim;
    }
}
