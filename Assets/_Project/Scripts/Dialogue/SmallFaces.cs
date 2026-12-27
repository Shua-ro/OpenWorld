using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Small Elda, standing in the world, wears the face her portrait shows (Tools/Redesign/Elda_Chibi_Faces/BRIEF.md).
/// Works in every talk by itself. A portrait only changes her face, never which way she stands. Only her plain standing pictures are swapped: walking, the sword, sitting and every
/// other pose keep their own faces. The sprites are cut by Tools > OpenWorld > Build Elda Small Faces.
/// </summary>
public static class SmallFaces
{
    const string Who = "Elda", Tears = "hidden_tears";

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
        { "hidden_back", "shadow" }, // seen from behind there is no face, and those pictures stay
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

    /// <summary>What to show in place of this standing picture. kept: a face a story scene holds on to until it lets go, whatever the
    /// portrait says and whether a talk is open. Only her tears still show, while their line is up.</summary>
    public static Sprite Over(Sprite usual, string kept)
    {
        if (usual == null) return null;
        string face = kept;
        if (face == null)
        {
            string portrait = Portrait();
            if (portrait == null || !Table.TryGetValue(portrait, out face)) return usual;
        }
        else if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen && Portrait() == Tears) face = "tears";
        return Standing(usual.name, out string view, out int i) ? Find($"Elda_{face}_{view}_{i}") ?? usual : usual;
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
