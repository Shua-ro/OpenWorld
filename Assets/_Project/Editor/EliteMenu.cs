using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > OpenWorld > Test > Elite: makes the enemy nearest to the hero an elite (Play mode only).</summary>
public static class EliteMenu
{
    const string Menu = "Tools/OpenWorld/Test/Elite/";

    [MenuItem(Menu + "Fast")] static void Fast() => Make(Elites.Twist.Fast);
    [MenuItem(Menu + "Burst")] static void Burst() => Make(Elites.Twist.Burst);
    [MenuItem(Menu + "Shield")] static void Shield() => Make(Elites.Twist.Shield);

    static void Make(Elites.Twist twist)
    {
        if (!Application.isPlaying || Player.Instance == null) { Debug.LogWarning("[Elite] Press Play first."); return; }
        Vector2 hero = Player.Instance.transform.position;
        var nearest = Object.FindObjectsByType<Enemy>()
            .Where(e => e.Twist == Elites.Twist.None && Elites.CanBe(e))
            .OrderBy(e => ((Vector2)e.transform.position - hero).sqrMagnitude).FirstOrDefault();
        if (nearest == null) { Debug.LogWarning("[Elite] No enemy here that can be one."); return; }
        nearest.MakeElite(twist);
        Debug.Log($"[Elite] {nearest.name} is {twist} now.", nearest);
    }
}
