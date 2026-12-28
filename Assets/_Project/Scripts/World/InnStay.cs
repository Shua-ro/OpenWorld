using System;

/// <summary>The rules of "A Place to Stay": its flags, the price of the room, and the bronze he keeps back for it.</summary>
public static class InnStay
{
    /// <summary>He has stepped out of Elda's shop into the evening: the quest step is up and the inn's door is open, for good.</summary>
    public const string Out = "PlaceToStay_Out";
    public const string Found = "PlaceToStay_Found", Asked = "PlaceToStay_Asked", Taken = "PlaceToStay_Taken";
    /// <summary>The room is paid: the stairs are his.</summary>
    public const string Paid = "PlaceToStay_Paid";
    /// <summary>The first morning at the inn. "Rank Unconfirmed" (card 50) begins here: after: PlaceToStay_Bed.</summary>
    public const string Slept = "PlaceToStay_Slept";

    public const int Price = 5;

    /// <summary>Bronze no trade may take: from the boots until the room is paid.</summary>
    public static long Kept => StoryFlags.Has(BootsScene.BootsOn) && !StoryFlags.Has(Taken) && !StoryFlags.Has(Paid) ? Price : 0;
    /// <summary>What he can spend with Elda and Bertram.</summary>
    public static long Spendable => Math.Max(0, Money.Amount - Kept);
}
