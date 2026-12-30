using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Quests. "Build Quests" makes the first quests of the game where they are missing; it never changes one that exists,
/// so quests are changed in the Inspector. "Check Quests" looks for mistakes in all of them. How to add a quest: ARCHITECTURE.md.
/// </summary>
public static class QuestBuilder
{
    const string Folder = "Assets/_Project/Resources/Quests", Scenes = "Assets/_Project/Scenes/";

    [MenuItem("Tools/OpenWorld/Quests/Build Quests")]
    static void Build()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();

        Make("Ashford_FirstEvening", "Back in Ashford", QuestData.Kind.Main, 10, "",
            new[] { Town.Evening }, new[] { Town.Day, AshfordScene.Met },
            Step("Look at the well, the bakery and the crooked lamp", ("Ashford_SawWell", "Well", "Village"), ("Ashford_SawBakery", "Bakery", "Village"), ("Ashford_SawLamp", "CrookedLamp", "Village")));

        // It took the place of "The Next Morning". The arrow to somebody in another zone points at the door that leads there.
        AssetDatabase.DeleteAsset(Folder + "/Ashford_TalkToElda.asset");
        Make("Ashford_Shopkeeper", "The Shopkeeper", QuestData.Kind.Main, 20, "",
            new[] { AshfordScene.Met }, new[] { GateScene.Over },
            Step("Follow Elda to her shop", (EldaShopScene.InShop, "Elda", Town.Shop)),
            Step("Read the notice on the wall", (EldaShopScene.ReadNotice, "Notice", Town.Shop)),
            Step("Follow Elda to the gate", (GateScene.Reached, "EldaAtGate", "Village")));

        // No arrow in the dungeon: finding the way is the dungeon.
        Make("Ashford_OldGulper", "The One That Swallows", QuestData.Kind.Sub, 10, "???",
            new[] { GateScene.Over }, new string[0],
            Step("Enter the gate", (ClosedGate.Entered, "Gate", "Village")),
            Step("Find the boss room", (BossRoom.Found, "", "")),
            Step("Defeat Old Gulper alone", (AfterBossScene.Over, "", "")));

        // Words: Nine_Days_Late_Script.md. No arrow from the dungeon to the guard: no door leads there.
        Make("NineDaysLate", "Nine Days Late", QuestData.Kind.Main, 30, "",
            new[] { AfterBossScene.Over }, new string[0],
            Step("Search the boss room", (GuardCap.Taken, "GuardCap", "DGrade")),
            Step("Return the cap to the guards", (CapGuardScene.Over, "CapGuard", "Village")),
            Step("Visit the shop", (BootsScene.Over, "Elda", Town.Shop)));

        // Words: A_Place_to_Stay_Draft.md.
        Make("APlaceToStay", "A Place to Stay", QuestData.Kind.Main, 35, "",
            new[] { InnStay.Out }, new string[0],
            Step("Find a place to stay", (InnStay.Found, "Innkeeper", Town.Inn)),
            Step("Pay 5 bronze", (InnStay.Paid, "Innkeeper", Town.Inn)),
            Step("Sleep", (InnStay.Slept, "InnBed", Town.InnUpstairs)));

        AssetDatabase.SaveAssets();
        Check();
    }

    static QuestData.Step Step(string text, params (string flag, string target, string scene)[] goals) => new QuestData.Step
    {
        text = text,
        goals = goals.Select(g => new QuestData.Goal { flag = g.flag, target = g.target, scene = g.scene }).ToArray(),
    };

    static void Make(string id, string title, QuestData.Kind kind, int order, string reward, string[] startsWith, string[] endsWith, params QuestData.Step[] steps)
    {
        string path = $"{Folder}/{id}.asset";
        if (AssetDatabase.LoadAssetAtPath<QuestData>(path) != null) return;
        var q = ScriptableObject.CreateInstance<QuestData>();
        (q.id, q.title, q.kind, q.order, q.reward, q.startsWith, q.endsWith, q.steps) = (id, title, kind, order, reward, startsWith, endsWith, steps);
        if (id == "Ashford_OldGulper") q.affinityFlag = "Boss_OldGulper"; // Elda's row is on the fight, not on the last step
        AssetDatabase.CreateAsset(q, path);
    }

    // ------------------------------------------------------------ the check

    [MenuItem("Tools/OpenWorld/Quests/Check Quests")]
    static void Check()
    {
        var wrong = Problems();
        foreach (var p in wrong) Debug.LogError("[Quests] " + p);
        if (wrong.Count == 0) Debug.Log($"[Quests] {All().Length} quests, nothing wrong.");
    }

    static QuestData[] All() => AssetDatabase.FindAssets("t:QuestData").Select(g => AssetDatabase.LoadAssetAtPath<QuestData>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

    public static List<string> Problems()
    {
        var wrong = new List<string>();
        var all = All();
        foreach (var twice in all.GroupBy(q => q.id).Where(g => g.Count() > 1))
            wrong.Add($"The id '{twice.Key}' is used by {twice.Count()} quests: {string.Join(", ", twice.Select(q => q.name))}.");

        // Everything that can set a flag: code, conversations and scenes. The quests themselves don't count.
        string text = string.Join("\n", new[] { "*.cs", "*.asset", "*.unity", "*.prefab" }
            .SelectMany(kind => Directory.GetFiles("Assets/_Project", kind, SearchOption.AllDirectories))
            .Select(f => f.Replace('\\', '/'))
            .Where(f => !f.StartsWith(Folder) && !f.EndsWith("/QuestBuilder.cs") && new FileInfo(f).Length < 20_000_000)
            .Select(File.ReadAllText));
        bool Known(string flag) => Regex.IsMatch(text, $@"(?<![\w]){Regex.Escape(flag)}(?![\w])");

        var targets = new Dictionary<string, List<string>>(); // scene -> ids
        foreach (var q in all)
        {
            void Bad(string what) => wrong.Add($"{q.name}: {what}");
            if (!AssetDatabase.GetAssetPath(q).StartsWith(Folder + "/")) Bad($"it is not in {Folder}, so the game doesn't know it.");
            if (string.IsNullOrWhiteSpace(q.id)) Bad("it has no id.");
            if (string.IsNullOrWhiteSpace(q.title)) Bad("it has no title.");
            if (q.startsWith.Length == 0) Bad("it has no flag to start with, so everybody has it from the first second.");
            if (q.steps.Length == 0) Bad("it has no steps.");
            foreach (var flag in q.startsWith.Concat(q.endsWith).Concat(q.steps.SelectMany(s => s.goals).Select(g => g.flag)).Distinct())
                if (string.IsNullOrWhiteSpace(flag)) Bad("one of its flags is empty.");
                else if (!Known(flag)) Bad($"nothing in the game sets the flag '{flag}'.");
            for (int i = 0; i < q.steps.Length; i++)
            {
                var s = q.steps[i];
                if (string.IsNullOrWhiteSpace(s.text)) Bad($"step {i + 1} has no text.");
                if (s.goals.Length == 0) Bad($"step {i + 1} has no goal, so it can never be done.");
                foreach (var g in s.goals.Where(g => !string.IsNullOrEmpty(g.target)))
                {
                    if (string.IsNullOrEmpty(g.scene)) { Bad($"the target '{g.target}' has no scene."); continue; }
                    if (!targets.TryGetValue(g.scene, out var ids)) targets[g.scene] = ids = TargetsIn(g.scene);
                    int count = ids == null ? -1 : ids.Count(id => id == g.target);
                    if (count < 0) Bad($"there is no scene '{g.scene}'.");
                    else if (count != 1) Bad($"{count} objects in {g.scene} have a QuestTarget '{g.target}', it must be one.");
                }
            }
        }
        return wrong;
    }

    // Read from the file, so no scene has to be opened. A target inside a prefab is not seen: put it on an object of the scene.
    static List<string> TargetsIn(string scene)
    {
        string path = Directory.GetFiles(Scenes, scene + ".unity", SearchOption.AllDirectories).FirstOrDefault();
        if (path == null) return null;
        string guid = AssetDatabase.AssetPathToGUID("Assets/_Project/Scripts/Quests/QuestTarget.cs");
        return File.ReadAllText(path).Split(new[] { "--- !u!" }, StringSplitOptions.None).Where(part => part.Contains(guid))
            .Select(part => Regex.Match(part, @"^  id: (.*?)\r?$", RegexOptions.Multiline).Groups[1].Value.Trim()).ToList();
    }
}
