using System.Collections.Generic;
using NUnit.Framework;

/// <summary>The calendar, the clock and the bed, and what waits for a date.</summary>
public class DateTests
{
    GameDate day; float minute;
    [SetUp] public void Keep() { day = DayClock.Today; minute = DayClock.Minute; }
    [TearDown] public void Back() { DayClock.Set(day, minute); StoryFlags.Load(null); }

    [Test]
    public void TheCalendarIsTheRealOne()
    {
        Assert.AreEqual("Thu Jan 4", DayClock.FirstDay.Shown);
        Assert.AreEqual("Mon Jan 29", new GameDate(1, 1, 29).Shown);
        Assert.AreEqual("Thu Mar 1", new GameDate(1, 2, 28).Next().Shown);
        Assert.AreEqual("Jan 1 2", new GameDate(1, 12, 31).Next().ToString());
        for (int i = 0; i < 800; i++)
        {
            Assert.IsTrue(GameDate.TryRead(new GameDate(i).ToString(), out var read));
            Assert.AreEqual(i, read.Index);
        }
        foreach (string wrong in new[] { "Jan 32", "Feb 29", "Jan", "29 Jan", "Jan 0", "Jan 1 0" }) Assert.IsFalse(GameDate.TryRead(wrong, out _), wrong);
    }

    [Test]
    public void SleepGoesToTheNextSixAndEveryDayComesOnce()
    {
        var days = new List<string>();
        void Hear(GameDate d) => days.Add(d.ToString());
        DayClock.DayStarted += Hear;
        try
        {
            DayClock.Set(DayClock.FirstDay, DayClock.Evening);
            DayClock.Sleep();
            Assert.AreEqual(("Jan 5", 6), (DayClock.Today.ToString(), DayClock.Hour));
            DayClock.Sleep(); // from six to six
            Assert.AreEqual(("Jan 6", 6), (DayClock.Today.ToString(), DayClock.Hour));
            DayClock.Pass(20 * 60); // 2 in the night
            DayClock.Sleep();
            Assert.AreEqual(("Jan 7", 6), (DayClock.Today.ToString(), DayClock.Hour));
            CollectionAssert.AreEqual(new[] { "Jan 5", "Jan 6", "Jan 7" }, days);
        }
        finally { DayClock.DayStarted -= Hear; }
    }

    [Test]
    public void ItIsLightByDayAndDarkAtNight()
    {
        foreach (var (hour, dark) in new[] { (0f, 1f), (5f, 1f), (5.5f, 0.5f), (6f, 0f), (12f, 0f), (20f, 0f), (20.5f, 0.5f), (21f, 1f), (23.9f, 1f) })
        {
            DayClock.Set(DayClock.FirstDay, hour * 60f);
            Assert.AreEqual(dark, DayClock.Dark, 0.001f, hour + "");
        }
        Assert.AreEqual("12:00 AM", DateBox.Clock(0));
        Assert.AreEqual("12:30 PM", DateBox.Clock(750));
        Assert.AreEqual("9:40 PM", DateBox.Clock(1300));
    }

    [Test]
    public void AConditionCanWaitForADate()
    {
        var from = Condition.Read("date >= Jan 29");
        var until = Condition.Read("date < Feb 2");
        void On(int month, int d) => DayClock.Set(new GameDate(1, month, d), 0f);
        On(1, 28); Assert.IsFalse(from.Holds); Assert.IsTrue(until.Holds);
        On(1, 29); Assert.IsTrue(from.Holds);
        On(2, 1); Assert.IsTrue(until.Holds);
        On(2, 2); Assert.IsTrue(from.Holds); Assert.IsFalse(until.Holds);
        Assert.AreEqual("date >= Jan 29", from.ToString());
        Assert.IsNull(Condition.Read("date >= Jan 32"));
        Assert.IsNull(Condition.Read("date >= 29"));
    }

    [Test]
    public void ASaveKeepsDateAndTime()
    {
        var game = UnityEngine.JsonUtility.FromJson<SaveData>(UnityEngine.JsonUtility.ToJson(new SaveData { day = 28, minute = 615f }));
        Assert.AreEqual((28, 615f), (game.day, game.minute));
    }
}
