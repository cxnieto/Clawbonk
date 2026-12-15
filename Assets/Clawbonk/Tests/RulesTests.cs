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
    public void JellyfishCostPoints()
    {
        Assert.Less(Rules.Points(CritterKind.Jelly), 0);
        Assert.Greater(Rules.Points(CritterKind.Gold), Rules.Points(CritterKind.Crab));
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
        int crabs = 0;
        var seen = new System.Collections.Generic.HashSet<CritterKind>();
        for (int i = 0; i < 1000; i++)
        {
            var kind = Rules.Roll(i / 1000f, 45f);
            seen.Add(kind);
            if (kind == CritterKind.Crab) crabs++;
        }
        Assert.AreEqual(4, seen.Count);
        Assert.Greater(crabs, 500);
    }

    [TestCase(0, 0, 0)]
    [TestCase(3, 4, 75)]
    [TestCase(10, 10, 100)]
    public void Accuracy(int hits, int swings, int expected)
    {
        Assert.AreEqual(expected, Rules.Accuracy(hits, swings));
    }
}
