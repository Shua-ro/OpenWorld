using System;
using UnityEngine;

/// <summary>
/// One conversation. Create with Assets > Create > OpenWorld > Dialogue.
/// Lines play in order. A line with choices waits for the player to pick one.
/// </summary>
[CreateAssetMenu(menuName = "OpenWorld/Dialogue", fileName = "NewDialogue")]
public class DialogueData : ScriptableObject
{
    [Tooltip("Esc does not close it: the story needs all of it.")] public bool mustFinish;
    [Tooltip("Spoken in the dark: hers is a dark shape, his is very dark.")] public bool inTheDark;
    [Tooltip("Above 0: every line goes on by itself after this many seconds, keys do nothing and the game doesn't stop.")] public float goesOnAfter;
    public DialogueLine[] lines = new DialogueLine[0];
}

[Serializable]
public class DialogueLine
{
    [Tooltip("Empty = the NPC's name. You = the hero; shows his own name once he has said it.")] public string speaker;
    [Tooltip("Empty = the NPC's portrait.")] public Sprite portrait;
    [Tooltip("{name} = the hero's name.")] [TextArea(2, 4)] public string text;
    [Tooltip("Story flag set when this line is shown (optional).")] public string setFlag;
    [Tooltip("Ends the conversation after this line (when it has no choices).")] public bool endHere;
    [Tooltip("The player types the hero's name after this line, then it goes on.")] public bool askName;
    [Tooltip("2-4 options. Leave empty to just continue.")] public DialogueChoice[] choices = new DialogueChoice[0];
}

[Serializable]
public class DialogueChoice
{
    public string text;
    [Tooltip("Line index to jump to. -1 = end the conversation.")] public int goTo = -1;
    [Tooltip("Story flag set when picked (optional).")] public string setFlag;
}
