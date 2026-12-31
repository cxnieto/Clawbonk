using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static readonly AudioSource[] voices = new AudioSource[10];
    static AudioSource source, music, last;
    static int voice;
    static float level = 1f, rate = 1f;
    static AudioClip bonk, squish, swish, tap, zap, gold, shell, pop, tick, beep, go, whistle, click, powerDown, roar, power, fanfare, clank, cash;
    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = holder.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }
        source = voices[0];
        music = holder.AddComponent<AudioSource>();
        last = holder.AddComponent<AudioSource>();
        music.playOnAwake = last.playOnAwake = false;
        music.loop = last.loop = true;
        holder.AddComponent<Ticker>().tick = Turn;
        Levels();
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
        roar = Make(0.9f, (t, k) => (Mathf.Sign(Tone(t, Mathf.Lerp(150f, 62f, k) + 14f * Tone(t, 31f))) * 0.5f + Noise() * 0.35f) * Mathf.Min(1f, k * 12f) * (1f - k) * 0.3f);
        power = Make(0.55f, (t, k) => (Tone(t, Mathf.Lerp(520f, 1560f, k * k)) + 0.4f * Tone(t, Mathf.Lerp(780f, 2340f, k * k))) * (1f - k) * 0.2f);
        clank = Make(0.32f, (t, k) => (Tone(t, 740f) + Tone(t, 1187f) * 0.7f + Tone(t, 1931f) * 0.5f) * Mathf.Exp(-k * 9f) * 0.2f);
        fanfare = Make(1.5f, (t, k) =>
        {
            float f = k < 0.14f ? 523.3f : k < 0.28f ? 659.3f : k < 0.42f ? 784f : 1046.5f;
            return (Tone(t, f) + 0.5f * Tone(t, f * 1.5f) + 0.3f * Mathf.Sign(Tone(t, f * 0.5f))) * (k < 0.42f ? 1f : 1f - (k - 0.42f) / 0.58f) * 0.18f;
        });
        cash = Make(0.4f, (t, k) => (Tone(t, k < 0.25f ? 1318f : 1760f) + 0.4f * Tone(t, 3520f)) * Mathf.Exp(-k * 5f) * 0.2f);
        click = Make(0.05f, (t, k) => Tone(t, 1400f) * (1f - k) * 0.15f);
    }

    static AudioClip song;

    /// A null clip is silence.
    public static void Song(AudioClip clip, float pitch = 1f)
    {
        Ensure();
        rate = pitch;
        if (song == clip && music.isPlaying) return;
        // after a silence it comes in at once, on the beat; otherwise one goes out while the other comes in
        level = song && clip ? 0f : 1f;
        song = clip;
        (last, music) = (music, last);
        if (!clip) { last.Stop(); return; }
        music.clip = clip;
        music.time = 0f;
        music.pitch = pitch;
        music.volume = Save.Music * 0.7f * level;
        music.Play();
    }

    /// Where the song is, in seconds.
    public static float At => music && music.isPlaying ? music.timeSamples / (float)music.clip.frequency : -1f;

    static void Turn()
    {
        float d = Time.unscaledDeltaTime;
        music.pitch = Mathf.MoveTowards(music.pitch, rate, d * 0.4f);
        level = Mathf.MoveTowards(level, 1f, d * 1.8f);
        music.volume = Save.Music * 0.7f * level;
        if (!last.isPlaying) return;
        last.volume = Mathf.MoveTowards(last.volume, 0f, d * 1.2f);
        if (last.volume <= 0f) last.Stop();
    }

    public static void Hold(bool on) { if (on) music.Pause(); else music.UnPause(); }

    public static void Levels()
    {
        Ensure();
        foreach (var v in voices) v.volume = Save.Sound;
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
        // each sound on its own voice, so that one does not bend the one before
        source = voices[voice = (voice + 1) % voices.Length];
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
    public static void Roar() { Ensure(); Play(roar, 0.08f); }
    public static void Power() { Ensure(); Play(power); }
    public static void Fanfare() { Ensure(); Play(fanfare); }
    public static void Clank() { Ensure(); Play(clank, 0.05f); }
    public static void Cash() { Ensure(); Play(cash); }
}
