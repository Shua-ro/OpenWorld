using System;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// His money: ONE number, the total in bronze, so change is given by itself. 100 bronze = 1 silver, 100 silver = 1 gold: the coins are only
/// how it is shown, see <see cref="Coins"/>. It comes only from selling: enemies drop none. In the save file.
/// </summary>
public static class Money
{
    public const int Silver = 100, Gold = 100 * Silver;

    /// <summary>All he has, in bronze.</summary>
    public static long Amount { get; private set; }
    public static event Action Changed;

    public static void Add(long bronze) => Set(Amount + bronze);

    public static void Set(long bronze)
    {
        Amount = Math.Max(0, bronze);
        Changed?.Invoke();
    }

    /// <summary>A total in bronze as coins: 10120 = 1 gold, 1 silver, 20 bronze.</summary>
    public static (long gold, int silver, int bronze) Split(long total) => (total / Gold, (int)(total % Gold / Silver), (int)(total % Silver));

    /// <summary>
    /// For any TMP text, the only way money is shown: every coin that isn't zero, largest first, the number and then its picture.
    /// 120 = "1 (silver) 20 (bronze)", 0 = "0 (bronze)". The pictures are Resources/Sprite Assets/Coins, made by Build Trade Window.
    /// </summary>
    /// <param name="between">Put between two coins: a small gap, or a line break where it is narrow.</param>
    public static string Coins(long total, string between = "<space=3>")
    {
        var (gold, silver, bronze) = Split(Math.Max(0, total));
        var text = new StringBuilder();
        void Coin(long count, string name)
        {
            if (count == 0) return;
            if (text.Length > 0) text.Append(between);
            text.Append(Short(count)).Append("<space=1><sprite=\"Coins\" name=\"").Append(name).Append("\">");
        }
        Coin(gold, "Gold");
        Coin(silver, "Silver");
        Coin(bronze, "Bronze");
        if (text.Length == 0) return "0<space=1><sprite=\"Coins\" name=\"Bronze\">";
        return text.ToString();
    }

    // "1,240", and from a million on "3.2M". Rounded down, so it never shows more than he has.
    static string Short(long count) => count < 1000000
        ? count.ToString("N0", CultureInfo.InvariantCulture)
        : (count / 100000 / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "M";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Amount = 0; Changed = null; }
}
