using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Small Elda, standing in the world, wears the face her portrait shows (Tools/Redesign/Elda_Chibi_Faces/BRIEF.md).
/// Works in every talk by itself. Only her plain standing pictures are swapped: walking, the sword, sitting and every
/// other pose keep their own faces. The sprites are cut by Tools > OpenWorld > Build Elda Small Faces.
/// </summary>
public static class SmallFaces
{
    const string Who = "Elda", TurnedAway = "hidden_back";

    // The one table: portrait → small face. A portrait that isn't here leaves her as she is.
    static readonly Dictionary<string, string> Table = new()
    {
        { "polite_smile", "smile" }, { "teasing", "smile" },
        { "sweet_smile", "happy" },
        { "cold", "cold" }, { "unimpressed", "cold" }, { "commanding", "cold" }, { "determined", "cold" },
        { "stunned", "shocked" },
        { "sad", "sad" }, { "anxious", "sad" },
        { "embarrassed", "shy" },
        { "upset", "upset" },
        { "hidden_turned", "shadow" }, { "hidden_shadow", "shadow" },
        { "hidden_tears", "tears" },
    };

    static Dictionary<string, Sprite> sprites;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => sprites = null;

    static Sprite Find(string name)
    {
        sprites ??= Resources.LoadAll<Sprite>("SmallFaces").ToDictionary(s => s.name);
        return sprites.TryGetValue(name, out var sprite) ? sprite : null;
    }

    /// <summary>The same picture of her walk ("Elda_Walk_05") with her eyes in shadow.</summary>
    public static Sprite InShadow(Sprite step) => Find(step.name.Replace("Elda_Walk_", "Elda_Walk_Shadow_")) ?? step;

    static string Portrait()
    {
        var box = DialogueSystem.Instance;
        var face = box != null ? box.Wearing(Who) : null;
        return face != null ? face.name.Substring(Who.Length + 1) : null;
    }

    /// <summary>What to show in place of this standing picture. kept: a face a story scene holds on to, whatever the portrait says.
    /// back: her three pictures from behind, for when nobody turns her.</summary>
    public static Sprite Over(Sprite usual, string kept, bool turnedByScene, Sprite[] back, int frame, ref bool flip)
    {
        string portrait = usual != null && kept == null ? Portrait() : null;
        if (usual == null || kept == null && portrait == null || !Standing(usual.name, out string view, out int i)) return usual;
        if (kept == null && portrait == TurnedAway)
        {
            // Where a scene has turned her, she stays turned.
            if (turnedByScene || back == null || frame >= back.Length) return usual;
            flip = false;
            return back[frame];
        }
        string face = kept;
        if (face == null && !Table.TryGetValue(portrait, out face)) return usual;
        return Find($"Elda_{face}_{view}_{i}") ?? usual;
    }

    // "Elda_front_0" and "Elda_side_2" of Elda.png, or the standing cells of Elda_Walk.png (rows of 9: down, left, right, up).
    static bool Standing(string name, out string view, out int i)
    {
        view = null;
        i = 0;
        if (name.StartsWith("Elda_front_") || name.StartsWith("Elda_side_"))
        {
            view = name.StartsWith("Elda_front_") ? "front" : "side";
            return int.TryParse(name.Substring(name.LastIndexOf('_') + 1), out i);
        }
        if (!name.StartsWith("Elda_Walk_") || !int.TryParse(name.Substring("Elda_Walk_".Length), out int cell)) return false;
        i = cell % 9;
        int row = cell / 9;
        view = row == 0 ? "walkfront" : row == 1 ? "walkleft" : row == 2 ? "walkside" : null;
        return view != null && i < 3;
    }
}
