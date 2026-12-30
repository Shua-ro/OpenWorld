using System;
using UnityEngine;

/// <summary>
/// How close the hero can get to one person. Put the asset in Resources/Affinity and the person is in the game: no code.
/// The points are never stored: <see cref="Affinity"/> adds up the rewards whose story flag is set.
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/Affinity", fileName = "NewAffinity")]
public class AffinityData : ScriptableObject
{
    [Serializable]
    public class Step
    {
        public string name;
        public int points;
        [Tooltip("What it opens, for the Bonds page. Empty = nothing is said")] public string opens;
    }

    [Serializable]
    public class Reward
    {
        [Tooltip("The story flag that gives it. Once.")] public string flag;
        public int points;
        [Tooltip("What he did, for the Bonds page. Short.")] public string words;
    }

    /// <summary>A small thing between the steps: better prices with a merchant of the same name (see <see cref="Merchant"/>).</summary>
    [Serializable]
    public class Perk
    {
        public int points;
        [Tooltip("For the Bonds page. Short.")] public string name, opens;
        [Tooltip("Percent. Of several, the largest he has reached counts.")] public int asksLess, paysMore;
    }

    [Tooltip("Its own name for the code. Never change it later.")] public string id;
    public string displayName;
    [Tooltip("One short line: what and where.")] public string who;
    public Sprite face;
    [Tooltip("The story flag that says he has met this person.")] public string metFlag;
    [Tooltip("The lowest first, and the first at 0. Reaching one sets the flag Affinity_(id)_(name): a quest can start with it.")]
    public Step[] steps = Array.Empty<Step>();
    public Reward[] rewards = Array.Empty<Reward>();
    public Perk[] perks = Array.Empty<Perk>();

    [Header("The talk of the day, before the trade window opens")]
    [Tooltip("The talk file. Its talks take turns, only those whose @when holds. Empty = none.")] public string dailyFile;
    [Tooltip("For each day he talked with this person.")] public int dailyPoints;
    [Tooltip("For the Bonds page. The number of days follows.")] public string dailyWords;
}
