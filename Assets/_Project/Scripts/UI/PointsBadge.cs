using TMPro;
using UnityEngine;

/// <summary>
/// A box that shows how many stat points are unspent: the number on the Stats tab,
/// or "C: spend 3 points" under the health panel. Hidden with none.
/// </summary>
public class PointsBadge : MonoBehaviour
{
    public RectTransform box;
    public TMP_Text text;
    [Tooltip("\"C: spend 3 points\" instead of just the number.")]
    public bool sentence;
    public float minWidth = 16f;
    public float padding = 6f;

    PlayerStats stats;

    void Awake() => box.gameObject.SetActive(false);

    void OnEnable() => Redraw();

    // The player lives in another scene, which may load after this one.
    void Update()
    {
        if (stats != null || PlayerStats.Instance == null) return;
        stats = PlayerStats.Instance;
        stats.Changed += Redraw;
        Redraw();
    }

    void OnDestroy()
    {
        if (stats != null) stats.Changed -= Redraw;
    }

    void Redraw()
    {
        if (stats == null) return;

        int points = stats.Points;
        box.gameObject.SetActive(points > 0);
        if (points <= 0) return;

        text.text = sentence ? $"C: spend {points} point{(points == 1 ? "" : "s")}" : points.ToString();
        box.sizeDelta = new Vector2(Mathf.Max(minWidth, Mathf.Ceil(text.preferredWidth) + padding), box.sizeDelta.y);
    }
}
