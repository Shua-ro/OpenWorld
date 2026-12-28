using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>For trying things out in Play: puts any item, or a random one, in the bag, and lets enemies' loot fall. Not in the real game.</summary>
public class GiveItemWindow : EditorWindow
{
    int picked;
    Rarity rarity = Rarity.Rare;
    bool chooseLines;
    Element element;
    readonly bool[] on = new bool[LootRules.Lines.Length];
    readonly LineStrength[] strength = new LineStrength[LootRules.Lines.Length];
    string given = "";
    int enemy;

    [MenuItem("Tools/OpenWorld/Give Item (in Play)")]
    static void Open() => GetWindow<GiveItemWindow>("Give Item");

    void OnGUI()
    {
        if (!Application.isPlaying || HotbarManager.Instance == null || Zones.Current == null || Zones.Travelling)
        {
            EditorGUILayout.HelpBox("Press Play and start or load a game first.", MessageType.Info);
            return;
        }

        string[] names = ItemLookup.All.Select(p => p.item.itemName).ToArray();
        picked = EditorGUILayout.Popup("Item", Mathf.Min(picked, names.Length - 1), names);
        Item from = ItemLookup.FindItem(names[picked]);
        if (from != null && from.IsGear)
        {
            if (from.equipSlot == EquipSlot.Weapon && from.Rarity != Rarity.Unique) element = (Element)EditorGUILayout.EnumPopup("Element", element);
            chooseLines = EditorGUILayout.Toggle("Choose the lines", chooseLines);
            if (!chooseLines) rarity = (Rarity)EditorGUILayout.EnumPopup("Rarity", rarity == Rarity.Unique ? Rarity.Rare : rarity);
            else
                for (int i = 0; i < on.Length; i++)
                {
                    if (!CanRoll(from, i)) continue;
                    EditorGUILayout.BeginHorizontal();
                    on[i] = EditorGUILayout.ToggleLeft(LootRules.Lines[i].kind.ToString(), on[i], GUILayout.Width(120));
                    strength[i] = (LineStrength)EditorGUILayout.EnumPopup(strength[i]);
                    EditorGUILayout.EndHorizontal();
                }
        }

        var enemies = AssetDatabase.FindAssets("t:EnemyData").Select(g => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))).Where(e => !e.dropsNothing).ToArray();
        EnemyData data = enemies[enemy = Mathf.Min(enemy, enemies.Length - 1)];

        EditorGUILayout.Space();
        if (GUILayout.Button("Give")) Give(WithElement(chooseLines && from.IsGear ? Chosen(from) : Gear.Roll(from, rarity)));
        if (GUILayout.Button("Give random gear (the chances of the enemy below)"))
        {
            var gear = names.Select(ItemLookup.FindItem).Where(i => i != null && i.IsGear && i.Rarity != Rarity.Unique && i.icon != null).ToList();
            if (gear.Count > 0) Give(Gear.Roll(Gear.RollElement(gear[Random.Range(0, gear.Count)]), data.loot.rarity));
        }
        EditorGUILayout.LabelField(given, EditorStyles.wordWrappedLabel);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Let it fall here, with the real chances", EditorStyles.boldLabel);
        enemy = EditorGUILayout.Popup("Enemy", enemy, enemies.Select(e => e.name).ToArray());
        Vector2 apart = data.isBoss ? ItemDropper.Wide : ItemDropper.Close;
        if (GUILayout.Button("Its loot")) Fall(Loot.Roll(data.loot, Zones.Current, boss: data.isBoss), apart);
        if (data.loot.HasUnique && GUILayout.Button("Its loot with the Unique")) Fall(Loot.Roll(data.loot, Zones.Current, uniqueNow: true, boss: data.isBoss), apart);
        if (GUILayout.Button("A Rare sword")) Fall(new List<Loot.Found> { new Loot.Found { item = Gear.Roll(ItemLookup.FindItem("Sword Level 3"), Rarity.Rare), count = 1 } }, ItemDropper.Close);
        if (GUILayout.Button("Check the chances (writes to the Console)")) Simulate();
    }

    // Takes some seconds.
    static void Simulate() => Debug.Log("[Loot] Simulation\n" + LootSimulation.Report(20000, 2000));

    void Fall(List<Loot.Found> loot, Vector2 apart)
    {
        given = loot.Count == 0 ? "Nothing this time." : string.Join(", ", loot.Select(l => l.item.Label + (l.count > 1 ? " x" + l.count : "")));
        ItemDropper.Scatter(loot, (Vector2)Player.Instance.transform.position + Vector2.up * 2f, apart);
    }

    static bool CanRoll(Item item, int line) => LootRules.LinesFor(item.equipSlot).Contains(LootRules.Lines[line].kind);

    Item WithElement(Item item) => item.equipSlot == EquipSlot.Weapon && item.Rarity != Rarity.Unique ? item.WithElement(element) : item;

    Item Chosen(Item from)
    {
        var lines = new List<ItemLine>();
        for (int i = 0; i < on.Length; i++)
            if (on[i] && CanRoll(from, i)) lines.Add(Gear.RollLine(LootRules.Lines[i].kind, strength[i]));
        return lines.Count == 0 ? Gear.Roll(from, Rarity.Common)
             : lines.Count < LootRules.RareLines ? from.With(Rarity.Magic, "", lines)
             : from.With(Rarity.Rare, Gear.RareName(from.equipSlot), lines);
    }

    void Give(Item item)
    {
        bool fits = HotbarManager.Instance.AddItem(item);
        given = !fits ? "The bag is full." : $"{item.Label}: {item.Rarity}, {item.Element}, {string.Join(", ", item.Lines.Select(Gear.Words))}";
    }
}
