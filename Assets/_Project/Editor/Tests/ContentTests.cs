using System.Linq;
using NUnit.Framework;

public class ContentTests
{
    /// <summary>The same as Tools > OpenWorld > Check Content.</summary>
    [Test]
    public void CheckContentFindsNothing() => Assert.IsEmpty(string.Join("\n", ContentCheck.Find().Select(p => p.words)));
}
