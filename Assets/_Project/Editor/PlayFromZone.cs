using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Press Play in any zone scene (WorldMap, Village...) and the game starts properly, from Bootstrap,
/// in that zone. With Bootstrap or UI open it starts at the beginning. Scenes that aren't in the
/// build's scene list play on their own, as usual.
/// </summary>
[InitializeOnLoad]
static class PlayFromZone
{
    static PlayFromZone()
    {
        EditorApplication.delayCall += Choose;
        EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Choose();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.ExitingEditMode) return;
            Choose();
            // The game loads scenes from disk, so unsaved painting wouldn't show up.
            if (EditorSceneManager.playModeStartScene != null && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorApplication.isPlaying = false;
        };
    }

    static void Choose()
    {
        if (EditorApplication.isPlaying) return;
        Scene open = SceneManager.GetActiveScene();
        var inBuild = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        string home = inBuild.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == Zones.Home);
        bool known = home != null && inBuild.Contains(open.path);
        EditorSceneManager.playModeStartScene = known ? AssetDatabase.LoadAssetAtPath<SceneAsset>(home) : null;
        SessionState.SetString("PlayZone", known && open.name != Zones.Home && open.name != Zones.UI ? open.name : "");
    }
}
