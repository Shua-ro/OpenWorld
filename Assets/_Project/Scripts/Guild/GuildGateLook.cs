using System;
using UnityEngine;

/// <summary>How a gate of one rank looks: the turning portal and its light. One file per rank in Resources/GuildGates, made by Tools > OpenWorld > Build Guild Map.</summary>
public class GuildGateLook : ScriptableObject
{
    public Grade rank;
    public Sprite[] idle;
    [Tooltip("The light on the ground and on people.")]
    public Color light = Color.white;
    [Tooltip("The rank's letter on paper.")]
    public Color ink = Color.black;

    public static GuildGateLook Of(Grade rank) => Resources.Load<GuildGateLook>("GuildGates/Gate_" + rank);

    /// <summary>
    /// A zone is there and he can't see it yet. The one gate place outside Ashford becomes the gate he has chosen, or stands empty if that one is gone;
    /// in the dungeon behind it the way out looks the same.
    /// </summary>
    public static void Dress(UnityEngine.SceneManagement.Scene zone)
    {
        bool outside = zone.name == RankStory.GateZone;
        var gate = outside ? GuildGates.Chosen : GuildGates.Inside;
        if (outside ? !GuildGates.AtWork : gate == null || gate.Layout.scene != zone.name) return;
        GateAura aura = null;
        foreach (var root in zone.GetRootGameObjects()) if ((aura = root.GetComponentInChildren<GateAura>(true)) != null) break;
        if (aura == null) return;
        if (outside && !GuildGates.CanEnter(gate)) { aura.gameObject.SetActive(false); return; }

        var look = Of(gate.posted);
        if (look == null || look.rank == Grade.E) return; // it stands there as an E gate
        aura.idle = look.idle;
        aura.portal.sprite = look.idle[0];
        aura.cold = aura.jointColor = look.light;
        if (aura.coldLight != null) aura.coldLight.color = look.light;
        foreach (var mote in aura.motes) mote.color = look.light;
    }
}
