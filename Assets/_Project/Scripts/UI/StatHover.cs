using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Tells the Stats tab when the pointer (or focus) is on a + button (shows the
/// resulting values) or on a value row (shows where it comes from).
/// </summary>
public class StatHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public CharacterStatsView view;
    [Tooltip("On: a + button. Off: a value row.")]
    public bool plusButton;
    [Tooltip("Stat of the button, or CharacterStatsView.Value of the row.")]
    public int index;

    public void OnPointerEnter(PointerEventData e) => Set(true);

    public void OnPointerExit(PointerEventData e)
    {
        // A clicked button stays selected: drop that, or its preview would stick.
        var events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject == gameObject && !events.alreadySelecting)
            events.SetSelectedGameObject(null);
        Set(false);
    }

    public void OnSelect(BaseEventData e) => Set(true);
    public void OnDeselect(BaseEventData e) => Set(false);

    void Set(bool on)
    {
        if (view == null) return;
        if (plusButton) view.Preview(index, on);
        else view.Explain((CharacterStatsView.Value)index, on);
    }
}
