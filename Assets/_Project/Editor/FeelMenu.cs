using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Feel, while playing: how the hero walks, swings and dashes, as whole sets to compare. "Now" is the game before
/// 2026-12-24. The game itself starts with what is on the Player in Bootstrap (Medium); a choice here is gone when Play stops or
/// the title screen comes back. The numbers and why: Tools/GameFeel/PROPOSAL.md.
/// </summary>
public static class FeelMenu
{
    const string Path = "Tools/OpenWorld/Feel/";
    static readonly string[] Names = { "Now", "Soft", "Medium", "Strong" };

    [MenuItem(Path + "Now", priority = 1)] static void Now() => Choose(0);
    [MenuItem(Path + "Soft", priority = 2)] static void Soft() => Choose(1);
    [MenuItem(Path + "Medium", priority = 3)] static void Medium() => Choose(2);
    [MenuItem(Path + "Strong", priority = 4)] static void Strong() => Choose(3);
    [MenuItem(Path + "Now", true)] static bool CanNow() => Can(0);
    [MenuItem(Path + "Soft", true)] static bool CanSoft() => Can(1);
    [MenuItem(Path + "Medium", true)] static bool CanMedium() => Can(2);
    [MenuItem(Path + "Strong", true)] static bool CanStrong() => Can(3);

    static bool Can(int set)
    {
        bool playing = Application.isPlaying && Player.Instance != null;
        Menu.SetChecked(Path + Names[set], playing && Matches(Player.Instance.Movement, set));
        return playing;
    }

    static void Choose(int set)
    {
        Apply(Player.Instance.Movement, set);
        PlayerStats.Instance.ApplySkills(); // the stats page shows the new numbers
        Debug.Log("[Feel] " + Names[set]);
    }

    static bool Matches(PlayerMovement m, int set) => Mathf.Approximately(m.walkSpeed, Pick(set, 5f, 4.3f, 3.6f, 3.2f));

    static T Pick<T>(int set, T now, T soft, T medium, T strong) => set == 0 ? now : set == 1 ? soft : set == 2 ? medium : strong;

    public static void Apply(PlayerMovement m, int set)
    {
        float P(float now, float soft, float medium, float strong) => Pick(set, now, soft, medium, strong);
        m.walkSpeed = P(5f, 4.3f, 3.6f, 3.2f);
        m.sprintSpeed = P(7f, 6f, 5f, 4.4f);
        m.accelerationTime = P(0.06f, 0.08f, 0.1f, 0.13f);
        m.decelerationTime = P(0.04f, 0.05f, 0.06f, 0.08f);
        m.stepLength = P(1.5f, 1.3f, 1.1f, 1f);
        m.legLoop = P(0.42f, 0.44f, 0.467f, 0.49f);
        m.legsFollowSpeed = set > 0;

        m.dashDistance = P(3.5f, 2.9f, 2.4f, 2f);
        m.dashDuration = P(0.25f, 0.23f, 0.22f, 0.2f);
        m.dashStopsExactly = set > 0;
        m.dashCooldown = P(0.6f, 0.7f, 0.8f, 0.9f);
        m.dashInvulnerableTime = P(0.12f, 0.13f, 0.15f, 0.16f);
        m.cuttingDashDamage = P(1.5f, 1.75f, 2f, 2.25f); // the text in the skill tree is Medium's

        m.sword.swingWindUp = P(0f, 0.05f, 0.08f, 0.12f);
        m.sword.swingHit = P(0.1167f, 0.09f, 0.1f, 0.1f);
        m.sword.swingFollowThrough = P(0.0167f, 0.11f, 0.17f, 0.23f);
        m.sword.swingRecovery = 0.05f;
        m.sword.swingMoveMultiplier = P(0f, 0.3f, 0.2f, 0f);
        m.sword.swingStep = P(0f, 0.1f, 0.2f, 0.3f);
        m.sword.swingPower = P(1f, 1.8f, 2.4f, 3f);
        m.sword.hitFreeze = P(0f, 0.03f, 0.05f, 0.06f);
        m.sword.critFreeze = P(0.04f, 0.05f, 0.08f, 0.1f);
        m.inputBufferTime = P(0.12f, 0.15f, 0.18f, 0.2f);
    }
}
