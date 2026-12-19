using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Organize Project Folders
///
/// Moves the game's own assets into Assets/_Project using Unity's own
/// AssetDatabase.MoveAsset, which keeps every GUID (and so every drag-and-drop
/// reference) intact and updates the Build Settings scene list.
/// Safe to run more than once: anything already moved is skipped.
/// </summary>
public static class ProjectOrganizer
{
    // Order matters: Sprites/Animation moves out before the rest of Sprites becomes Art.
    static readonly (string from, string to)[] Moves =
    {
        ("Assets/Scenes", "Assets/_Project/Scenes"),
        ("Assets/Prefabs", "Assets/_Project/Prefabs"),
        ("Assets/Sprites/Animation", "Assets/_Project/Animations"),
        ("Assets/Sprites", "Assets/_Project/Art"),
        ("Assets/Tiles", "Assets/_Project/Tiles"),
        ("Assets/Tile Palette", "Assets/_Project/TilePalettes"),
        ("Assets/Font", "Assets/_Project/Fonts"),
        ("Assets/minimapRenderTexture.renderTexture", "Assets/_Project/Rendering/minimapRenderTexture.renderTexture"),
    };

    [MenuItem("Tools/OpenWorld/Organize Project Folders")]
    static void Organize()
    {
        bool go = EditorUtility.DisplayDialog(
            "Organize Project Folders",
            "Move Scenes, Prefabs, Sprites, Tiles, Tile Palette, Font and the minimap render texture into Assets/_Project?\n\n" +
            "References are kept (Unity moves the .meta files). Commit or back up first so it's easy to undo.",
            "Move them", "Cancel");
        if (!go) return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string summary = string.Join("\n", RunMoves());
        Debug.Log("Organize Project Folders:\n" + summary);
        EditorUtility.DisplayDialog("Organize Project Folders", summary, "OK");
    }

    /// <summary>Does the moves with no dialogs. Returns one report line per move.</summary>
    public static List<string> RunMoves()
    {
        // One move at a time (no batching), so folders created along the way exist for the next move.
        var report = new List<string>();
        foreach (var (from, to) in Moves)
            report.Add(Move(from, to));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return report;
    }

    static string Move(string from, string to)
    {
        if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(from, AssetPathToGUIDOptions.OnlyExistingAssets)))
            return $"skipped  {from} (not found, probably already moved)";

        if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(to, AssetPathToGUIDOptions.OnlyExistingAssets)))
            return $"skipped  {from} ({to} already exists)";

        EnsureFolder(ParentOf(to));

        string error = AssetDatabase.MoveAsset(from, to);
        return string.IsNullOrEmpty(error)
            ? $"moved    {from}  ->  {to}"
            : $"FAILED   {from}: {error}";
    }

    static string ParentOf(string path) => path.Substring(0, path.LastIndexOf('/'));

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;

        string parent = ParentOf(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder.Substring(parent.Length + 1));
    }
}
