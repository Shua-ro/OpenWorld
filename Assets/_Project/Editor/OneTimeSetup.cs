using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Runs once, automatically, the next time Unity loads the project:
///   1. Adds the Pixel Perfect Camera to the main camera in WorldMap and DGrade (and saves them).
///   2. Runs Tools > OpenWorld > Organize Project Folders.
/// Then it remembers it's done (a marker file in ProjectSettings, so it's in git
/// and never runs twice). Both tools stay in the Tools menu for later use.
/// Safe to delete this script once it has run.
/// </summary>
[InitializeOnLoad]
static class OneTimeSetup
{
    const string Marker = "ProjectSettings/OpenWorldSetupDone.txt";
    static readonly string[] CameraScenes = { "WorldMap", "DGrade" };

    static OneTimeSetup()
    {
        if (System.IO.File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (System.IO.File.Exists(Marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;

        // Don't lose the user's unsaved work. If they cancel, try again next reload.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var report = new List<string>();
        SceneSetup[] openScenes = EditorSceneManager.GetSceneManagerSetup();

        // 1. Pixel Perfect Camera, before anything moves.
        foreach (string sceneName in CameraScenes)
            report.Add(AddPixelPerfect(sceneName));
        if (openScenes.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(openScenes);

        // 2. Folder organizing (Unity's own move, so every reference is kept).
        report.AddRange(ProjectOrganizer.RunMoves());

        System.IO.File.WriteAllText(Marker,
            "OpenWorld one-time setup ran (Pixel Perfect Camera + Organize Project Folders). Delete to run again.\n");

        string summary = string.Join("\n", report);
        Debug.Log("OpenWorld one-time setup:\n" + summary);
        EditorUtility.DisplayDialog("OpenWorld one-time setup", summary, "OK");
    }

    static string AddPixelPerfect(string sceneName)
    {
        string path = null;
        foreach (string guid in AssetDatabase.FindAssets("t:Scene " + sceneName))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == sceneName) { path = p; break; }
        }
        if (path == null) return $"skipped  Pixel Perfect Camera in {sceneName} (scene not found)";

        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        Camera cam = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<Camera>(true))
                if (c.CompareTag("MainCamera")) { cam = c; break; }
            if (cam != null) break;
        }
        if (cam == null) return $"skipped  Pixel Perfect Camera in {sceneName} (no MainCamera)";

        PixelPerfectSetup.Configure(cam);
        EditorSceneManager.SaveScene(scene);
        return $"added    Pixel Perfect Camera to '{cam.name}' in {sceneName}";
    }
}
