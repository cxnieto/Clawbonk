using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source, music;
    static AudioClip bonk, squish, swish, tap, zap, gold, shell, pop, tick, beep, go, whistle, click, powerDown;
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
        music = holder.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.volume = 0.55f;
        music.clip = MusicBox();
        volume = PlayerPrefs.GetFloat("Clawbonk.Volume", 0.8f);
        AudioListener.volume = volume;
        var rng = new System.Random(7);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        bonk = Make(0.22f, (t, k) => (Tone(t, Mathf.Lerp(420f, 180f, k)) * 0.8f + Tone(t, 1240f) * Mathf.Exp(-k * 30f) * 0.5f + Noise() * Mathf.Exp(-k * 40f) * 0.4f) * Mathf.Exp(-k * 7f) * 0.5f);
        squish = Make(0.26f, (t, k) => Mathf.Sin(t * Mathf.PI * 2f * (k < 0.4f ? Mathf.Lerp(820f, 1150f, k * 2.5f) : Mathf.Lerp(1150f, 700f, (k - 0.4f) * 1.7f)) + Tone(t, 1640f) * 1.2f) * Mathf.Min(1f, k * 14f) * (1f - k) * 0.2f);
        swish = Make(0.12f, (t, k) => Noise() * Mathf.Sin(k * Mathf.PI) * 0.12f);
        tap = Make(0.14f, (t, k) => (Tone(t, Mathf.Lerp(260f, 150f, k)) + Tone(t, 910f) * Mathf.Exp(-k * 14f) * 0.5f) * Mathf.Exp(-k * 9f) * 0.35f);
        powerDown = Make(1.1f, (t, k) => (Tone(t, Mathf.Lerp(420f, 60f, k)) + 0.4f * Mathf.Sign(Tone(t, Mathf.Lerp(210f, 30f, k)))) * (1f - k) * 0.2f);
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

    static AudioClip MusicBox()
    {
        const int rate = 22050;
        const float beat = 60f / 132f;
        int[] roots = { 48, 45, 41, 43, 48, 40, 41, 43 };
        int[][] chords = { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 59, 62, 67 }, new[] { 60, 64, 67 }, new[] { 59, 64, 67 }, new[] { 57, 60, 65 }, new[] { 59, 62, 67 } };
        int[] tune =
        {
            76, 0, 79, 76, 72, 0, 74, 0, 72, 0, 69, 72, 76, 0, 0, 0, 77, 0, 76, 74, 72, 0, 69, 0, 71, 74, 79, 0, 74, 0, 0, 0,
            76, 0, 79, 84, 83, 0, 79, 0, 76, 0, 71, 76, 79, 0, 0, 0, 77, 76, 74, 72, 69, 0, 72, 0, 74, 0, 71, 0, 67, 0, 0, 0
        };
        int length = Mathf.RoundToInt(roots.Length * 4 * beat * rate);
        var data = new float[length];
        void Note(float at, int key, float seconds, float gain, float shine)
        {
            float f = 440f * Mathf.Pow(2f, (key - 69) / 12f);
            int start = Mathf.RoundToInt(at * rate), n = Mathf.RoundToInt(seconds * rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, k = i / (float)n;
                data[(start + i) % length] += (Tone(t, f) + Tone(t, f * 4f) * shine * Mathf.Exp(-t * 14f)) * Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 4.5f) * (1f - k) * gain;
            }
        }
        for (int bar = 0; bar < roots.Length; bar++)
        {
            float start = bar * 4 * beat;
            Note(start, roots[bar], 0.6f, 0.16f, 0f);
            Note(start + beat * 2f, roots[bar] + 7, 0.5f, 0.12f, 0f);
            for (int i = 0; i < 4; i++)
                Note(start + beat * (i + 0.5f), chords[bar][i % 3], 0.35f, 0.045f, 0.3f);
            for (int i = 0; i < 8; i++)
                if (tune[bar * 8 + i] > 0) Note(start + beat * i * 0.5f, tune[bar * 8 + i], 0.9f, 0.1f, 0.45f);
        }
        var clip = AudioClip.Create("music box", length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Music(float pitch)
    {
        Ensure();
        if (pitch <= 0f) music.Stop();
        else
        {
            music.pitch = pitch;
            if (!music.isPlaying) music.Play();
        }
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
    public static void Tap() { Ensure(); Play(tap, 0.1f); }
    public static void PowerDown() { Ensure(); Play(powerDown); }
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
