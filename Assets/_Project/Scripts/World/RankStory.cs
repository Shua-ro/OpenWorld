/// <summary>The rules of "Rank Unconfirmed" (card 50): its flags and who stands where. Nobody may be in two places.</summary>
public static class RankStory
{
    /// <summary>He has opened the notice; he has accepted; the meeting is over and they are at the gate.</summary>
    public const string Read = "RankUnconfirmed_Read", Accepted = "RankUnconfirmed_Accepted", Met = "RankUnconfirmed_Met";
    /// <summary>He has come back to town from the gate place: Elda is in her shop again, or nobody would sell to him.</summary>
    public const string Left = "RankUnconfirmed_Left";

    /// <summary>Elda is not in her shop: she waits in the yard, then stands at the gate.</summary>
    public static bool EldaWaits => StoryFlags.Has(Accepted) && !StoryFlags.Has(Left);
    /// <summary>Elda, Bram and Tilly wait in the yard before the Castle Gate.</summary>
    public static bool InYard => StoryFlags.Has(Accepted) && !StoryFlags.Has(Met);
    /// <summary>The old guard of the square is Bram: once he has gone to wait, his place in the square is empty.</summary>
    public static bool GuardGone => StoryFlags.Has(Accepted);
    /// <summary>Elda stands before the gate. Bram and Tilly stay there for good.</summary>
    public static bool EldaAtGate => StoryFlags.Has(Met) && !StoryFlags.Has(Left);
}
