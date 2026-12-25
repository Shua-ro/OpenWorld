using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The full-screen skill tree (K): drag to move, scroll to zoom, point at a skill to read it,
/// click to take it. Nodes and paths are made from SkillTree when it first opens, so changing the
/// tree needs no scene work. Built by Tools > OpenWorld > Build Inventory UI.
/// </summary>
public class SkillTreeScreen : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
{
    public static SkillTreeScreen Instance { get; private set; }

    // Rows of the art sheet.
    public const int NodeStates = 5, Locked = 0, Idle = 1, Open = 2, Taken = 3, Outline = 4;
    enum Path : byte { Locked, Open, Route, Taken }

    [Header("The tree (1 unit = 1 art pixel)")]
    public GameObject panel;
    public RectTransform world;
    public RawImage paths;
    public RectTransform nodeRoot;
    [Tooltip("NodeStates per column of the art sheet.")] public Sprite[] nodeSprites;

    [Header("Around it")]
    public GameObject pointsOn;
    public TMP_Text pointsText;
    public RectTransform pointsBox;
    public Button closeButton, resetButton;
    public TMP_Text resetLabel;
    [Tooltip("How to move around: goes away once the player has.")] public GameObject help;

    [Header("Tooltip")]
    public RectTransform tooltip;
    public TMP_Text[] rows;

    static readonly Color Ink = new Color32(62, 46, 38, 255), Soft = new Color32(76, 56, 44, 255),
        Strong = new Color32(92, 42, 6, 255), Good = new Color32(22, 72, 31, 255);

    public bool IsOpen { get; private set; }

    PlayerSkills skills;
    Canvas canvas;
    Image[] nodeImages, outlines;
    Texture2D pathTexture;
    Path[] drawn;
    int zoom;             // screen pixels per art pixel: whole numbers keep it sharp
    Vector2 view;         // the point of the tree in the middle of the screen
    int hovered = -1;
    bool couldReset;

    static int MinZoom => Mathf.Max(1, Mathf.Min(Screen.width / SkillTree.Width, Screen.height / SkillTree.Height));

    void Awake()
    {
        Instance = this;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        closeButton.onClick.AddListener(Close);
        resetButton.onClick.AddListener(() =>
        {
            Deselect();
            if (skills != null) skills.ResetTree();
            Sfx.Play(Sound.Click);
        });
        panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (IsOpen) Close();
        if (pathTexture != null) Destroy(pathTexture);
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ open and close

    public void Show()
    {
        skills = PlayerSkills.Instance;
        if (IsOpen || skills == null) return;
        IsOpen = true;
        Sfx.Play(Sound.WindowOpen);
        GamePause.Request(this);
        panel.SetActive(true);

        if (nodeImages == null)
        {
            MakeNodes();
            zoom = MinZoom * 2;
            var start = SkillTree.Nodes[skills.StartNode];
            view = new Vector2(start.x * 2.4f, start.y * 1.9f); // the middle of the hero's own area
        }
        hovered = -1;
        skills.Changed += Redraw;
        skills.MarkHintSeen();
        MoveView();
        Redraw();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Sfx.Play(Sound.WindowClose);
        if (skills != null) skills.Changed -= Redraw;
        if (panel != null) panel.SetActive(false);
        GamePause.Release(this);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (GameInput.CancelPressed) { Close(); return; }
        if (skills.CanReset != couldReset) Redraw();
    }

    // A clicked button stays selected, and Space or Enter would click it again.
    static void Deselect()
    {
        var events = EventSystem.current;
        if (events != null && !events.alreadySelecting) events.SetSelectedGameObject(null);
    }

    // ------------------------------------------------------------ move and zoom

    public void OnBeginDrag(PointerEventData e) => Hover(hovered, false);

    public void OnDrag(PointerEventData e)
    {
        help.SetActive(false);
        view += new Vector2(-e.delta.x, e.delta.y) / zoom;
        MoveView();
    }

    public void OnScroll(PointerEventData e)
    {
        if (e.scrollDelta.y == 0f) return;
        int next = Mathf.Clamp(zoom + (e.scrollDelta.y > 0f ? MinZoom : -MinZoom), MinZoom, MinZoom * 3);
        if (next == zoom) return;
        help.SetActive(false);

        // Whatever is under the pointer stays under it.
        Vector2 off = e.position - new Vector2(Screen.width, Screen.height) / 2f;
        off.y = -off.y;
        view += off / zoom - off / next;
        zoom = next;
        MoveView();
    }

    void MoveView()
    {
        // Never drag the tree out of sight; when all of it fits, it stays in the middle.
        float w = Mathf.Max(0f, (SkillTree.Width - Screen.width / (float)zoom) / 2f + 60f);
        float h = Mathf.Max(0f, (SkillTree.Height - Screen.height / (float)zoom) / 2f + 60f);
        if (Screen.width >= SkillTree.Width * zoom) w = 0f;
        if (Screen.height >= SkillTree.Height * zoom) h = 0f;
        view = new Vector2(Mathf.Clamp(view.x, -w, w), Mathf.Clamp(view.y, -h, h));

        float scale = canvas.scaleFactor;
        world.localScale = new Vector3(zoom / scale, zoom / scale, 1f);
        // Whole screen pixels, or the art shimmers.
        world.anchoredPosition = new Vector2(Mathf.Round(-view.x * zoom), Mathf.Round(view.y * zoom)) / scale;
        if (hovered >= 0) PlaceTooltip();
    }

    // ------------------------------------------------------------ drawing

    void MakeNodes()
    {
        int count = SkillTree.Nodes.Length;
        nodeImages = new Image[count];
        outlines = new Image[count];
        for (int i = 0; i < count; i++)
        {
            SkillTree.Node node = SkillTree.Nodes[i];
            Image image = MakeImage(node.id, nodeRoot, new Vector2(node.x, -node.y));

            // Only the visible shape takes the mouse, not the whole 40x40 cell.
            float size = node.kind == SkillKind.Keystone ? 37f : node.kind == SkillKind.Notable ? 29f : 23f;
            float pad = (40f - size) / 2f;
            image.raycastTarget = true;
            image.raycastPadding = new Vector4(pad, pad, pad, pad);

            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            int index = i;
            button.onClick.AddListener(() =>
            {
                Deselect();
                if (skills.IsTaken(index)) return;
                skills.Take(index);
                Sfx.Play(skills.IsTaken(index) ? Sound.Learn : Sound.Refused);
            });
            var hover = image.gameObject.AddComponent<SkillNodeHover>();
            hover.view = this;
            hover.index = i;

            nodeImages[i] = image;
            outlines[i] = MakeImage("Outline", image.transform, Vector2.zero);
            outlines[i].sprite = nodeSprites[node.art * NodeStates + Outline];
            outlines[i].enabled = false;
        }

        pathTexture = new Texture2D(SkillTree.Width, SkillTree.Height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "SkillTreePaths",
        };
        pathTexture.SetPixels32(new Color32[SkillTree.Width * SkillTree.Height]);
        paths.texture = pathTexture;
        drawn = new Path[SkillTree.Links.Length];
        for (int i = 0; i < drawn.Length; i++) DrawPath(i, Path.Locked);
    }

    static Image MakeImage(string name, Transform parent, Vector2 at)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(40f, 40f);
        rect.anchoredPosition = at;
        var image = go.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    int State(int i)
    {
        if (skills.IsTaken(i)) return Taken;
        if (SkillTree.Nodes[i].kind == SkillKind.Start) return Idle; // another hero's
        if (!skills.Reachable(i) || skills.Blocked(i)) return Locked;
        return skills.Points > 0 ? Open : Idle;
    }

    void Redraw()
    {
        if (!IsOpen) return;

        // The way to a node that isn't next to a taken one yet.
        var route = new HashSet<int>();
        if (hovered >= 0 && !skills.Reachable(hovered) && !skills.Blocked(hovered))
            route.UnionWith(skills.Route(hovered));

        for (int i = 0; i < nodeImages.Length; i++)
        {
            nodeImages[i].sprite = nodeSprites[SkillTree.Nodes[i].art * NodeStates + State(i)];
            outlines[i].enabled = i == hovered || route.Contains(i);
        }

        bool changed = false;
        for (int i = 0; i < drawn.Length; i++)
        {
            var (a, b, _) = SkillTree.Links[i];
            bool takenA = skills.IsTaken(a), takenB = skills.IsTaken(b), inA = route.Contains(a), inB = route.Contains(b);
            bool onRoute = (inA || inB) && (takenA || inA) && (takenB || inB);
            Path state = takenA && takenB ? Path.Taken : onRoute ? Path.Route : takenA != takenB ? Path.Open : Path.Locked;
            if (state == drawn[i]) continue;
            DrawPath(i, state);
            changed = true;
        }
        if (changed || !uploaded) { pathTexture.Apply(false); uploaded = true; }

        int points = skills.Points;
        pointsText.text = $"{points} skill point{(points == 1 ? "" : "s")}";
        pointsText.color = points > 0 ? Ink : (Color)new Color32(245, 236, 226, 255);
        pointsOn.SetActive(points > 0);
        pointsBox.sizeDelta = new Vector2(Mathf.Ceil(pointsText.preferredWidth) + 16f, pointsBox.sizeDelta.y);

        couldReset = skills.CanReset;
        resetButton.gameObject.SetActive(skills.AnyTaken);
        resetButton.interactable = couldReset;
        resetLabel.text = couldReset ? "Reset" : "In combat";

        DrawTooltip();
    }

    bool uploaded;

    // The light on a branch. Drawn into one texture: crisp pixels at any angle, and only what changed.
    void DrawPath(int link, Path state)
    {
        Stroke(link, 3, default); // wipe the widest line
        if (state == Path.Taken) Stroke(link, 3, new Color32(250, 214, 120, 255));
        else if (state == Path.Route) Stroke(link, 3, new Color32(110, 220, 235, 255));
        else if (state == Path.Open) Stroke(link, 2, new Color32(196, 188, 200, 255));
        else Stroke(link, 1, new Color32(116, 104, 108, 255));
        drawn[link] = state;
    }

    void Stroke(int link, int width, Color32 color)
    {
        int low = -(width / 2), high = low + width;
        var (a, b, bulge) = SkillTree.Links[link];
        SkillTree.Node from = SkillTree.Nodes[a], to = SkillTree.Nodes[b];
        Vector2 p = new Vector2(from.x, from.y), q = new Vector2(to.x, to.y), way = q - p;
        float length = way.magnitude;
        Vector2 bend = (p + q) / 2f + new Vector2(way.y, -way.x) / length * (bulge * 2f);
        int steps = Mathf.CeilToInt(length * 1.5f);
        for (int s = 0; s <= steps; s++)
        {
            float t = s / (float)steps;
            Vector2 at = (1 - t) * (1 - t) * p + 2 * t * (1 - t) * bend + t * t * q;
            int x = Mathf.RoundToInt(at.x) + SkillTree.Width / 2, y = SkillTree.Height / 2 - 1 - Mathf.RoundToInt(at.y);
            for (int dx = low; dx < high; dx++)
                for (int dy = low; dy < high; dy++)
                    pathTexture.SetPixel(x + dx, y + dy, color);
        }
    }

    // ------------------------------------------------------------ tooltip

    /// <summary>The pointer entered (or left) a node.</summary>
    public void Hover(int index, bool on)
    {
        if (!IsOpen) return;
        if (on) hovered = index;
        else if (hovered == index) hovered = -1;
        else return;
        Redraw();
    }

    void DrawTooltip()
    {
        tooltip.gameObject.SetActive(hovered >= 0);
        if (hovered < 0) return;

        SkillTree.Node node = SkillTree.Nodes[hovered];
        int count = 0;
        float width = 0f, y = 6f;
        void Row(string text, Color color, float gap = 0f)
        {
            y += gap;
            TMP_Text row = rows[count++];
            row.text = text;
            row.color = color;
            row.rectTransform.anchoredPosition = new Vector2(12f, -y);
            width = Mathf.Max(width, row.preferredWidth);
            y += 12f;
        }

        Row(node.name, Ink);
        if (node.kind == SkillKind.Notable && !node.empty) Row("Notable", Soft);
        if (node.kind == SkillKind.Keystone && !node.empty) Row("Keystone: only one", Soft);
        foreach (string line in node.lines) Row(line, Soft);

        if (skills.IsTaken(hovered)) { if (hovered != skills.StartNode) Row("Taken", Strong, 4f); }
        else if (node.kind == SkillKind.Start || (node.empty && node.kind == SkillKind.Keystone)) { }
        else if (skills.Blocked(hovered)) Row("You have a keystone", Soft, 4f);
        else if (!skills.Reachable(hovered))
        {
            int far = skills.Route(hovered).Count;
            Row($"{far} points away", Soft, 4f);
        }
        else if (skills.Points > 0) Row("Click: spend 1 point", Good, 4f);
        else Row("No points left", Soft, 4f);
#if UNITY_EDITOR
        if (node.empty) Row("id " + node.id, Soft); // for filling it in: SkillTreeSwordsman
#endif

        for (int i = 0; i < rows.Length; i++) rows[i].gameObject.SetActive(i < count);
        tooltip.sizeDelta = new Vector2(Mathf.Ceil(width / 2f) * 2f + 24f, Mathf.Ceil(y / 2f) * 2f + 12f);
        PlaceTooltip();
    }

    // Beside the node, on the side away from the middle of the tree, where the route doesn't come from.
    void PlaceTooltip()
    {
        SkillTree.Node node = SkillTree.Nodes[hovered];
        float k = zoom / canvas.scaleFactor;
        Vector2 at = world.anchoredPosition + new Vector2(node.x, -node.y) * k;
        Vector2 half = ((RectTransform)panel.transform).rect.size / 2f, size = tooltip.sizeDelta;
        float gap = 16f * k + 6f;

        float right = at.x + gap, left = at.x - gap - size.x;
        bool fitsRight = right + size.x <= half.x - 4f, fitsLeft = left >= -half.x + 4f;
        float x = node.x < 0 ? (fitsLeft ? left : right) : (fitsRight ? right : left);
        float y = Mathf.Clamp(at.y + size.y / 2f, -half.y + 34f + size.y, half.y - 34f);
        tooltip.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
    }
}
