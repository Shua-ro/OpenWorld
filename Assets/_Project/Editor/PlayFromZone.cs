using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Play always starts the real game, from Bootstrap, whichever of its scenes is open.
/// Tick Tools > OpenWorld > Play From Open Scene to start in the open zone (WorldMap, Village...)
/// instead: no title screen, and nothing is loaded or saved. Handy while designing one.
/// Scenes that aren't in the build's scene list play on their own, as usual.
/// </summary>
[InitializeOnLoad]
static class PlayFromZone
{
    const string Item = "Tools/OpenWorld/Play From Open Scene", Key = "OpenWorld.PlayFromOpenScene";

    static bool On => EditorPrefs.GetBool(Key, false);

    [MenuItem(Item)]
    static void Toggle() { EditorPrefs.SetBool(Key, !On); Choose(); }

    [MenuItem(Item, true)]
    static bool Tick() { Menu.SetChecked(Item, On); return true; }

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
        SessionState.SetString("PlayZone", On && known && open.name != Zones.Home && open.name != Zones.UI ? open.name : "");
    }
}
