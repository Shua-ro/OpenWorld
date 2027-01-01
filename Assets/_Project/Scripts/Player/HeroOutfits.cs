using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the hero wears, decided here and nowhere else: by the story flags, so it is right after loading, dying and travelling.
/// The animations and scenes only know his plain pictures (in socks); <see cref="Dress"/> gives the same picture in his clothes of now.
/// The list is Resources/HeroOutfits.asset, built by Tools > OpenWorld > Build Hero Outfits.
/// </summary>
public class HeroOutfits : ScriptableObject
{
    [Serializable]
    public class Outfit
    {
        public string name;
        [Tooltip("He wears it from this story flag on")] public string sinceFlag;
        [Tooltip("One for each plain picture, in the same order")] public Sprite[] pictures;
    }

    public Sprite[] plain;
    [Tooltip("In the order he gets them: the last one whose flag is set counts")] public Outfit[] outfits;

    static HeroOutfits all;
    Dictionary<Sprite, int> numbers; // of every picture, plain or not

    /// <summary>What he wears now. Null = as he came, in his socks.</summary>
    public Outfit Worn => Array.FindLast(outfits, o => StoryFlags.Shown(o.sinceFlag));

    /// <summary>This picture of him in what he wears now. A picture that isn't in the list stays as it is.</summary>
    public static Sprite Dress(Sprite picture)
    {
        if (picture == null) return null;
        if (all == null) all = Resources.Load<HeroOutfits>("HeroOutfits");
        return all == null ? picture : all.For(picture);
    }

    Sprite For(Sprite picture)
    {
        if (numbers == null)
        {
            numbers = new Dictionary<Sprite, int>();
            Number(plain);
            foreach (var o in outfits) Number(o.pictures);
        }
        if (!numbers.TryGetValue(picture, out int i)) return picture;
        var worn = Worn;
        return worn == null ? plain[i] : worn.pictures[i];
    }

    void Number(Sprite[] pictures)
    {
        for (int i = 0; i < pictures.Length; i++) if (pictures[i] != null) numbers[pictures[i]] = i;
    }
}
