using System.Collections.Generic;
using static SkillTree;

/// <summary>
/// What the Swordsman's nodes do, by id. Point at a node in the Editor to see its id. Another class gets a list like this one
/// in its own file, and joins SkillTree.Filled.
/// </summary>
public static class SkillTreeSwordsman
{
    public static readonly Dictionary<string, Gift> Filled = new()
    {
        ["KH"] = S("Swordsman", T("Your path starts here")),

        // Wind
        ["KW0"] = S("Light Feet", T("+8% move speed"), (Mod.MoveSpeed, 0.08f)),
        ["KWN1"] = S("Cutting Dash", T("Dashing cuts enemies", "for 200% damage"), Power.CuttingDash),
        ["KWN2"] = S("Slipstream", T("After a dash, deal", "25% more damage", "for 2 seconds"), Power.Slipstream),
        ["KW1"] = S("Quick Recovery", T("Dash ready 10% faster"), (Mod.DashRecovery, 0.10f)),
        ["KW2"] = S("Fast Hands", T("+5% attack speed"), (Mod.AttackSpeed, 0.05f)),
        ["KW3"] = S("Fast Hands", T("+5% attack speed"), (Mod.AttackSpeed, 0.05f)),
        ["KWK"] = S("Twin Dash", T("Two dashes in a row", "10% less life"), Power.TwinDash),

        // Blade
        ["KB0"] = S("Sharp Edge", T("+8% damage"), (Mod.Damage, 0.08f)),
        ["KBN1"] = S("Third Strike", T("Every third swing", "deals 60% more"), Power.ThirdStrike),
        ["KBN2"] = S("Executioner", T("50% more damage to", "enemies at half life", "or less"), Power.Executioner),
        ["KB1"] = S("Sharp Edge", T("+8% damage"), (Mod.Damage, 0.08f)),
        ["KB2"] = S("Keen Eye", T("+3% crit chance"), (Mod.Crit, 0.03f)),
        ["KB3"] = S("Keen Eye", T("+5% crit chance"), (Mod.Crit, 0.05f)),
        ["KBK"] = S("All In", T("Crits deal 250%", "Other hits 10% less"), Power.AllIn),

        // Stone
        ["KS0"] = S("Tough", T("+15 life"), (Mod.Life, 15f)),
        ["KSN1"] = S("Riposte", T("When hit, hit back", "for 10% of max life"), Power.Riposte),
        ["KSN2"] = S("Second Breath", T("Each kill heals 3%", "of max life"), Power.SecondBreath),
        ["KS1"] = S("Tough", T("+15 life"), (Mod.Life, 15f)),
        ["KS2"] = S("Recovery", T("+1 life per second"), (Mod.Regen, 1f)),
        ["KS3"] = S("Tough", T("+20 life"), (Mod.Life, 20f)),
        ["KSK"] = S("Unbroken", T("Once a minute, a", "killing blow leaves", "you at 30% life", "10% less damage"), Power.Unbroken),

        // Between the arms
        ["KX1"] = S("Flow", T("+3% attack speed", "+4% move speed"), (Mod.AttackSpeed, 0.03f), (Mod.MoveSpeed, 0.04f)),
        ["KX2"] = S("Bloodied Steel", T("+5% damage", "+5 life"), (Mod.Damage, 0.05f), (Mod.Life, 5f)),
    };
}
