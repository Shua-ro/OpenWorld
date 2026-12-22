using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The Skills tab: the tree, a side panel about the node under the pointer, and Reset.
/// Redraws only when something changes. Built by Tools > OpenWorld > Build Inventory UI.
/// Node and link arrays follow SkillTree.Nodes and SkillTree.Links.
/// </summary>
public class SkillTreeView : MonoBehaviour
{
    // Rows of the art sheets.
    public const int NodeStates = 5, Locked = 0, Idle = 1, Open = 2, Taken = 3, Outline = 4;
    public const int LinkStates = 4, LinkLocked = 0, LinkOpen = 1, LinkRoute = 2, LinkTaken = 3;

    public Button[] nodeButtons;
    public Image[] nodeImages, outlines, linkImages;
    [Tooltip("NodeStates per node.")] public Sprite[] nodeSprites;
    [Tooltip("LinkStates per link.")] public Sprite[] linkSprites;

    [Header("Side panel")]
    public TMP_Text pointsText;
    public GameObject routesText, detail;
    public Image icon;
    public TMP_Text nodeName, nodeKind, status;
    public TMP_Text[] lines;
    public Button resetButton;
    public TMP_Text resetLabel;

    public Color ink = new Color32(62, 46, 38, 255);
    public Color soft = new Color32(76, 56, 44, 255);
    public Color strong = new Color32(92, 42, 6, 255);
    public Color good = new Color32(22, 72, 31, 255);

    PlayerSkills skills;
    int hovered = -1;
    bool couldReset;

    void Awake()
    {
        for (int i = 0; i < nodeButtons.Length; i++)
        {
            int index = i;
            nodeButtons[i].onClick.AddListener(() =>
            {
                Deselect();
                if (skills != null) skills.Take(index);
            });
        }
        resetButton.onClick.AddListener(() =>
        {
            Deselect();
            if (skills != null) skills.ResetTree();
        });
    }

    // A clicked button stays selected, and Space or Enter would click it again.
    static void Deselect()
    {
        var events = EventSystem.current;
        if (events != null && !events.alreadySelecting) events.SetSelectedGameObject(null);
    }

    void OnEnable()
    {
        skills = PlayerSkills.Instance;
        if (skills != null) skills.Changed += Redraw;
        Redraw();
    }

    void OnDisable()
    {
        if (skills != null) skills.Changed -= Redraw;
        hovered = -1;
    }

    void Update()
    {
        if (skills != null && skills.CanReset != couldReset) Redraw();
    }

    /// <summary>The pointer entered (or left) a node.</summary>
    public void Hover(int index, bool on)
    {
        if (on) hovered = index;
        else if (hovered == index) hovered = -1;
        else return;
        Redraw();
    }

    int State(int i)
    {
        if (skills.IsTaken(i)) return Taken;
        if (!skills.Reachable(i) || skills.Blocked(i)) return Locked;
        return skills.Points > 0 ? Open : Idle;
    }

    void Redraw()
    {
        if (skills == null) return;

        // The way to a node that isn't next to a taken one yet.
        var route = new HashSet<int>();
        if (hovered >= 0 && !skills.Reachable(hovered) && !skills.Blocked(hovered))
            route.UnionWith(skills.Route(hovered));

        for (int i = 0; i < nodeImages.Length; i++)
        {
            nodeImages[i].sprite = nodeSprites[i * NodeStates + State(i)];
            outlines[i].enabled = i == hovered || route.Contains(i);
        }

        for (int i = 0; i < linkImages.Length; i++)
        {
            var (a, b) = SkillTree.Links[i];
            bool takenA = skills.IsTaken(a), takenB = skills.IsTaken(b);
            bool onRoute = (route.Contains(a) || route.Contains(b))
                        && (takenA || route.Contains(a)) && (takenB || route.Contains(b));
            int state = takenA && takenB ? LinkTaken : onRoute ? LinkRoute : takenA != takenB ? LinkOpen : LinkLocked;
            linkImages[i].sprite = linkSprites[i * LinkStates + state];
        }

        DrawSide();
    }

    void DrawSide()
    {
        int points = skills.Points;
        pointsText.text = $"{points} skill point{(points == 1 ? "" : "s")}";
        pointsText.color = points > 0 ? strong : ink;

        routesText.SetActive(hovered < 0);
        detail.SetActive(hovered >= 0);
        if (hovered >= 0) DrawNode(hovered);

        couldReset = skills.CanReset;
        resetButton.gameObject.SetActive(skills.AnyTaken);
        resetButton.interactable = couldReset;
        resetLabel.text = couldReset ? "Reset" : "In combat";
    }

    void DrawNode(int i)
    {
        SkillTree.Node node = SkillTree.Nodes[i];
        icon.sprite = nodeSprites[i * NodeStates + State(i)];
        nodeName.text = node.name;
        nodeKind.text = node.kind == SkillKind.Notable ? "Notable" : node.kind == SkillKind.Keystone ? "Keystone: only one" : "";

        // Small nodes have no kind line, so their text moves up.
        float y = string.IsNullOrEmpty(nodeKind.text) ? 78f : 92f;
        for (int k = 0; k < lines.Length; k++)
        {
            bool used = k < node.lines.Length;
            lines[k].text = used ? node.lines[k] : "";
            MoveTo(lines[k], y + 12f * k);
        }
        MoveTo(status, y + 12f * node.lines.Length + 6f);

        status.color = soft;
        if (skills.IsTaken(i)) { status.text = "Taken"; status.color = strong; }
        else if (skills.Blocked(i)) status.text = "You have a keystone";
        else if (!skills.Reachable(i)) status.text = "Take the lit path";
        else if (skills.Points > 0) { status.text = "Click: spend 1 point"; status.color = good; }
        else status.text = "No points left";
    }

    static void MoveTo(TMP_Text text, float y) =>
        text.rectTransform.anchoredPosition = new Vector2(text.rectTransform.anchoredPosition.x, -y);
}
