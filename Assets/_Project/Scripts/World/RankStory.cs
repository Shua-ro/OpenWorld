/// <summary>The rules of "Rank Unconfirmed" (card 50): its flags and who stands where. Nobody may be in two places.</summary>
public static class RankStory
{
    /// <summary>He has opened the notice; he has accepted; the meeting is over and they ride off.</summary>
    public const string Read = "RankUnconfirmed_Read", Accepted = "RankUnconfirmed_Accepted", Met = "RankUnconfirmed_Met";
    /// <summary>The ride is over; they have arrived, and Bram and Tilly are in the gate.</summary>
    public const string Rode = "RankUnconfirmed_Rode", Arrived = "RankUnconfirmed_Arrived";
    /// <summary>He has been inside the gate; the three have found him there after the fight; they have ridden off, and the quest is over.</summary>
    public const string Entered = "RankUnconfirmed_Entered", Found = "RankUnconfirmed_Found", Done = "RankUnconfirmed_Done";
    /// <summary>The next quest, "As in Earned": Elda has paid her promise (<see cref="ArmourPromiseScene"/>). The guild quest (card 103) must not begin before.</summary>
    public const string Earned = "AsInEarned_Met";
    /// <summary>The zone before the magic gate.</summary>
    public const string GateZone = "AshfordGate";
    /// <summary>The ride counts for Elda's affinity by itself (<see cref="Affinity.ListenedFlag"/>).</summary>
    public const string RideCounts = "Ride";
    /// <summary>He has come back to town from the gate place: Elda is in her shop again, or nobody would sell to him.</summary>
    public const string Left = "RankUnconfirmed_Left";

    /// <summary>Elda is not in her shop: she waits in the yard, then stands at the gate until he is back in town or she has ridden off.</summary>
    public static bool EldaWaits => StoryFlags.Has(Accepted) && !StoryFlags.Has(Left) && !StoryFlags.Has(Done);
    /// <summary>Elda, Bram and Tilly wait in the yard before the Castle Gate.</summary>
    public static bool InYard => StoryFlags.Has(Accepted) && !StoryFlags.Has(Met);
    /// <summary>The old guard of the square is Bram: once he has gone to wait, his place in the square is empty.</summary>
    public static bool GuardGone => StoryFlags.Has(Accepted);
    /// <summary>Elda stands before the gate. Bram and Tilly stand there until <see cref="Arrived"/>, then they are inside.</summary>
    public static bool EldaAtGate => StoryFlags.Has(Met) && !StoryFlags.Has(Left) && !StoryFlags.Has(Done);

    /// <summary>He wears a body armour now, not only a cap or trousers: Elda says other things on the ride and at the gate.</summary>
    public static bool WearsArmour
    {
        get
        {
            var worn = UnityEngine.Object.FindAnyObjectByType<EquipmentManager>(UnityEngine.FindObjectsInactive.Include); // its window is mostly closed
            return worn != null && worn.GetEquipped(EquipSlot.Chest) != null;
        }
    }
}
