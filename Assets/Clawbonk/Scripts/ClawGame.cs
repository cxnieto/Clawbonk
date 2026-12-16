using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class ClawGame : MonoBehaviour
{
    enum State { Menu, Scores, Countdown, Playing, Drained, Paused, Results }

    class Popup
    {
        public Text label;
        public Vector3 world;
        public float age;
    }

    const float HitRadius = 0.95f, ZapPause = 0.7f, MenuShift = -3.9f;

    public Critter[] critters;
    public Mallet mallet;
    public BulbRing bulbs;
    public Transform rig;

    State state, pausedFrom;
    float timeLeft, elapsed, spawnTimer, countdown, shake, drained;
    int score, streak, bestStreak, hits, landed, swings, batteries, lastCount;
    bool signing, hurry;
    Camera cam;
    Screens screens;
    HighScores table;
    Vector3 rigHome;
    readonly List<Popup> popups = new();

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        cam = Camera.main;
        rigHome = rig.position;
        table = HighScores.Load(PlayerPrefs.GetString("Clawbonk.Scores", ""));
        var holes = new Vector3[critters.Length];
        for (int i = 0; i < critters.Length; i++)
        {
            holes[i] = critters[i].transform.position;
            critters[i].escaped = OnEscaped;
        }
        mallet.SetHoles(holes);
        mallet.impact = OnImpact;
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        screens = new Screens(new Screens.Actions
        {
            play = StartRound,
            scores = () => ShowScores(-1),
            volume = CycleVolume,
            quit = Quit,
            resume = Resume,
            menu = ShowMenu,
            sign = Sign,
            retry = Retry
        });
        ShowMenu();
        rig.position = rigHome + Vector3.right * MenuShift;
    }

    void Show(RectTransform screen)
    {
        bool playing = screen == screens.hud;
        screens.Show(screen);
        mallet.gameObject.SetActive(playing || screen == screens.pause);
        mallet.Active = playing;
        Cursor.visible = !playing;
        Cursor.lockState = playing ? CursorLockMode.Confined : CursorLockMode.None;
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        if (state is not (State.Menu or State.Scores)) ClearField();
        state = State.Menu;
        bulbs.Chase();
        screens.best.text = table.Best > 0 ? $"BEST {table.Best}" : "";
        RefreshVolume();
        Show(screens.menu);
        Sfx.Music(0.9f);
    }

    void ShowScores(int highlight)
    {
        state = State.Scores;
        bulbs.Chase();
        screens.ShowTable(table, highlight);
        Show(screens.scores);
    }

    void StartRound()
    {
        Time.timeScale = 1f;
        ClearField();
        score = streak = bestStreak = hits = landed = swings = 0;
        batteries = Rules.Batteries;
        timeLeft = Rules.RoundLength;
        elapsed = shake = 0f;
        spawnTimer = 0.4f;
        countdown = 3f;
        lastCount = 4;
        hurry = false;
        state = State.Countdown;
        screens.count.text = "";
        screens.clock.Set(timeLeft);
        screens.flash.color = Color.clear;
        Drum.Show(screens.score, 0, true);
        RefreshHud();
        Show(screens.hud);
        Sfx.Music(0f);
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = pausedFrom;
        Show(screens.hud);
    }

    void ClearField()
    {
        foreach (var c in critters) c.Clear();
        foreach (var p in popups) Destroy(p.label.gameObject);
        popups.Clear();
    }

    void EndRound()
    {
        state = State.Results;
        ClearField();
        bool dead = batteries == 0;
        if (!dead) Sfx.Whistle();
        Sfx.Music(0.9f);
        bulbs.Chase();
        signing = table.Qualifies(score);
        screens.resultTitle.text = dead ? "OUT OF JUICE!" : "TIME'S UP!";
        screens.resultRank.text = Rules.Rank(score);
        screens.resultStats.text = $"{hits} bonk{(hits == 1 ? "" : "s")}     {Rules.Accuracy(landed, swings)}% accuracy     best streak {bestStreak}";
        screens.resultLine.text = signing ? "New high score! Sign the label" : table.Best > 0 ? $"Best so far: {table.Best} by {table.Entries[0].Name}" : "";
        string name = HighScores.Clean(PlayerPrefs.GetString("Clawbonk.Name", "AAA"));
        for (int i = 0; i < screens.wheels.Length; i++) screens.wheels[i].Letter = name[i];
        screens.ShowSigning(signing);
        Drum.Show(screens.resultScore, 0, true);
        Show(screens.results);
        Drum.Show(screens.resultScore, score);
    }

    int SaveScore()
    {
        if (!signing) return -1;
        signing = false;
        string name = "";
        foreach (var w in screens.wheels) name += w.Letter;
        int place = table.Add(name, score);
        PlayerPrefs.SetString("Clawbonk.Name", name);
        PlayerPrefs.SetString("Clawbonk.Scores", table.Save());
        PlayerPrefs.Save();
        return place;
    }

    void Sign()
    {
        if (signing) ShowScores(SaveScore());
        else ShowMenu();
    }

    void Retry()
    {
        SaveScore();
        StartRound();
    }

    void OnImpact(Vector3 at)
    {
        Shake(0.12f);
        Fx.Puff(at + Vector3.up * 0.1f, 6);
        if (state != State.Playing) return;
        swings++;
        var target = Under(at);
        if (!target)
        {
            Sfx.Tap();
            BreakStreak();
            return;
        }
        if (!Rules.DrainsBattery(target.Kind)) landed++;
        Vector3 top = target.transform.position + Vector3.up * 0.8f;
        if (!target.Hit())
        {
            Sfx.Shell();
            AddPopup(top, "ONE MORE!", Color.white);
            return;
        }
        if (Rules.DrainsBattery(target.Kind)) Zap(top);
        else Bonk(target.Kind, top);
        RefreshHud();
    }

    Critter Under(Vector3 at)
    {
        Critter target = null;
        float nearest = HitRadius;
        foreach (var c in critters)
        {
            if (!c.Hittable) continue;
            Vector3 d = c.transform.position - at;
            float distance = new Vector2(d.x, d.z).magnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            target = c;
        }
        return target;
    }

    void Bonk(CritterKind kind, Vector3 top)
    {
        int mult = Rules.Multiplier(streak), gained = Rules.Points(kind) * mult;
        hits++;
        streak++;
        bestStreak = Mathf.Max(bestStreak, streak);
        score += gained;
        Sfx.Bonk(mult);
        Fx.Stars(top);
        if (kind == CritterKind.Gold)
        {
            timeLeft += Rules.GoldBonusTime;
            Fx.Sparkle(top);
            Sfx.Gold();
            bulbs.Flash();
            AddPopup(top + Vector3.forward * 0.9f, $"+{Rules.GoldBonusTime:0} SEC", Ui.Sun);
        }
        AddPopup(top, $"+{gained}", mult > 1 ? Ui.Sun : Color.white);
    }

    void Zap(Vector3 top)
    {
        batteries--;
        streak = 0;
        spawnTimer = Mathf.Max(spawnTimer, ZapPause);
        Fx.Zap(top);
        Sfx.Zap();
        Shake(0.4f);
        bulbs.Flash();
        screens.flash.color = Ui.Fade(Ui.Jelly, 0.5f);
        AddPopup(top, "ZAP!", Color.white);
        if (batteries > 0) return;
        state = State.Drained;
        drained = 1.4f;
        foreach (var c in critters) c.Duck();
        Sfx.Music(0f);
        Sfx.PowerDown();
    }

    void OnEscaped(Critter critter)
    {
        if (state == State.Playing && critter.Kind != CritterKind.Jelly) BreakStreak();
    }

    void BreakStreak()
    {
        streak = 0;
        RefreshHud();
    }

    void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void RefreshHud()
    {
        Drum.Show(screens.score, score);
        int mult = Rules.Multiplier(streak);
        for (int i = 0; i < screens.combo.Length; i++) screens.combo[i].Set(i < mult);
        for (int i = 0; i < screens.batteries.Length; i++) screens.batteries[i].Set(i < batteries);
        int full = Rules.StreakPerStep * (Rules.MaxMultiplier - 1);
        if (batteries == 0) bulbs.Dark();
        else bulbs.Meter(Mathf.CeilToInt((float)bulbs.bulbs.Length * Mathf.Min(streak, full) / full));
    }

    void AddPopup(Vector3 world, string text, Color color)
    {
        var label = screens.ui.Outlined(screens.hud, text, 60, Ui.BottomLeft, Vector2.zero, color);
        label.rectTransform.pivot = Ui.Middle;
        popups.Add(new Popup { label = label, world = world });
        Place(popups[^1]);
    }

    void Place(Popup p)
    {
        Vector3 view = cam.WorldToViewportPoint(p.world + Vector3.forward * (p.age * 1.4f));
        var canvas = screens.ui.Root.rect;
        p.label.rectTransform.anchoredPosition = new Vector2(view.x * canvas.width, view.y * canvas.height);
        p.label.rectTransform.localScale = Vector3.one * (p.age < 0.1f ? Mathf.Lerp(0.4f, 1.2f, p.age / 0.1f) : Mathf.Lerp(1.2f, 1f, (p.age - 0.1f) * 5f));
        p.label.color = Ui.Fade(p.label.color, Mathf.Clamp01((0.9f - p.age) * 3f));
    }

    void RefreshVolume() => screens.volume.text = $"VOLUME {Mathf.RoundToInt(Sfx.Volume * 100f)}%";

    void CycleVolume()
    {
        float next = Sfx.Volume + 0.2f;
        Sfx.Volume = next > 1.01f ? 0f : next;
        RefreshVolume();
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static bool PausePressed => Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame
                                || Gamepad.current is { } p && p.startButton.wasPressedThisFrame;

    void Update()
    {
        bool pausePressed = PausePressed;
        switch (state)
        {
            case State.Menu:
            case State.Scores:
                Attract();
                if (pausePressed && state == State.Scores) ShowMenu();
                break;
            case State.Countdown:
                Countdown();
                break;
            case State.Playing:
                Tick();
                break;
            case State.Drained:
                drained -= Time.deltaTime;
                if (drained <= 0f) EndRound();
                break;
            case State.Paused when pausePressed:
                Resume();
                return;
        }
        if (pausePressed && state is (State.Countdown or State.Playing)) Pause();
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].age += Time.deltaTime;
            if (popups[i].age <= 0.9f)
            {
                Place(popups[i]);
                continue;
            }
            Destroy(popups[i].label.gameObject);
            popups.RemoveAt(i);
        }
        MoveCamera();
#if UNITY_EDITOR
        var k = Keyboard.current;
        if (k != null && state == State.Playing)
        {
            if (k.f5Key.wasPressedThisFrame) timeLeft = Mathf.Min(timeLeft, 12f);
            if (k.f6Key.wasPressedThisFrame) critters[4].Show(CritterKind.Jelly, 4f);
            if (k.f7Key.wasPressedThisFrame) critters[4].Show(CritterKind.Hermit, 4f);
            if (k.f8Key.wasPressedThisFrame) critters[4].Show(CritterKind.Gold, 4f);
        }
#endif
    }

    void MoveCamera()
    {
        bool side = state is State.Menu or State.Scores;
        Vector3 home = rigHome + Vector3.right * (side ? MenuShift : 0f);
        rig.position = Vector3.Lerp(rig.position, home, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 5f));
        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.5f);
        cam.transform.localPosition = Random.insideUnitCircle * (shake * 0.25f);
        var f = screens.flash.color;
        screens.flash.color = Ui.Fade(f, Mathf.MoveTowards(f.a, 0f, Time.deltaTime * 1.1f));
        var count = screens.count.rectTransform;
        count.localScale = Vector3.Lerp(count.localScale, Vector3.one, Time.deltaTime * 8f);
    }

    void Pause()
    {
        pausedFrom = state;
        state = State.Paused;
        Time.timeScale = 0f;
        Show(screens.pause);
    }

    void Countdown()
    {
        countdown -= Time.deltaTime;
        int now = Mathf.CeilToInt(countdown);
        if (now != lastCount)
        {
            lastCount = now;
            screens.count.text = now > 0 ? now.ToString() : "BONK!";
            screens.count.rectTransform.localScale = Vector3.one * 1.5f;
            if (now > 0) Sfx.Beep();
        }
        if (countdown > 0f) return;
        state = State.Playing;
        Sfx.Go();
        Sfx.Music(1f);
    }

    void Tick()
    {
        elapsed += Time.deltaTime;
        timeLeft -= Time.deltaTime;
        if (elapsed > 0.7f) screens.count.text = "";
        screens.clock.Set(timeLeft);
        if (hurry != timeLeft <= 10f)
        {
            hurry = !hurry;
            Sfx.Music(hurry ? 1.18f : 1f);
        }
        if (timeLeft <= 0f)
        {
            EndRound();
            return;
        }
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = Rules.SpawnInterval(elapsed) * Random.Range(0.8f, 1.2f);
        var kind = Rules.Roll(Random.value, elapsed);
        if (Spawn(Rules.MaxActive(elapsed), kind, Rules.UpTime(elapsed) * (kind == CritterKind.Jelly ? 1.3f : 1f))) Sfx.Pop();
    }

    void Attract()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = Random.Range(0.35f, 0.8f);
        Spawn(4, (CritterKind)Random.Range(0, 4), Random.Range(1.2f, 2.2f));
    }

    bool Spawn(int limit, CritterKind kind, float time)
    {
        int free = 0;
        foreach (var c in critters)
            if (!c.Busy) free++;
        if (critters.Length - free >= limit) return false;
        int pick = Random.Range(0, free);
        foreach (var c in critters)
        {
            if (c.Busy || pick-- > 0) continue;
            c.Show(kind, time);
            return true;
        }
        return false;
    }
}
