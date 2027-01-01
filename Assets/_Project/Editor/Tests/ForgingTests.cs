using System.Collections.Generic;
using NUnit.Framework;
using Random = UnityEngine.Random;

/// <summary>The smith puts an element on a sword for money (card 92): the price, what stays, and that a refusal spends nothing.</summary>
public class ForgingTests
{
    Random.State before;
    long money;

    [SetUp]
    public void Start() { before = Random.state; Random.InitState(1); ItemLookup.Reload(); money = Money.Amount; }

    [TearDown]
    public void PutBack() { Random.state = before; Money.Set(money); }

    static Item Sword(string name, Rarity rarity = Rarity.Common) => Gear.Roll(ItemLookup.FindItem(name), rarity);

    [TestCase("Sword Level 1", 100)]
    [TestCase("Sword Level 2", 250)]
    [TestCase("Sword Level 3", 600)]
    public void AForgeTakesExactlyItsPriceAndKeepsTheRest(string name, int price)
    {
        Item sword = Sword(name, Rarity.Rare), put = null;
        Money.Set(1000);
        Item made = Forging.Forge(sword, Element.Fire, item => put = item);
        Assert.AreSame(made, put);
        Assert.AreEqual(1000 - price, Money.Amount);
        Assert.AreEqual(Element.Fire, made.Element);
        Assert.AreEqual(sword.Rarity, made.Rarity);
        Assert.AreEqual(sword.Label, made.Label);
        CollectionAssert.AreEqual(sword.Lines, made.Lines);
        var read = ItemLookup.Make(made.itemName, new SaveData.Roll { rarity = (int)made.Rarity, title = made.Title, lines = new List<ItemLine>(made.Lines), element = (int)made.Element });
        Assert.AreEqual(Element.Fire, read.Element);
    }

    [Test]
    public void EachRefusalSpendsNothing()
    {
        void Refused(Item item, Element to, long has)
        {
            Money.Set(has);
            Assert.IsNull(Forging.Forge(item, to, _ => Assert.Fail("nothing may be put anywhere")));
            Assert.AreEqual(has, Money.Amount);
        }
        Refused(null, Element.Fire, 1000);
        Refused(ItemLookup.FindItem("WornLeatherCap"), Element.Fire, 1000);
        Refused(ItemLookup.FindItem("GulpersTooth"), Element.Fire, 1000);
        Refused(Sword("Sword Level 1").WithElement(Element.Ice), Element.Ice, 1000);
        Refused(Sword("Sword Level 1"), Element.Physical, 1000);
        Refused(Sword("Sword Level 3"), Element.Fire, 599);
    }

    [Test]
    public void AFireLineCountsOnlyOnAFireSword()
    {
        var lines = new[] { Gear.RollLine(LineKind.Fire, LineStrength.Good) };
        Item plain = ItemLookup.FindItem("Sword Level 2").With(Rarity.Magic, "", lines);
        GearBonus before = GearBonus.Of(new[] { plain }), after = GearBonus.Of(new[] { plain.WithElement(Element.Fire) });
        Assert.AreEqual(0f, before.Matching(before.element));
        Assert.Greater(after.Matching(after.element), 0f);
    }
}
