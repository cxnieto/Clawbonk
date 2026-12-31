using Bonk.Core;
using UnityEngine;

public static class Save
{
    const string Key = "Clawbonk.Profile";
    static Profile me;

    public static Profile Me => me ??= Read();

    /// A profile that cannot be read starts again instead of leaving the toy switched off.
    static Profile Read()
    {
        try
        {
            var p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key));
            var n = new Profile();
            if (p != null && p.stars?.Length == n.stars.Length && p.best?.Length == n.best.Length && p.endless?.Length == n.endless.Length && p.rhythm?.Length == n.rhythm.Length
                && p.rhythmStars?.Length == n.rhythmStars.Length && p.bonked?.Length == n.bonked.Length && p.bosses?.Length == n.bosses.Length && p.feats != null) return p;
        }
        catch (System.ArgumentException e) { Debug.LogWarning("Could not read the profile: " + e.Message); }
        return new Profile();
    }

    /// The names on the label are the ones of version 2, and they stay.
    public static HighScores Table => HighScores.Load(PlayerPrefs.GetString("Clawbonk.Scores", ""));
    public static void Sign(HighScores t) { PlayerPrefs.SetString("Clawbonk.Scores", t.Save()); PlayerPrefs.Save(); }
    public static string Name { get => PlayerPrefs.GetString("Clawbonk.Name", "AAA"); set => PlayerPrefs.SetString("Clawbonk.Name", value); }

    public static float Music { get => PlayerPrefs.GetFloat("Clawbonk.Music", 0.6f); set => PlayerPrefs.SetFloat("Clawbonk.Music", value); }
    public static float Sound { get => PlayerPrefs.GetFloat("Clawbonk.Volume", 0.8f); set => PlayerPrefs.SetFloat("Clawbonk.Volume", value); }
    public static bool Shake { get => PlayerPrefs.GetInt("Clawbonk.Shake", 1) == 1; set => PlayerPrefs.SetInt("Clawbonk.Shake", value ? 1 : 0); }
    public static bool Vibration { get => PlayerPrefs.GetInt("Clawbonk.Vibration", 1) == 1; set => PlayerPrefs.SetInt("Clawbonk.Vibration", value ? 1 : 0); }
    /// Follows the screen, or runs at 144 at most.
    public static bool Sync { get => PlayerPrefs.GetInt("Clawbonk.Sync", 1) == 1; set { PlayerPrefs.SetInt("Clawbonk.Sync", value ? 1 : 0); Pace(); } }
    public static void Pace() { QualitySettings.vSyncCount = Sync ? 1 : 0; Application.targetFrameRate = 144; }
    public static bool Flash { get => PlayerPrefs.GetInt("Clawbonk.Flash", 1) == 1; set => PlayerPrefs.SetInt("Clawbonk.Flash", value ? 1 : 0); }

    public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Me)); PlayerPrefs.Save(); }
    public static void Clear() { me = new Profile(); PlayerPrefs.DeleteKey("Clawbonk.Scores"); Write(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => me = null;
}
