using System.Linq;
using UnityEngine;

/// <summary>
/// Pays a quest when it is finished: EXP, money and mana stones as its <see cref="QuestData"/> says, then <see cref="QuestBanner"/> shows it.
/// Once and only once: a story flag says it was paid. Loading a game raises no <see cref="Quests.Finished"/>, so nothing shows again.
/// </summary>
public static class QuestRewards
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        Quests.Finished += Pay;
        QuestBanner.Make();
    }

    public static string PaidFlag(QuestData quest) => "QuestPaid_" + quest.id;

    public static void Pay(QuestData quest)
    {
        if (StoryFlags.Has(PaidFlag(quest))) return;
        StoryFlags.Set(PaidFlag(quest));
        if (quest.money > 0) Money.Add(quest.money);
        var hero = Player.Instance;
        if (hero != null)
        {
            if (quest.exp > 0) hero.Experience.AddExperience(quest.exp);
            var stone = quest.stones > 0 ? Stone(quest) : null;
            // A full bag: they lie at his feet.
            if (stone != null && !HotbarManager.Instance.AddItem(stone, quest.stones)) ItemDropper.Spawn(stone, hero.transform.position, quest.stones);
        }
        QuestBanner.Show(quest);
    }

    public static Item Stone(QuestData quest) => ItemLookup.FindItem(ManaStones.NameOf(quest.stone));

    /// <summary>Who likes him more for it, and by how much. The points themselves are in the Affinity assets, on a story flag.</summary>
    public static (AffinityData person, int points) Affinity(QuestData quest)
    {
        var flags = !string.IsNullOrEmpty(quest.affinityFlag) ? new[] { quest.affinityFlag } : quest.steps[^1].goals.Select(g => g.flag).ToArray();
        foreach (var one in global::Affinity.All)
        {
            int points = one.rewards.Where(r => flags.Contains(r.flag)).Sum(r => r.points);
            if (points > 0) return (one, points);
        }
        return (null, 0);
    }
}
