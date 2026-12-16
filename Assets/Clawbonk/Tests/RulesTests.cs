using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class RulesTests
{
    [TestCase(0, 1)]
    [TestCase(4, 1)]
    [TestCase(5, 2)]
    [TestCase(14, 3)]
    [TestCase(40, 4)]
    public void MultiplierGrowsEveryFiveHitsUpToFour(int streak, int expected)
    {
        Assert.AreEqual(expected, Rules.Multiplier(streak));
    }

    [Test]
    public void RoundGetsFasterOverTime()
    {
        Assert.Greater(Rules.SpawnInterval(0f), Rules.SpawnInterval(30f));
        Assert.Greater(Rules.SpawnInterval(30f), Rules.SpawnInterval(60f));
        Assert.Greater(Rules.UpTime(0f), Rules.UpTime(60f));
        Assert.LessOrEqual(Rules.MaxActive(0f), Rules.MaxActive(60f));
    }

    [Test]
    public void CrittersStayUpLongEnoughToReact()
    {
        Assert.GreaterOrEqual(Rules.UpTime(Rules.RoundLength * 2f), 0.6f);
    }

    [Test]
    public void OnlyJellyfishDrainBatteries()
    {
        foreach (CritterKind kind in System.Enum.GetValues(typeof(CritterKind)))
        {
            Assert.AreEqual(kind == CritterKind.Jelly, Rules.DrainsBattery(kind));
            Assert.AreEqual(kind != CritterKind.Jelly, Rules.Points(kind) > 0);
        }
    }

    [Test]
    public void WarmUpGoesEasyOnJellyfish()
    {
        Assert.Less(Rules.JellyChance(5f), 0.05f);
        Assert.Greater(Rules.JellyChance(Rules.WarmUp), Rules.JellyChance(Rules.WarmUp - 1f));
        Assert.LessOrEqual(Rules.JellyChance(200f), 0.2f);
    }

    [Test]
    public void HermitNeedsTwoHits()
    {
        Assert.AreEqual(2, Rules.HitsNeeded(CritterKind.Hermit));
        Assert.AreEqual(1, Rules.HitsNeeded(CritterKind.Crab));
    }

    [Test]
    public void RollCoversEveryKindAndMostlyCrabs()
    {
        var rolls = Enumerable.Range(0, 1000).Select(i => Rules.Roll(i / 1000f, 45f)).ToList();
        Assert.AreEqual(4, new HashSet<CritterKind>(rolls).Count);
        Assert.Greater(rolls.Count(k => k == CritterKind.Crab), 500);
    }

    [TestCase(0, 0, 0)]
    [TestCase(3, 4, 75)]
    [TestCase(10, 10, 100)]
    public void Accuracy(int hits, int swings, int expected)
    {
        Assert.AreEqual(expected, Rules.Accuracy(hits, swings));
    }
}
