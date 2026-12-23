using System.Collections.Generic;
using System.Linq;

namespace Bonk.Core
{

public class HighScores
{
    public const int Size = 7;

    public readonly struct Entry
    {
        public readonly string Name;
        public readonly int Score;

        public Entry(string name, int score)
        {
            Name = name;
            Score = score;
        }
    }

    readonly List<Entry> entries = new();

    public IReadOnlyList<Entry> Entries => entries;
    public int Best => entries.Count > 0 ? entries[0].Score : 0;

    public bool Qualifies(int score) => score > 0 && (entries.Count < Size || score > entries[^1].Score);

    public int Add(string name, int score)
    {
        if (!Qualifies(score)) return -1;
        int at = entries.FindIndex(e => e.Score < score);
        if (at < 0) at = entries.Count;
        entries.Insert(at, new Entry(Clean(name), score));
        if (entries.Count > Size) entries.RemoveAt(Size);
        return at;
    }

    public static string Clean(string name)
    {
        var letters = (name ?? "").ToUpperInvariant().Where(c => c is >= 'A' and <= 'Z').Take(3);
        return string.Concat(letters).PadRight(3, 'A');
    }

    public string Save() => string.Join(";", entries.Select(e => $"{e.Name}:{e.Score}"));

    public static HighScores Load(string text)
    {
        var table = new HighScores();
        foreach (string part in (text ?? "").Split(';'))
        {
            string[] pair = part.Split(':');
            if (pair.Length == 2 && int.TryParse(pair[1], out int score)) table.Add(pair[0], score);
        }
        return table;
    }
}
}
