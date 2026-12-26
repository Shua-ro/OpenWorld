using System.Collections;
using UnityEngine;

/// <summary>
/// Packs of ordinary slimes to farm in a zone, one child per pack. Not there on the first visit: only once the hero has
/// reached Ashford. A zone is rebuilt on every arrival (and load), so they are all back each time, except through his own
/// town portal (<see cref="TownPortal"/> takes the dead ones out). Placed by
/// Tools > OpenWorld > Build Clearing.
/// </summary>
public class FarmPacks : MonoBehaviour
{
    const string OpenFlag = "Place_Village"; // Town.cs sets it
    const float TooNear = 7f; // a pack this close to where he appears is left out, so he never starts in the middle of one

    void Awake()
    {
        foreach (Transform pack in transform) SetPack(pack, false);
    }

    IEnumerator Start()
    {
        if (!StoryFlags.Has(OpenFlag)) yield break;
        while (Zones.Travelling || Player.Instance == null) yield return null; // only now is he where he arrives
        foreach (Transform pack in transform)
            SetPack(pack, TownPortal.CameBack || Vector2.Distance(pack.position, Player.Instance.transform.position) > TooNear);
    }

    /// <summary>The one place a pack is switched on or off.</summary>
    public void SetPack(Transform pack, bool on) => pack.gameObject.SetActive(on);
}
