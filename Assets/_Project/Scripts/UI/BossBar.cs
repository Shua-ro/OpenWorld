using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The boss's name and life at the bottom centre. A pale strip behind the life
/// shows what the last hits took, then drains away.
/// </summary>
public class BossBar : MonoBehaviour
{
    public static BossBar Instance { get; private set; }

    public GameObject box; // switched on and off; this object stays active
    public TMP_Text nameText;
    public Image fill;
    public Image lag;

    const float LagWait = 0.4f, LagSpeed = 0.6f;

    Health boss;
    readonly System.Collections.Generic.List<GameObject> lines = new();
    float lagFrom; // the strip starts draining then

    void Awake()
    {
        Instance = this;
        // A filled image without a sprite ignores fillAmount.
        if (lag.sprite == null) lag.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
        box.SetActive(false);
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (Instance == this) Instance = null;
    }

    /// <summary>marks = the shares of life where he changes: a thin line each.</summary>
    public void Show(string bossName, Health boss, params float[] marks)
    {
        Hide();
        if (boss == null) return;

        this.boss = boss;
        boss.HealthChanged += OnHealthChanged;
        nameText.text = bossName;
        fill.fillAmount = lag.fillAmount = Share(boss.CurrentHealth, boss.maxHealth);
        Mark(marks);
        box.SetActive(true);
    }

    void Mark(float[] marks)
    {
        foreach (var old in lines) Destroy(old);
        lines.Clear();
        foreach (float share in marks)
        {
            var line = new GameObject("Mark", typeof(RectTransform)).AddComponent<Image>();
            line.raycastTarget = false;
            line.color = new Color32(38, 24, 30, 255);
            var rect = line.rectTransform;
            rect.SetParent(fill.transform, false);
            rect.anchorMin = new Vector2(share, 0f);
            rect.anchorMax = new Vector2(share, 1f);
            rect.sizeDelta = new Vector2(2f, 0f);
            rect.anchoredPosition = Vector2.zero;
            lines.Add(line.gameObject);
        }
    }

    public void Hide()
    {
        Unsubscribe();
        if (box != null) box.SetActive(false);
    }

    void Update()
    {
        if (!box.activeSelf) return;
        if (boss == null) { Hide(); return; } // destroyed

        if (lag.fillAmount > fill.fillAmount && Time.time >= lagFrom)
            lag.fillAmount = Mathf.MoveTowards(lag.fillAmount, fill.fillAmount, LagSpeed * Time.deltaTime);
    }

    void OnHealthChanged(float current, float max)
    {
        float share = Share(current, max);
        if (share > fill.fillAmount) lag.fillAmount = share; // healed
        else if (share < fill.fillAmount) lagFrom = Time.time + LagWait;
        fill.fillAmount = share;
    }

    // Also right for a destroyed boss, which compares equal to null.
    void Unsubscribe()
    {
        if (!ReferenceEquals(boss, null)) boss.HealthChanged -= OnHealthChanged;
        boss = null;
    }

    static float Share(float current, float max) => max > 0f ? Mathf.Clamp01(current / max) : 0f;
}
