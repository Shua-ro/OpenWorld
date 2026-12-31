using System;
using System.Linq;
using UnityEngine;

/// <summary>
/// Every place of the game: the files in Resources/Places (<see cref="PlaceData"/>). A new place needs only its scene and a
/// file there; no code. The map itself is drawn by <see cref="WorldMapScreen"/>.
///
/// A place is found once the hero has been there or has stood on an altar that leads there.
/// Saved as the story flag "Place_" + scene name.
/// </summary>
public static class WorldPlaces
{
    static PlaceData[] files, onMap;

    /// <summary>With the rooms.</summary>
    public static PlaceData[] Files => files ??= Resources.LoadAll<PlaceData>("Places").OrderBy(p => p.order).ThenBy(p => p.name, StringComparer.Ordinal).ToArray();
    /// <summary>What is on the map.</summary>
    public static PlaceData[] All => onMap ??= Files.Where(p => !p.isRoom && !p.offMap).ToArray();

    /// <summary>Reads the files again (Play starts, or a file was added in the editor).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reload() => files = onMap = null;

    /// <summary>Null if it has no file.</summary>
    public static PlaceData Find(string scene) => Array.Find(Files, p => p.Scene == scene);

    public static string NameOf(string scene) => Find(scene)?.label ?? scene;

    /// <summary>How good the gear of ordinary enemies is there.</summary>
    public static Grade GradeOf(string scene) => Find(scene)?.lootGrade ?? Grade.F;

    static string Flag(string scene) => "Place_" + scene;

    public static bool IsFound(PlaceData place) => place.startsFound || StoryFlags.Has(Flag(place.Scene));

    /// <summary>True only the first time.</summary>
    public static bool MarkFound(string scene)
    {
        PlaceData place = Find(scene);
        if (place == null) { Debug.LogError($"[Places] '{scene}' has no file in Resources/Places: no name, not on the map, F gear."); return false; }
        if (StoryFlags.Has(Flag(scene))) return false;
        bool news = !IsFound(place);
        StoryFlags.Set(Flag(scene));
        return news;
    }
}
