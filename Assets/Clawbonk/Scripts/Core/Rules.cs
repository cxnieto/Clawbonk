using UnityEngine;

public enum CritterKind { Crab, Gold, Hermit, Jelly }

public static class Rules
{
    public const float RoundLength = 60f, GoldBonusTime = 2f;

    static float Progress(float elapsed) => Mathf.Clamp01(elapsed / RoundLength);

    public static int Multiplier(int streak) => Mathf.Clamp(1 + streak / 5, 1, 4);

    public static float SpawnInterval(float elapsed) => Mathf.Lerp(0.95f, 0.36f, Progress(elapsed));

    public static float UpTime(float elapsed) => Mathf.Lerp(1.4f, 0.62f, Progress(elapsed));

    public static int MaxActive(float elapsed) => elapsed < 15f ? 2 : elapsed < 35f ? 3 : 4;

    public static int Points(CritterKind kind) => kind switch
    {
        CritterKind.Crab => 10,
        CritterKind.Gold => 30,
        CritterKind.Hermit => 25,
        _ => -15
    };

    public static int HitsNeeded(CritterKind kind) => kind == CritterKind.Hermit ? 2 : 1;

    public static CritterKind Roll(float r, float elapsed)
    {
        float p = Progress(elapsed);
        float gold = 0.06f, hermit = Mathf.Lerp(0.05f, 0.16f, p), jelly = Mathf.Lerp(0.06f, 0.2f, p);
        if (r < gold) return CritterKind.Gold;
        if (r < gold + hermit) return CritterKind.Hermit;
        if (r < gold + hermit + jelly) return CritterKind.Jelly;
        return CritterKind.Crab;
    }

    public static int Accuracy(int hits, int swings) => swings <= 0 ? 0 : Mathf.RoundToInt(100f * hits / swings);

    public static string Rank(int score) => score >= 900 ? "Crab Legend" : score >= 600 ? "Beach Boss" : score >= 350 ? "Shell Shocker" : score >= 150 ? "Tide Rookie" : "Sandy Beginner";
}
