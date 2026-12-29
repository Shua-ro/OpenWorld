using System.Collections;
using UnityEngine;

/// <summary>
/// The gate place, where "Rank Unconfirmed" ends for now: the gate stays shut and nothing happens. Elda stands there until he has been back in
/// town, and the gate's cold light lies on his edge while he stands at his place.
/// </summary>
public class RankGatePlace : StoryScene
{
    public GameObject elda;
    public SpriteRenderer hisRim;
    [Tooltip("His root when the four stand before the gate.")]
    public Vector2 hisPlace;

    void Awake()
    {
        elda.SetActive(RankStory.EldaAtGate);
        hisRim.enabled = false;
    }

    IEnumerator Start()
    {
        if (!RankStory.EldaAtGate) yield break;
        yield return Arrival();
        if (Vector2.Distance(Hero.transform.position, hisPlace) < 0.1f) Hero.Movement.Face(Vector2.up);
    }

    void LateUpdate()
    {
        if (Hero == null) return;
        if (hisRim.transform.parent != Hero.transform)
        {
            hisRim.transform.SetParent(Hero.transform, false); // drawn with him, over his body
            hisRim.transform.localPosition = Vector3.zero;
            hisRim.transform.localScale = Vector3.one;
        }
        hisRim.enabled = !Zones.Travelling && GameSettings.HighGraphics && Hero.Movement.lastDirection == Vector2.up
            && Vector2.Distance(Hero.transform.position, hisPlace) < 0.05f;
    }

    void OnDestroy()
    {
        if (hisRim != null) Destroy(hisRim.gameObject); // it rides on the hero, who stays
    }
}
