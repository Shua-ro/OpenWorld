using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Elemental resistance (card 84): the hero's and the enemies'.</summary>
public class ResistTests
{
    static float Left(GearBonus gear, Element hit) => 100f * PlayerStats.LeftOfHit(gear, hit);

    [Test]
    public void ArmourAndResistanceEachStopTheirOwn()
    {
        var gear = new GearBonus { fireResist = 0.36f, armour = 0.09f };
        Assert.AreEqual(64f, Left(gear, Element.Fire), 0.01f);
        Assert.AreEqual(91f, Left(gear, Element.Physical), 0.01f);
        Assert.AreEqual(25f, Left(new GearBonus { fireResist = 2f }, Element.Fire), 0.01f);
        var less = new GearBonus { lessDamage = 0.03f };
        Assert.AreEqual(97f, Left(less, Element.Fire), 0.01f);
        Assert.AreEqual(97f, Left(less, Element.Physical), 0.01f);
    }

    static Enemy Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemy/{name}.prefab").GetComponent<Enemy>();

    [Test]
    public void RedSlimesOfEverySizeAreFire([Values("slime_red", "slime_farm_red", "slime_large_red")] string name)
    {
        var slime = Prefab(name);
        Assert.AreEqual(Element.Fire, slime.TouchElement);
        Assert.AreEqual(0.6f, slime.Takes(Element.Fire), 0.001f);
        Assert.AreEqual(1.25f, slime.Takes(Element.Ice), 0.001f);
        Assert.AreEqual(1f, slime.Takes(Element.Wind));
        Assert.AreEqual(1f, slime.Takes(Element.Physical));
    }

    [Test]
    public void GreenAndBlueSlimes()
    {
        foreach (string name in new[] { "slime_green", "slime_farm_green", "slime_large_green" })
        {
            Assert.AreEqual(Element.Physical, Prefab(name).TouchElement, name);
            Assert.AreEqual(1.25f, Prefab(name).Takes(Element.Fire), 0.001f, name);
        }
        foreach (string name in new[] { "slime", "slime_farm", "slime_large" })
            Assert.AreEqual(0.6f, Prefab(name).Takes(Element.Ice), 0.001f, name);
    }

    [Test]
    public void OnlyArmourAndRingRollFireResistance()
    {
        var resists = new[] { LineKind.FireResist, LineKind.IceResist, LineKind.WindResist, LineKind.LightningResist };
        Assert.IsEmpty(LootRules.LinesFor(EquipSlot.Weapon).Intersect(resists));
        foreach (var slot in new[] { EquipSlot.Chest, EquipSlot.Ring })
            CollectionAssert.AreEqual(new[] { LineKind.FireResist }, LootRules.LinesFor(slot).Intersect(resists));
    }
}
