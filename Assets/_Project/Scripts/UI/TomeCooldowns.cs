using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The shade and the seconds over a skill tome in the hotbar while it isn't ready. HotbarManager adds it.</summary>
public class TomeCooldowns : MonoBehaviour
{
    static readonly Color Shade = new Color(0.06f, 0.07f, 0.12f, 0.72f);

    HotbarManager hotbar;
    Image[] shades;
    TMP_Text[] seconds;

    public void Begin(HotbarManager of)
    {
        hotbar = of;
        int count = of.slotRow.childCount;
        shades = new Image[count];
        seconds = new TMP_Text[count];
        for (int i = 0; i < count; i++)
        {
            RectTransform icon = of.slotIcons[i].rectTransform;
            shades[i] = new GameObject("tome_shade", typeof(RectTransform)).AddComponent<Image>();
            shades[i].transform.SetParent(icon, false);
            shades[i].color = Shade;
            shades[i].raycastTarget = false;

            Transform key = of.slotRow.GetChild(i).Find("key");
            if (key == null || !key.TryGetComponent(out TMP_Text label)) continue;
            seconds[i] = Instantiate(label, icon);
            seconds[i].name = "tome_seconds";
            seconds[i].alignment = TextAlignmentOptions.BottomRight; // the letter of its key is top left
            seconds[i].color = Color.white;
            seconds[i].raycastTarget = false;
            RectTransform r = seconds[i].rectTransform;
            r.pivot = new Vector2(1f, 0f);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }

    void LateUpdate()
    {
        var caster = SkillCaster.Instance;
        if (hotbar == null || hotbar.Slots == null) return;
        for (int i = 0; i < shades.Length; i++)
        {
            var tome = caster != null ? Tome.Of(hotbar.Slots.GetItem(i)) : null;
            float share = tome != null ? caster.CooldownShare(tome) : 0f;
            bool on = share > 0f;
            shades[i].enabled = on;
            if (seconds[i] != null) seconds[i].enabled = on;
            if (!on) continue;
            RectTransform r = shades[i].rectTransform; // sinks as it gets ready
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1f, share);
            r.offsetMin = r.offsetMax = Vector2.zero;
            if (seconds[i] != null) seconds[i].text = Mathf.CeilToInt(caster.SecondsLeft(tome)).ToString();
        }
    }
}
