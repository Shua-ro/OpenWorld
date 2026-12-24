using System;
using UnityEngine;

/// <summary>
/// The places on the world map, one row per zone: Resources/WorldPlaces. A new zone needs only a new
/// row there (and a picture); no code. The map itself is drawn by <see cref="WorldMapScreen"/>.
///
/// A place is found once the hero has been there or has stood on an altar that leads there.
/// Saved as the story flag "Place_" + scene name.
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/World Places")]
public class WorldPlaces : ScriptableObject
{
    [Serializable]
    public class Place
    {
        [Tooltip("The zone's scene name. Never change it: saves use it.")]
        public string scene;
        [Tooltip("What the player calls it: on the map and on the save slots.")]
        public string name;
        [Tooltip("Middle of the picture on the 640x360 screen, from the top left. Stay inside x 70-570, y 85-275, about 105 apart sideways and 85 up and down.")]
        public Vector2 at;
        public Sprite picture;
        [Tooltip("The altar to arrive on when the altar you leave from has no path of its own to here.")]
        public string altar;
        [Tooltip("Scene name of the place its trail comes from. Empty = no trail.")]
        public string trailFrom;
        [Tooltip("Known from the start of the game.")]
        public bool startsFound;
        [Tooltip("Stone floor: the hero's steps sound like it. Off = grass.")]
        public bool stoneFloor;
    }

    public Place[] places = Array.Empty<Place>();
    [Tooltip("Zones that are a room inside a place (a shop): only their name and floor count, they are not on the map.")]
    public Place[] rooms = Array.Empty<Place>();

    static WorldPlaces loaded;
    public static Place[] All
    {
        get
        {
            if (loaded == null) loaded = Resources.Load<WorldPlaces>("WorldPlaces");
            return loaded != null ? loaded.places : Array.Empty<Place>();
        }
    }

    public static Place Find(string scene) => Array.Find(All, p => p.scene == scene) ?? (loaded != null ? Array.Find(loaded.rooms, p => p.scene == scene) : null);

    public static string NameOf(string scene) => Find(scene)?.name ?? scene;

    static string Flag(string scene) => "Place_" + scene;

    public static bool IsFound(Place place) => place.startsFound || StoryFlags.Has(Flag(place.scene));

    /// <summary>True only the first time.</summary>
    public static bool MarkFound(string scene)
    {
        Place place = Find(scene);
        if (place == null || StoryFlags.Has(Flag(scene))) return false;
        bool news = !IsFound(place);
        StoryFlags.Set(Flag(scene));
        return news;
    }
}
