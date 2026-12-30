using System;

/// <summary>A day of the game's calendar: January to December with their real lengths, never a leap year. The first day of year 1 is a Monday. Compare two with their <see cref="Index"/>.</summary>
public readonly struct GameDate
{
    static readonly string[] Months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
    static readonly string[] Weekdays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
    static readonly int[] Lengths = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };

    /// <summary>Days since January 1 of year 1.</summary>
    public readonly int Index;

    public GameDate(int index) => Index = Math.Max(0, index);

    /// <summary>All of them count from 1.</summary>
    public GameDate(int year, int month, int day)
    {
        Index = (year - 1) * 365 + day - 1;
        for (int m = 1; m < month; m++) Index += Lengths[m - 1];
    }

    public int Year => Index / 365 + 1;
    public int Month => Split().month;
    public int Day => Split().day;
    public string Weekday => Weekdays[Index % 7];

    public GameDate Next() => new GameDate(Index + 1);

    (int month, int day) Split()
    {
        int left = Index % 365, month = 0;
        while (left >= Lengths[month]) left -= Lengths[month++];
        return (month + 1, left + 1);
    }

    /// <summary>"Jan 29" (of year 1) or "Jan 29 2" (of year 2). False if there is no such day.</summary>
    public static bool TryRead(string text, out GameDate date)
    {
        date = default;
        var words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length is < 2 or > 3) return false;
        int month = Array.IndexOf(Months, words[0]), year = 1;
        if (month < 0 || !int.TryParse(words[1], out int day) || day < 1 || day > Lengths[month]) return false;
        if (words.Length == 3 && (!int.TryParse(words[2], out year) || year < 1)) return false;
        date = new GameDate(year, month + 1, day);
        return true;
    }

    /// <summary>"Jan 29", from year 2 on "Jan 29 2": as <see cref="TryRead"/> takes it.</summary>
    public override string ToString() => $"{Months[Month - 1]} {Day}" + (Year > 1 ? " " + Year : "");

    /// <summary>"Mon Jan 29", for the screen.</summary>
    public string Shown => $"{Weekday} {Months[Month - 1]} {Day}";
}
