using UnityEngine;

/// <summary>
/// Every active skill. A skill is an item, a tome: put it in the hotbar and press its number (SkillCaster does the rest).
/// New skill: add a row here, a picture Art/Items/Tomes/(item).png, its move in SkillCaster.Press, then Tools > OpenWorld > Build Skill Tomes.
/// </summary>
public static class SkillTomes
{
    public class Skill
    {
        public string item;   // the item's name: in save files, never rename
        public string label;
        public string words;  // for the tooltip, one row per line
        public float cooldown;
        public Color32 color;
    }

    // Damage is in normal sword swings, see SkillCaster.
    public static readonly Skill ChargedSlash = new Skill
    {
        item = "TomeChargedSlash", label = "Charged Slash", cooldown = 6f, color = new Color32(250, 196, 84, 255),
        words = "Hold to charge, let go to cut.\nFully charged: 4x a normal swing",
    };
    public static readonly Skill CrescentWave = new Skill
    {
        item = "TomeCrescentWave", label = "Crescent Wave", cooldown = 5f, color = new Color32(104, 214, 240, 255),
        words = "A flying cut that goes through\nenemies: 1.8x a normal swing",
    };
    public static readonly Skill Whirlwind = new Skill
    {
        item = "TomeWhirlwind", label = "Whirlwind", cooldown = 8f, color = new Color32(140, 220, 130, 255),
        words = "Spin while walking. Hits all around\n4 times, 0.8x a normal swing each",
    };

    public static readonly Skill[] All = { ChargedSlash, CrescentWave, Whirlwind };

    public static Skill Of(Item item) => item == null || !item.isTome ? null : System.Array.Find(All, s => s.item == item.itemName);
}
