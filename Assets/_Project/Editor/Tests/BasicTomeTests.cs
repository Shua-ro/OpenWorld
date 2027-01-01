using NUnit.Framework;

/// <summary>Basic attack tomes: their elements, what Heavy does to them and how long they wait.</summary>
public class BasicTomeTests
{
    [TestCase("TomeEmberCut", Element.Fire, 1.4f, 0f)]
    [TestCase("TomeBoltStep", Element.Lightning, 2.1f, 4.9f)]
    public void Heavy(string name, Element element, float damage, float wait)
    {
        Item item = ItemLookup.FindItem(name).WithSupports(new[] { "SupportHeavy" });
        Tome tome = Tome.Of(item);
        Assert.IsTrue(tome.basic);
        Assert.AreEqual(element, tome.element);
        Assert.AreEqual(damage, tome.damage * Support.PowerOf(item), 0.001f);
        Assert.AreEqual(wait, tome.WaitSeconds(Support.WaitOf(item)), 0.001f);
        Assert.AreEqual(1.3f, Support.WaitOf(item), 0.001f);
    }

    [Test]
    public void BoltStepWaitsFourSeconds() => Assert.AreEqual(4f, Tome.Of(ItemLookup.FindItem("TomeBoltStep")).WaitSeconds(1f), 0.001f);
}
