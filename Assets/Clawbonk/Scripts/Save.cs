using Bonk.Core;
using UnityEngine;

public static class Save
{
    const string Key = "Clawbonk.Profile";
    static Profile me;

    public static Profile Me => me ??= PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key)) : new Profile();

    /// The names on the label are the ones of version 2, and they stay.
    public static HighScores Table => HighScores.Load(PlayerPrefs.GetString("Clawbonk.Scores", ""));
    public static void Sign(HighScores t) { PlayerPrefs.SetString("Clawbonk.Scores", t.Save()); PlayerPrefs.Save(); }
    public static string Name { get => PlayerPrefs.GetString("Clawbonk.Name", "AAA"); set => PlayerPrefs.SetString("Clawbonk.Name", value); }

    public static float Music { get => PlayerPrefs.GetFloat("Clawbonk.Music", 0.6f); set => PlayerPrefs.SetFloat("Clawbonk.Music", value); }
    public static float Sound { get => PlayerPrefs.GetFloat("Clawbonk.Volume", 0.8f); set => PlayerPrefs.SetFloat("Clawbonk.Volume", value); }
    public static bool Shake { get => PlayerPrefs.GetInt("Clawbonk.Shake", 1) == 1; set => PlayerPrefs.SetInt("Clawbonk.Shake", value ? 1 : 0); }
    public static bool Flash { get => PlayerPrefs.GetInt("Clawbonk.Flash", 1) == 1; set => PlayerPrefs.SetInt("Clawbonk.Flash", value ? 1 : 0); }

    public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Me)); PlayerPrefs.Save(); }
    public static void Clear() { me = new Profile(); PlayerPrefs.DeleteKey("Clawbonk.Scores"); Write(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => me = null;
}
