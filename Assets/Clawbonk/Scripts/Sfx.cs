using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source;
    static AudioClip bonk, squish, swish, sand, zap, gold, shell, pop, tick, beep, go, whistle, click;
    static float volume = 1f;

    public static float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("Clawbonk.Volume", volume);
        }
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        volume = PlayerPrefs.GetFloat("Clawbonk.Volume", 0.8f);
        AudioListener.volume = volume;
        var rng = new System.Random(7);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        bonk = Make(0.22f, (t, k) => (Tone(t, Mathf.Lerp(420f, 180f, k)) * 0.8f + Tone(t, 1240f) * Mathf.Exp(-k * 30f) * 0.5f + Noise() * Mathf.Exp(-k * 40f) * 0.4f) * Mathf.Exp(-k * 7f) * 0.5f);
        squish = Make(0.25f, (t, k) => (Tone(t, Mathf.Lerp(600f, 250f, k) + 40f * Tone(t, 31f)) * 0.5f + Noise() * 0.15f) * Mathf.Exp(-k * 6f) * 0.35f);
        swish = Make(0.12f, (t, k) => Noise() * Mathf.Sin(k * Mathf.PI) * 0.12f);
        sand = Make(0.25f, (t, k) => Noise() * Mathf.Exp(-k * 9f) * 0.3f);
        zap = Make(0.4f, (t, k) => Mathf.Sign(Tone(t, Mathf.Lerp(900f, 140f, k) + 60f * Tone(t, 47f))) * (1f - k) * 0.15f);
        gold = Make(0.7f, (t, k) =>
        {
            float f = k < 0.15f ? 1046.5f : k < 0.3f ? 1318.5f : 1568f;
            return (Tone(t, f) + 0.35f * Tone(t, f * 2f)) * Mathf.Exp(-k * 3.5f) * 0.2f;
        });
        shell = Make(0.3f, (t, k) => (Tone(t, 1900f) + Tone(t, 2730f) * 0.6f + Tone(t, 3610f) * 0.3f) * Mathf.Exp(-k * 12f) * 0.18f);
        pop = Make(0.08f, (t, k) => Tone(t, Mathf.Lerp(300f, 700f, k)) * (1f - k) * 0.12f);
        tick = Make(0.06f, (t, k) => Tone(t, 1600f) * (1f - k) * 0.15f);
        beep = Make(0.2f, (t, k) => Tone(t, 587.3f) * (1f - k) * 0.25f);
        go = Make(0.5f, (t, k) => (Tone(t, 1174.7f) + 0.4f * Tone(t, 880f)) * (1f - k) * 0.22f);
        whistle = Make(0.9f, (t, k) => Tone(t, 2300f + 120f * Tone(t, 28f)) * Mathf.Min(1f, k * 20f) * (1f - k) * 0.18f);
        click = Make(0.05f, (t, k) => Tone(t, 1400f) * (1f - k) * 0.15f);
    }

    static AudioClip Make(float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n);
        var clip = AudioClip.Create("sfx", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float jitter = 0f, float pitch = 1f)
    {
        Ensure();
        source.pitch = pitch + Random.Range(-jitter, jitter);
        source.PlayOneShot(clip);
    }

    public static void Init() => Ensure();
    public static void Bonk(int combo) { Ensure(); Play(bonk, 0.03f, 1f + Mathf.Min(combo, 4) * 0.06f); Play(squish, 0.08f); }
    public static void Swish() { Ensure(); Play(swish, 0.1f); }
    public static void Sand() { Ensure(); Play(sand, 0.1f); }
    public static void Zap() { Ensure(); Play(zap); }
    public static void Gold() { Ensure(); Play(gold); }
    public static void Shell() { Ensure(); Play(shell, 0.05f); }
    public static void Pop() { Ensure(); Play(pop, 0.15f); }
    public static void Tick() { Ensure(); Play(tick); }
    public static void Beep() { Ensure(); Play(beep); }
    public static void Go() { Ensure(); Play(go); }
    public static void Whistle() { Ensure(); Play(whistle); }
    public static void Click() { Ensure(); Play(click); }
}
