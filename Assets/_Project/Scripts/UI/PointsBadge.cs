using TMPro;
using UnityEngine;

/// <summary>
/// A box that shows unspent points: the number on the Stats or Skills tab, or one
/// message under the health panel ("C: spend 3 points", else "K: spend 1 skill point").
/// Hidden with none.
/// </summary>
public class PointsBadge : MonoBehaviour
{
    public RectTransform box;
    public TMP_Text text;
    [Tooltip("The message under the health panel instead of just a number.")]
    public bool sentence;
    [Tooltip("Number only: skill points instead of attribute points.")]
    public bool skillPoints;
    public float minWidth = 16f;
    public float padding = 6f;

    PlayerStats stats;
    PlayerSkills skills;

    void Awake() => box.gameObject.SetActive(false);

    void OnEnable() => Redraw();

    // The player lives in another scene, which may load after this one.
    void Update()
    {
        if (stats != null || PlayerStats.Instance == null || PlayerSkills.Instance == null) return;
        stats = PlayerStats.Instance;
        skills = PlayerSkills.Instance;
        stats.Changed += Redraw;
        skills.Changed += Redraw;
        Redraw();
    }

    void OnDestroy()
    {
        if (stats != null) stats.Changed -= Redraw;
        if (skills != null) skills.Changed -= Redraw;
    }

    void Redraw()
    {
        if (stats == null || skills == null) return;

        string shown = Message();
        box.gameObject.SetActive(shown != null);
        if (shown == null) return;

        text.text = shown;
        box.sizeDelta = new Vector2(Mathf.Max(minWidth, Mathf.Ceil(text.preferredWidth) + padding), box.sizeDelta.y);
    }

    // What to show, or null for nothing.
    string Message()
    {
        if (!sentence)
        {
            int number = skillPoints ? skills.Points : stats.Points;
            return number > 0 ? number.ToString() : null;
        }

        if (stats.Points > 0 && !stats.HintSeen)
            return $"C: spend {stats.Points} point{(stats.Points == 1 ? "" : "s")}";
        if (skills.Points > 0 && !skills.HintSeen)
            return $"K: spend {skills.Points} skill point{(skills.Points == 1 ? "" : "s")}";
        return null;
    }
}
