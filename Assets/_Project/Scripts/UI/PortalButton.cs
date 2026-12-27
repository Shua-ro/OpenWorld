using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>The town portal on the HUD, beside the hotbar: a click does the same as its key. Not there until he can open one; grey where he can't now
/// (a click says why). The rules are all in <see cref="TownPortal"/>. Built by InventoryUIBuilder.</summary>
public class PortalButton : MonoBehaviour
{
    public Button button;
    public Image picture;
    public TMP_Text key;

    static readonly Color Off = new Color(0.45f, 0.45f, 0.5f, 0.8f);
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

    void Update()
    {
        if (keyVersion != KeyBinds.Version) { keyVersion = KeyBinds.Version; key.text = GameInput.ShortName(GameKey.TownPortal); }
        if (Time.unscaledTime < askAt) return;
        askAt = Time.unscaledTime + 0.25f;
        bool there = Zones.Current != null && TownPortal.Unlocked;
        Show(there);
        if (there) picture.color = TownPortal.Works ? Color.white : Off;
    }

    void Show(bool on) { if (button.gameObject.activeSelf != on) button.gameObject.SetActive(on); }
}
