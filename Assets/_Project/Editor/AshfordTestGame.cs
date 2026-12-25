using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Ashford > Test Game: plays the Ashford story from a point of your choice, with a save of its own in Library/AshfordTest.
/// The real saves are never opened: they are back as soon as Play stops. In the title menu choose Load game.
/// </summary>
[InitializeOnLoad]
public static class AshfordTestGame
{
    const string Menu = "Tools/OpenWorld/Ashford/Test Game/", Key = "SaveFolder";
    static string Folder => Path.GetFullPath("Library/AshfordTest").Replace('\\', '/');

    static AshfordTestGame() => EditorApplication.playModeStateChanged += state =>
    {
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetString(Key, "") == Folder) SessionState.EraseString(Key);
    };

    static readonly string[] Before = { "Clearing_ScreenComes", "Place_WorldMap", "Clearing_Awake", "Tip_Move", "Tip_Dash", "Picked_Weapon", "Taken_ArrivalSword", "Tip_Attack",
        "Clearing_FirstSlime", "Clearing_Slimes", "Clearing_Screen", "Tip_Level", "Tip_Skill", "Chest_Camp", "Clearing_Done", Town.Evening, "Place_Village" };
    static readonly string[] Square = { "Ashford_SawWell", "Ashford_SawBakery", "Ashford_SawLamp", AshfordScene.Met };
    static readonly string[] Shop = { "Place_EldaShop", EldaShopScene.InShop, EldaShopScene.LampOut };
    static readonly string[] Night = { EldaShopScene.ReadNotice, EldaShopScene.Over };
    static readonly string[] Morning = { EldaShopScene.Slept, Town.Day };

    static readonly string[] SlimesDead = Before.TakeWhile(f => f != "Clearing_Screen").ToArray();
    [MenuItem(Menu + "0. The clearing, the blue screen", priority = 0)] static void Zero() => Play("WorldMap", new Vector2(20.5f, 30.5f), SlimesDead);
    [MenuItem(Menu + "1. Arrival in Ashford", priority = 1)] static void One() => Play("Village", TownBuilder.At(TownBuilder.Arrival.x, TownBuilder.Arrival.y), Before);
    [MenuItem(Menu + "2. Walk to her shop", priority = 2)] static void Two() => Play("Village", TownBuilder.At(14f, 10f), Before, Square);
    [MenuItem(Menu + "3. Her shop, the tea", priority = 3)] static void Three() => Play(Town.Shop, EldaShopBuilder.At(10.9f, 7f), Before, Square);
    [MenuItem(Menu + "4. The notice", priority = 4)] static void Four() => Play(Town.Shop, EldaShopBuilder.At(12f, 7f), Before, Square, Shop);
    [MenuItem(Menu + "5. The night", priority = 5)] static void Five() => Play(Town.Shop, EldaShopBuilder.At(12f, 7f), Before, Square, Shop, Night);
    [MenuItem(Menu + "6. The morning and the sword", priority = 6)] static void Six() => Play(Town.Shop, EldaShopBuilder.At(12f, 7f), Before, Square, Shop, Night, Morning);
    [MenuItem(Menu + "7. Walk to the gate", priority = 7)] static void Seven() => Play("Village", TownBuilder.At(22f, 10.3f), Before, Square, Shop, Night, Morning, new[] { EldaShopScene.LeftForGate });
    [MenuItem(Menu + "8. The open gate", priority = 8)] static void Eight() => Play("Village", TownBuilder.At(5f, 12f), Before, Square, Shop, Night, Morning, new[] { EldaShopScene.LeftForGate, GateScene.Reached, GateScene.Over });
    [MenuItem(Menu + "9. Inside the gate", priority = 9)] static void Nine() => Play("DGrade", new Vector2(4.5f, 3.6f), Before, Square, Shop, Night, Morning, new[] { EldaShopScene.LeftForGate, GateScene.Reached, GateScene.Over, ClosedGate.Entered, "Place_DGrade" });

    static void Play(string zone, Vector2 at, params string[][] flags)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Ashford] Stop the game first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        SessionState.SetString(Key, Folder);
        var sword = new SaveData.Stack { item = "Sword Level 1", count = 1, roll = new SaveData.Roll { title = "", lines = new List<ItemLine>() } };
        var potion = sword;
        (potion.item, potion.slot, potion.count) = ("Health Potion", 4, 3);
        sword.slot = 4;
        bool ok = SaveFiles.Write(0, new SaveData
        {
            savedAt = System.DateTime.Now.ToString("s"), seconds = 60f, heroName = "Tester", zone = zone, position = at, level = 2, exp = 100f, life = 219f, strength = 1,
            skills = new List<string> { "KB0" }, worn = new List<SaveData.Stack> { sword }, hotbar = new List<SaveData.Stack> { potion }, flags = flags.SelectMany(f => f).ToList(),
        });
        if (!ok) { SessionState.EraseString(Key); return; }
        Debug.Log("[Ashford] Test game: choose Load game in the title menu. Your real saves are not touched.");
        EditorApplication.EnterPlaymode();
    }
}
