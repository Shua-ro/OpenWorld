using System;

/// <summary>Which items are mana stones, and of which grade. It is in their name, such as "ManaStoneFGrade": save files store that.</summary>
public static class ManaStones
{
    const string First = "ManaStone", Last = "Grade";

    public static string NameOf(Grade grade) => First + grade + Last;

    /// <summary>Null = not a mana stone.</summary>
    public static Grade? GradeOf(string itemName)
    {
        foreach (Grade grade in Enum.GetValues(typeof(Grade)))
            if (itemName == NameOf(grade)) return grade;
        return null;
    }

    public static Grade? GradeOf(Item item) => item != null ? GradeOf(item.itemName) : null;
}
