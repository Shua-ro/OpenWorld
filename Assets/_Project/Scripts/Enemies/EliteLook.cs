using UnityEngine;

/// <summary>The materials and pictures of the elite look, in Resources/EliteLook.asset.</summary>
public class EliteLook : ScriptableObject
{
    [Tooltip("One flat colour in the shape of the picture (Flat.shader).")]
    public Material flat;
    public Material plain, glow, danger;
    [Tooltip("Smallest first, three pictures each: whole, cracked, nearly broken.")]
    public Sprite[] bubbles = new Sprite[0];
    [Tooltip("The light on the floor, one for each bubble size.")]
    public Sprite[] lights = new Sprite[0];

    static EliteLook loaded;
    public static EliteLook Get => loaded != null ? loaded : loaded = Resources.Load<EliteLook>("EliteLook");
}
