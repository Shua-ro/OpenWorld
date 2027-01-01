using System;
using UnityEngine;

/// <summary>
/// The classes as the menu shows them (Art/UI/Title/HeroClasses.asset). A class whose look is ready is filled in
/// there; the menu needs no code for it.
/// </summary>
public class HeroClasses : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Hero hero;
        public string title, weapon, sentence;
        public Sprite portrait;         // on the card; empty = a question mark
        public Sprite classicPortrait;  // shown instead when the player chose the classic portraits; empty = there is only one
        public Sprite savePicture;      // behind a save of this class; empty = the sunset
        public Color accent = Color.white; // edge of the chosen save
        public bool playable;           // false: "Coming later"
    }

    public Entry[] entries;             // in the order of the cards

    public Entry Of(Hero hero) => Array.Find(entries, e => e.hero == hero);
}
