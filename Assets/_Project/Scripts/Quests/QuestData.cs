using System;
using UnityEngine;

/// <summary>
/// One quest. Everything about it is in here, no quest has code of its own: put the asset in Resources/Quests and it is in the game.
/// How far the player is, is never stored: <see cref="Quests"/> reads it from <see cref="StoryFlags"/>.
/// How to add one: ARCHITECTURE.md, "Quests". Afterwards: Tools > OpenWorld > Quests > Check Quests.
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/Quest", fileName = "NewQuest")]
public class QuestData : ScriptableObject
{
    public enum Kind { Main, Sub }

    [Serializable]
    public class Goal
    {
        [Tooltip("The story flag that says it is done.")]
        public string flag;
        [Tooltip("What the yellow arrow points at: the id of a QuestTarget. Empty = no arrow.")]
        public string target;
        [Tooltip("The scene that target is in. From another zone the arrow points at the door that leads there, if there is one.")]
        public string scene;
        [Tooltip("Above 1 = it counts, such as 10 slimes: call Quests.Count(flag) once for each. Only for the one goal of a step.")]
        public int count;
    }

    [Serializable]
    public class Step
    {
        [Tooltip("What the player has to do. Short.")]
        [TextArea(1, 3)] public string text;
        [Tooltip("All of them, in any order. More than one shows a counter (1/3).")]
        public Goal[] goals = Array.Empty<Goal>();
        /// <summary>What the counter counts up to: the goals, or the one goal's count.</summary>
        public int Total => goals.Length == 1 && goals[0].count > 1 ? goals[0].count : goals.Length;
    }

    [Tooltip("Its own name for the code. Never change it later.")]
    public string id;
    public string title;
    public Kind kind;
    [Tooltip("Main quests come first in the list, then the lower number.")]
    public int order;
    [Tooltip("It begins once ALL of these story flags are set.")]
    public string[] startsWith = Array.Empty<string>();
    [Tooltip("Once ANY of these is set it is taken off the list, done or not: the story has moved on.")]
    public string[] endsWith = Array.Empty<string>();
    [Tooltip("For the quest log: up to 3 lines of 35 letters. Empty = nothing is shown.")]
    [TextArea(1, 3)] public string about;
    [Tooltip("The flag of the Affinity reward the quest log shows. Empty = the flag of the last step.")]
    public string affinityFlag;
    [Header("Paid once, when the last step is done (QuestRewards). 0 = none.")]
    public int exp;
    [Tooltip("In bronze. 100 = 1 silver.")]
    public int money;
    [Tooltip("How many mana stones.")]
    public int stones;
    public Grade stone;
    [Tooltip("A major quest: the large banner with its sound. Off = a small notice.")]
    public bool banner;
    [Tooltip("One after the other.")]
    public Step[] steps = Array.Empty<Step>();
}
