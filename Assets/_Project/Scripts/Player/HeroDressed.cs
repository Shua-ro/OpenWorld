using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On every picture of the hero that is there all the time (himself, and the one in the bag): shows it in what he wears now, <see cref="HeroOutfits"/>.
/// A scene that sets his picture later in the frame asks HeroOutfits.Dress itself.
/// </summary>
[DefaultExecutionOrder(-15)] // after the Animator and LevelScreen have chosen his picture, before HeldSword and the afterimages read it
public class HeroDressed : MonoBehaviour
{
    SpriteRenderer body;
    Image image;

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        image = GetComponent<Image>();
    }

    void LateUpdate()
    {
        if (body != null) body.sprite = HeroOutfits.Dress(body.sprite);
        if (image != null) image.sprite = HeroOutfits.Dress(image.sprite);
    }
}
