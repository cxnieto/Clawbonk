using System.Linq;
using Bonk.Core;
using NUnit.Framework;

public class RoundTests
{
    static Round Run(Plan p, Mallet m = Mallet.Classic, float skill = 0.6f, int seed = 1) => Player.Play(p, m, skill, seed);

    [Test]
    public void EveryNormalRoundEndsWithTheClock([Range(0, 3)] int n)
    {
        for (int toy = 0; toy < Plan.Toys; toy++)
        {
            var r = Run(Plan.Campaign(toy * Plan.Rounds + n));
            Assert.IsTrue(r.over);
            Assert.Greater(r.score, 300);
        }
    }

    [Test]
    public void TheBigOnesCanBeBeaten([Range(0, 5)] int toy)
    {
        int won = Enumerable.Range(0, 20).Count(i => Run(Plan.Campaign(toy * Plan.Rounds + 4), Mallet.Classic, 0.6f, i).Stars > 0);
        Assert.GreaterOrEqual(won, 12);
    }

    [Test]
    public void EndlessAlwaysEnds()
    {
        for (int toy = 0; toy < Plan.Toys; toy++)
        {
            var r = Run(Plan.Endless(toy, 7), Mallet.Classic, 0.95f);
            Assert.IsTrue(r.dead);
            Assert.Greater(r.level, 3);
        }
    }

    [Test]
    public void SlowHandsScoreLess()
    {
        float Mean(float skill) => (float)Enumerable.Range(0, 20).Average(i => Run(Plan.Campaign(12), Mallet.Classic, skill, i).score);
        Assert.Less(Mean(0.1f), Mean(0.9f));
    }

    [Test]
    public void TheDayIsTheSameForEverybody()
    {
        Plan a = Plan.Daily(20261222), b = Plan.Daily(20261222);
        Assert.AreEqual((a.toy, a.trait, a.bad, a.gold), (b.toy, b.trait, b.bad, b.gold));
        Assert.AreEqual(Run(a).score, Run(b).score);
    }

    [Test]
    public void NotesLeaveTimeToGetThere()
    {
        for (int toy = 0; toy < Plan.Toys; toy++)
        {
            var c = Beat.Chart(toy);
            Assert.Greater(c.Length, 40);
            for (int i = 1; i < c.Length; i++) Assert.GreaterOrEqual(c[i].at, c[i - 1].at);
            Assert.Less(c[^1].at, Beat.Length(toy));
        }
    }

    [Test]
    public void ABatteryMoreWithTheSpareCell() => Assert.AreEqual(4, new Round(Plan.Endless(0, 1), Mallet.Cell).batteries);

    [Test]
    public void NothingIsPaidTwice()
    {
        var p = new Profile { tickets = 1000 };
        Assert.IsTrue(p.BuyMallet(1));
        Assert.IsFalse(p.BuyMallet(1));
        Assert.AreEqual(1000 - Shop.Mallets[1], p.tickets);
        Assert.IsFalse(p.BuyPrize(3), "it has not been bonked yet");
        p.bonked[3] = 1;
        Assert.IsTrue(p.BuyPrize(3));
        Assert.IsFalse(p.BuyPrize(3));
    }

    [Test]
    public void APressOnTheBeatIsPerfect()
    {
        var plan = Plan.Rhythm(0);
        var r = new Round(plan, Mallet.Classic) { lag = 0.07f };
        var note = Beat.Chart(0)[0];
        while (r.elapsed < note.at + r.lag) r.Tick(1f / 240f);
        var (x, z) = Round.At(note.hole);
        r.Strike(x, z);
        Assert.AreEqual(1, r.perfect);
    }

    [Test]
    public void AStarOpensTheNextRound()
    {
        var p = new Profile();
        Assert.IsFalse(p.Open(1));
        p.stars[0] = 1;
        Assert.IsTrue(p.Open(1));
        Assert.IsFalse(p.ToyOpen(1));
    }

    [Test]
    public void EveryTrophyCanBeWon()
    {
        var p = new Profile { tickets = 9999, mallets = 255, prizes = (1 << 30) - 1, hits = 5000, bestStreak = 60, flawless = 10, zaps = 25, powers = 40, level = 10, perfect = 100, dailies = 7, earned = 2000 };
        for (int i = 0; i < Plan.Total; i++) p.stars[i] = 3;
        for (int i = 0; i < 6; i++) { p.bosses[i] = 3; p.rhythmStars[i] = 3; }
        for (int i = 0; i < 24; i++) p.bonked[i] = 30;
        Assert.AreEqual(Feats.All.Length, Feats.Check(p).Count);
        Assert.IsEmpty(Feats.Check(p));
    }
}
