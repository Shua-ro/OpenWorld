using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>The town portal on the HUD, beside the hotbar: a click does the same as its key. Not there until he can open one; grey where he can't now
/// (a click says why). It glows while <see cref="TownPortal.HomeTip"/> is on. The rules are all in <see cref="TownPortal"/>. Built by ControlsHudBuilder.</summary>
public class PortalButton : MonoBehaviour
{
    public Button button;
    public Image picture;
    public TMP_Text key;

    static readonly Color Off = new Color(0.45f, 0.45f, 0.5f, 0.8f), Gold = new Color(1f, 0.82f, 0.3f);
    const float GlowWide = 5f, GlowPulse = 4f; // units of the HUD; beats per second times 2 pi
    Outline glow;
    int keyVersion;
    float askAt;

    void Start()
    {
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); // or Space would click it again
            if (TownPortal.Instance != null) TownPortal.Instance.Open();
        });
        Show(false);
    }

    void Glow()
    {
        bool on = TownPortal.HomeTip;
        if (glow == null)
        {
            if (!on || button.targetGraphic == null) return;
            glow = button.targetGraphic.gameObject.AddComponent<Outline>();
            glow.effectDistance = new Vector2(GlowWide, GlowWide);
        }
        glow.enabled = on;
        if (on) glow.effectColor = new Color(Gold.r, Gold.g, Gold.b, Mathf.Lerp(0.25f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * GlowPulse)));
    }

    void Update()
    {
        Glow();
        if (keyVersion != KeyBinds.Version) { keyVersion = KeyBinds.Version; key.text = GameInput.ShortName(GameKey.TownPortal); }
        if (Time.unscaledTime < askAt) return;
        askAt = Time.unscaledTime + 0.25f;
        bool there = Zones.Current != null && TownPortal.Unlocked;
        Show(there);
        if (there) picture.color = TownPortal.Works ? Color.white : Off;
    }

    void Show(bool on) { if (button.gameObject.activeSelf != on) button.gameObject.SetActive(on); }
}
