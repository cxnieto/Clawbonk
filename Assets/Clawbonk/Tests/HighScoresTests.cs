using System.Linq;
using Bonk.Core;
using NUnit.Framework;

public class HighScoresTests
{
    static HighScores Full()
    {
        var table = new HighScores();
        for (int i = 1; i <= HighScores.Size; i++) table.Add("AAA", i * 100);
        return table;
    }

    [Test]
    public void KeepsScoresFromBestToWorst()
    {
        CollectionAssert.AreEqual(new[] { 700, 600, 500, 400, 300, 200, 100 }, Full().Entries.Select(e => e.Score));
    }

    [Test]
    public void FullTableDropsTheLowestScore()
    {
        var table = Full();
        Assert.AreEqual(3, table.Add("NEW", 450));
        Assert.AreEqual(HighScores.Size, table.Entries.Count);
        Assert.AreEqual(200, table.Entries[^1].Score);
    }

    [Test]
    public void LowAndZeroScoresDoNotQualify()
    {
        Assert.IsFalse(new HighScores().Qualifies(0));
        Assert.IsFalse(Full().Qualifies(100));
        Assert.AreEqual(-1, Full().Add("LOW", 50));
    }

    [Test]
    public void TiesGoBelowTheOlderScore()
    {
        Assert.AreEqual(1, Full().Add("TIE", 700));
    }

    [TestCase("cxn", "CXN")]
    [TestCase("a", "AAA")]
    [TestCase("x:1;y", "XYA")]
    [TestCase(null, "AAA")]
    public void NamesAreThreeCapitalLetters(string raw, string expected)
    {
        Assert.AreEqual(expected, HighScores.Clean(raw));
    }

    [Test]
    public void SurvivesSavingAndBrokenData()
    {
        var table = Full();
        Assert.AreEqual(table.Save(), HighScores.Load(table.Save()).Save());
        Assert.AreEqual(1, HighScores.Load("CXN:640;oops;BAD:x;").Entries.Count);
        Assert.AreEqual(0, HighScores.Load(null).Best);
    }
}
