using UnityEngine;

/// <summary>
/// One place: a scene the hero can travel to. The file is Resources/Places/(scene name).asset and the game finds it by itself.
/// Never rename it: saves use the scene's name. How to add a place: ARCHITECTURE.md, "How to add".
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/Place")]
public class PlaceData : ScriptableObject
{
    [Tooltip("What the player calls it: on the map and on the save slots.")]
    public string label;
    [Tooltip("Stone floor: the hero's steps sound like it. Off = grass.")]
    public bool stoneFloor;
    [Tooltip("A room inside a place (a shop): it isn't on the map, and the rest below doesn't count.")]
    public bool isRoom;
    [Tooltip("A dungeon behind a gate: not on the map, only its gate leads there. The rest below doesn't count.")]
    public bool offMap;

    [Tooltip("Outside: at night its enemies are harder and drop better things (NightRules). Skeletons need SkeletonFight.Hurt to use the night's damage before they stand in such a place.")]
    public bool wildAtNight;

    [Header("On the world map")]
    [Tooltip("Middle of the picture on the 640x360 screen, from the top left. Stay inside x 70-570, y 85-275, about 105 apart sideways and 85 up and down.")]
    public Vector2 at;
    public Sprite picture;
    [Tooltip("The altar to arrive on when the altar you leave from has no path of its own to here.")]
    public string altar;
    [Tooltip("Scene name of the place its trail comes from. Empty = no trail.")]
    public string trailFrom;
    [Tooltip("Known from the start of the game.")]
    public bool startsFound;
    [Tooltip("Lower ones are drawn first.")]
    public int order;

    public string Scene => name;
}
