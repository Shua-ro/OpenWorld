using UnityEngine;

/// <summary>The pictures of one person for the conversation box, called Elda_sad. Filled by Tools > OpenWorld > Refresh Talk Faces.</summary>
public class TalkFaces : ScriptableObject
{
    public Sprite[] faces = new Sprite[0];
    /// <summary>The classic set, same names, for those who have two (<see cref="GameSettings.NewPortraits"/>).</summary>
    public Sprite[] classic = new Sprite[0];
    /// <summary>The wide set, same names: takes the place of <see cref="faces"/> once <see cref="wideSince"/> is set (empty = always), with the new portraits only.</summary>
    public Sprite[] wide = new Sprite[0];
    public string wideSince;
    /// <summary>Until then, wide as well: what he wore before (the hoodie). Empty = <see cref="faces"/>.</summary>
    public Sprite[] wideBefore = new Sprite[0];
}
