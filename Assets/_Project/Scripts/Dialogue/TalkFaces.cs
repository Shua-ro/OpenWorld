using UnityEngine;

/// <summary>The pictures of one person for the conversation box, called Elda_sad. Filled by Tools > OpenWorld > Refresh Talk Faces.</summary>
public class TalkFaces : ScriptableObject
{
    public Sprite[] faces = new Sprite[0];
    /// <summary>The classic set, same names, for those who have two (<see cref="GameSettings.NewPortraits"/>).</summary>
    public Sprite[] classic = new Sprite[0];
}
