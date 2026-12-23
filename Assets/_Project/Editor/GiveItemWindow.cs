using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>For trying things out in Play: puts any item, or a random one, in the hotbar or bag. Not in the real game.</summary>
public class GiveItemWindow : EditorWindow
{
    int picked;
    Rarity rarity = Rarity.Rare;
    bool chooseLines;
    readonly bool[] on = new bool[LootRules.Lines.Length];
    readonly LineStrength[] strength = new LineStrength[LootRules.Lines.Length];
    string given = "";

    [MenuItem("Tools/OpenWorld/Give Item (in Play)")]
    static void Open() => GetWindow<GiveItemWindow>("Give Item");

    void OnGUI()
    {
        var hotbar = HotbarManager.Instance;
        if (!Application.isPlaying || hotbar == null || Zones.Current == null || Zones.Travelling)
        {
            EditorGUILayout.HelpBox("Press Play and start or load a game first.", MessageType.Info);
            return;
        }

        string[] names = hotbar.itemDatabase.Select(e => e.itemName).ToArray();
        picked = EditorGUILayout.Popup("Item", Mathf.Min(picked, names.Length - 1), names);
        Item from = ItemLookup.FindItem(names[picked]);
        if (from != null && from.IsGear)
        {
            chooseLines = EditorGUILayout.Toggle("Choose the lines", chooseLines);
            if (!chooseLines) rarity = (Rarity)EditorGUILayout.EnumPopup("Rarity", rarity == Rarity.Unique ? Rarity.Rare : rarity);
            else
                for (int i = 0; i < on.Length; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    on[i] = EditorGUILayout.ToggleLeft(LootRules.Lines[i].kind.ToString(), on[i], GUILayout.Width(120));
                    strength[i] = (LineStrength)EditorGUILayout.EnumPopup(strength[i]);
                    EditorGUILayout.EndHorizontal();
                }
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Give")) Give(chooseLines && from.IsGear ? Chosen(from) : Gear.Roll(from, rarity));
        if (GUILayout.Button("Give a random sword (Old Gulper's chances)"))
        {
            var gear = names.Select(ItemLookup.FindItem).Where(i => i != null && i.IsGear).ToList();
            if (gear.Count > 0) Give(Gear.Roll(gear[Random.Range(0, gear.Count)], LootRules.Boss));
        }
        EditorGUILayout.LabelField(given, EditorStyles.wordWrappedLabel);
    }

    Item Chosen(Item from)
    {
        var lines = new List<ItemLine>();
        for (int i = 0; i < on.Length; i++)
            if (on[i]) lines.Add(Gear.RollLine(LootRules.Lines[i].kind, strength[i]));
        return lines.Count == 0 ? Gear.Roll(from, Rarity.Common)
             : lines.Count < LootRules.RareLines ? from.With(Rarity.Magic, "", lines)
             : from.With(Rarity.Rare, Gear.RareName(), lines);
    }

    void Give(Item item)
    {
        bool fits = HotbarManager.Instance.AddItem(item);
        given = !fits ? "The hotbar and bag are full." : $"{item.Label}: {item.Rarity}, {string.Join(", ", item.Lines.Select(Gear.Words))}";
    }
}
