using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tells the Skills tab when the pointer is on a node.</summary>
public class SkillNodeHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public SkillTreeView view;
    [Tooltip("Index into SkillTree.Nodes.")]
    public int index;

    public void OnPointerEnter(PointerEventData e) { if (view != null) view.Hover(index, true); }
    public void OnPointerExit(PointerEventData e) { if (view != null) view.Hover(index, false); }
}
