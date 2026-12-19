using UnityEngine;

/// <summary>
/// A baked minimap for one scene: a small pixel picture of its tilemaps and where
/// that picture sits in the world. Made by Tools > OpenWorld > Bake Minimap.
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/Minimap Data")]
public class MinimapData : ScriptableObject
{
    [Tooltip("Scene this map belongs to (the minimap shows it while that scene is loaded).")]
    public string sceneName;
    public Texture2D map;
    [Tooltip("World position of the map picture's bottom-left corner.")]
    public Vector2 worldMin;
    [Tooltip("Map pixels per world unit.")]
    public float pixelsPerUnit = 1f;

    public Vector2 WorldSize => map != null ? new Vector2(map.width, map.height) / pixelsPerUnit : Vector2.zero;
}
