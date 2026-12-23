using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One place on the world map: its picture, altar and name, or "???" while it isn't found.</summary>
public class WorldMapPlace : MonoBehaviour
{
    [Header("Set by the builder")]
    public GameObject found;
    public GameObject locked, here;
    public Image picture, altar, border, plate;
    public TMP_Text label;
    [Tooltip("Where the mouse counts as on it.")] public RectTransform area, lockedArea;
    public Sprite altarFound, altarChosen;

    static readonly Color Cyan = new Color32(108, 207, 227, 255), Hot = new Color32(214, 250, 255, 255), Gold = new Color32(228, 174, 81, 255),
        Grey = new Color32(62, 60, 75, 255), Dark = new Color32(28, 30, 38, 255), Cream = new Color32(245, 236, 226, 255);

    public WorldPlaces.Place Place { get; private set; }
    public bool IsFound { get; private set; }

    public bool Has(Vector2 pointer) =>
        RectTransformUtility.RectangleContainsScreenPoint(IsFound ? area : lockedArea, pointer, null);

    public void Set(WorldPlaces.Place place)
    {
        Place = place;
        IsFound = WorldPlaces.IsFound(place);
        ((RectTransform)transform).anchoredPosition = new Vector2(place.at.x, -place.at.y);
        found.SetActive(IsFound);
        locked.SetActive(!IsFound);
        picture.sprite = place.picture;
        picture.enabled = place.picture != null;
        label.text = place.name;

        // An even width keeps the plate on whole pixels.
        float width = Mathf.Ceil((label.GetPreferredValues(place.name).x + 14f) / 2f) * 2f;
        border.rectTransform.sizeDelta = new Vector2(width, border.rectTransform.sizeDelta.y);
    }

    public void Draw(bool isHere, bool chosen)
    {
        here.SetActive(isHere);
        altar.sprite = chosen ? altarChosen : altarFound;
        border.color = chosen ? Hot : isHere ? Gold : Grey;
        plate.color = chosen ? Cyan : Dark;
        label.color = chosen ? Dark : Cream;
    }
}
