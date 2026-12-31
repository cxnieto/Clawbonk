using System.Collections;
using System.Collections.Generic;
using Bonk.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Loads a toy, runs a round on it and tells the screens what happened.
public class Game : MonoBehaviour
{
    enum State { Loading, Menu, Countdown, Playing, Ending, Paused, Results, Return }

    class Popup { public Text label; public Vector3 world; public float age; }

    const float MenuShift = -3.9f;

    [SerializeField] Catalog catalog;
    [SerializeField] Hammer hammer;
    [SerializeField] Transform rig;

    public Catalog Catalog => catalog;
    public Round Round { get; private set; }
    public Plan Plan { get; private set; }
    public int Paid { get; private set; }
    public bool Record { get; private set; }
    public List<int> Fresh { get; private set; } = new();
    public static int Today => int.Parse(System.DateTime.Now.ToString("yyyyMMdd"));

    State state = State.Loading;
    Screens ui;
    Camera cam;
    Vector3 home;
    readonly List<Popup> popups = new();
    float countdown, ending, shake, idle, ready, stop, slow;
    bool spanish;
    int lastCount;
    Round show;

    void Awake()
    {
        Time.timeScale = 1f;
        Save.Pace();
        cam = Camera.main;
        home = rig.position;
        Sfx.Init();
        ui = new Screens(this);
        hammer.Impact = Strike;
        StartCoroutine(Enter(LastToy(), Menu));
        rig.position = home + Vector3.right * MenuShift;
    }

    static int LastToy() { int t = 0; while (t < 5 && Save.Me.ToyOpen(t + 1)) t++; return t; }

    IEnumerator Enter(int toy, System.Action then)
    {
        state = State.Loading;
        string scene = catalog.toys[toy].scene;
        if (!Toybox.Here || Toybox.Here.Card != catalog.toys[toy])
        {
            ui.Curtain(true);
            yield return null;
            if (Toybox.Here) yield return SceneManager.UnloadSceneAsync(Toybox.Here.gameObject.scene);
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(scene));
            ui.Curtain(false);
        }
        then();
    }

    // ---- menus --------------------------------------------------------------------------------------

    public void Menu()
    {
        Time.timeScale = 1f;
        stop = 0f;
        Clear();
        Round = null;
        state = State.Menu;
        Hands(false);
        ui.Title();
        Sfx.Song(catalog.menuSong);
        show = null;
    }

    void Hands(bool on)
    {
        hammer.gameObject.SetActive(on);
        hammer.Active = on;
        Cursor.visible = !on;
        Cursor.lockState = on ? CursorLockMode.Confined : CursorLockMode.None;
    }

    void Clear()
    {
        foreach (var p in popups) if (p.label) Destroy(p.label.gameObject);
        popups.Clear();
        if (Toybox.Here) foreach (var h in Toybox.Here.Holes) h.Clear();
    }

    public void Campaign(int step) => Begin(catalog.Round(step));
    public void Endless(int toy) => Begin(Plan.Endless(toy, Random.Range(1, 999999)));
    public void Rhythm(int toy) => Begin(Plan.Rhythm(toy));
    public void Daily() => Begin(Plan.Daily(Today));
    public void Again() => Begin(Plan.mode == Mode.Endless ? Plan.Endless(Plan.toy, Random.Range(1, 999999)) : Plan);
    public void Next() => Campaign(Plan.step + 1);

    void Begin(Plan plan)
    {
        if (state == State.Loading) return;
        Plan = plan;
        Time.timeScale = 1f;
        stop = 0f;
        Sfx.Song(null);
        StartCoroutine(Enter(plan.toy, () =>
        {
            Clear();
            Round = new Round(plan, (Mallet)Save.Me.mallet) { lag = plan.mode == Mode.Rhythm ? Hammer.Down : 0f };
            hammer.Wear(catalog.mallets[Save.Me.mallet].prefab);
            hammer.Wide(false);
            countdown = 3f;
            lastCount = 4;
            shake = 0f;
            state = State.Countdown;
            ui.Play();
            Hands(true);
            Sfx.Song(null);
        }));
    }

    void Pause()
    {
        state = State.Paused;
        Time.timeScale = 0f;
        stop = 0f;
        Sfx.Hold(true);
        Controls.Calm(true);
        Hands(false);
        hammer.gameObject.SetActive(true);
        spanish = L.Spanish;
        ui.Pause();
    }

    /// Back to the toy: with the round running there is a short count to put the mallet in place.
    public void Resume()
    {
        if (spanish != L.Spanish) ui.Play();
        ui.Resume();
        Hands(true);
        if (countdown > 0f) { Free(); state = State.Countdown; return; }
        state = State.Return;
        hammer.Active = false;
        ready = 1.5f;
        lastCount = 4;
    }

    void Free()
    {
        Time.timeScale = 1f;
        Sfx.Hold(false);
    }

    void Ready()
    {
        ready -= Time.unscaledDeltaTime;
        int now = Mathf.CeilToInt(ready * 2f);
        if (now != lastCount && now > 0) { ui.Count(now.ToString()); Sfx.Beep(); }
        lastCount = now;
        if (ready > 0f) return;
        ui.Count("");
        Free();
        hammer.Active = true;
        state = State.Playing;
    }

    /// The board holds its breath on a heavy hit. Never on the beat, which does not wait.
    void Hold(float seconds, float at)
    {
        if (Plan.mode == Mode.Rhythm) return;
        stop = seconds;
        slow = at;
    }

    void OnApplicationFocus(bool on) { if (!on && state is State.Countdown or State.Playing or State.Return) Pause(); }
    void OnDisable() => Controls.Calm(true);

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- a round ------------------------------------------------------------------------------------

    void Update()
    {
        Controls.Calm();
        if (Controls.Unplugged() && state is State.Countdown or State.Playing or State.Return) Pause();
        if (state is State.Playing or State.Ending)
        {
            stop -= Time.unscaledDeltaTime;
            Time.timeScale = stop > 0f ? slow : 1f;
        }
        switch (state)
        {
            case State.Menu:
                Attract();
                if (Controls.Back) ui.Back();
                break;
            case State.Countdown:
                Count();
                if (Controls.Pause) Pause();
                break;
            case State.Playing:
                Run();
                if (state == State.Playing && Controls.Pause) Pause();
                break;
            case State.Ending:
                Draw();
                if ((ending -= Time.deltaTime) <= 0f) Results();
                break;
            case State.Paused:
                if (Controls.Pause || Controls.Back) ui.Back();
                break;
            case State.Return:
                Ready();
                if (state == State.Return && Controls.Pause) Pause();
                break;
            case State.Results:
                if (Controls.Back) ui.Back();
                break;
        }
        Float();
        View();
    }

    void Count()
    {
        countdown -= Time.deltaTime;
        int now = Mathf.CeilToInt(countdown);
        if (now != lastCount)
        {
            lastCount = now;
            ui.Count(now > 0 ? now.ToString() : L.T("BONK!"));
            if (now > 0) Sfx.Beep();
        }
        if (countdown > 0f) return;
        state = State.Playing;
        Sfx.Go();
        Sfx.Song(Round.Boss ? catalog.bossSong : catalog.toys[Plan.toy].song);
    }

    void Run()
    {
#if UNITY_EDITOR
        if (Bot) Think();
#endif
        Round.Hover(hammer.Point.x, hammer.Point.z);
        Round.Tick(Plan.mode == Mode.Rhythm ? Beaten(Time.deltaTime) : Time.deltaTime);
        if (Round.elapsed > 0.7f) ui.Count("");
        bool hurry = Plan.seconds > 0f && Plan.mode != Mode.Rhythm && Round.clock <= 10f;
        float speed = Plan.mode == Mode.Endless ? 1f + Mathf.Min(0.2f, Round.level * 0.015f) : hurry ? 1.14f : 1f;
        Sfx.Song(Round.Boss ? catalog.bossSong : catalog.toys[Plan.toy].song, speed);
        Read();
        Draw();
        ui.Hud();
    }

    /// The rings follow the song and not the frames, so a hitch does not leave them off the beat.
    float Beaten(float dt)
    {
        float off = Sfx.At - Round.elapsed;
        return Sfx.At < 0f || Mathf.Abs(off) > 1f ? dt : Mathf.Max(0f, dt + Mathf.Clamp(off - dt, -dt * 0.5f, dt * 0.5f));
    }

    void Draw()
    {
        for (int i = 0; i < 9; i++) Toybox.Here.Holes[i].Follow(Round.holes[i], Round.elapsed, hammer.Point);
    }

    void Strike(Vector3 at)
    {
        Shake(0.12f);
        Fx.Puff(at + Vector3.up * 0.1f, 6);
        if (state != State.Playing) return;
        Round.Strike(at.x, at.z);
        Read();
    }

    void Shake(float amount) { if (Save.Shake) shake = Mathf.Max(shake, amount); }

    void Read()
    {
        foreach (var n in Round.news)
        {
            var hole = n.hole >= 0 ? Toybox.Here.Holes[n.hole] : null;
            var top = hole ? hole.Top : new Vector3(0f, 1f, 0f);
            switch (n.what)
            {
                case What.Pop: Sfx.Pop(); break;
                case What.Swap: Fx.Puff(hole.transform.position, 5); break;
                case What.Bonk:
                    hole.Bonked();
                    Sfx.Bonk(Round.Times);
                    Controls.Rumble(0.1f, 0.35f, 0.06f);
                    Fx.Stars(top);
                    Pop(top, "+" + n.value, Round.Times > 1 ? Ui.Sun : Color.white);
                    break;
                case What.Crack: hole.Shed(); Sfx.Shell(); Pop(top, L.T("ONE MORE!"), Color.white); break;
                case What.Gold:
                    Fx.Sparkle(top);
                    Sfx.Gold();
                    Toybox.Here.Bulbs.Flash();
                    if (Plan.mode is Mode.Campaign or Mode.Daily) Pop(top + Vector3.forward * 0.9f, L.T("+2 SEC"), Ui.Sun);
                    break;
                case What.Zap:
                    if (hole) Fx.Zap(top);
                    Sfx.Zap();
                    Shake(0.4f);
                    Hold(0.09f, 0.05f);
                    Controls.Rumble(0.7f, 0.9f, 0.25f);
                    Toybox.Here.Bulbs.Flash();
                    ui.Flash(Ui.Jelly);
                    Pop(top, L.T(hole ? "ZAP!" : "TOO MANY GOT AWAY!"), Color.white);
                    break;
                case What.Miss: Sfx.Tap(); break;
                case What.Fake: hole.Bonked(); Fx.Puff(top, 20); Sfx.Tap(); Pop(top, L.T("FAKE!"), Color.white); break;
                case What.Power: Fx.Sparkle(top); Sfx.Power(); Pop(top, L.T(Powers[n.value]), Ui.Sun); if ((Power)n.value == Power.Wide) hammer.Wide(true); break;
                case What.PowerEnd: if ((Power)n.value == Power.Wide) hammer.Wide(false); break;
                case What.Quake: Shake(0.7f); Controls.Rumble(0.9f, 0.4f, 0.35f); Sfx.Roar(); foreach (var h in Toybox.Here.Holes) Fx.Puff(h.transform.position, 8); break;
                case What.Perfect: Pop(top + Vector3.forward * 0.9f, L.T("PERFECT!"), Ui.Sun); break;
                case What.Level: ui.Say(L.F("LEVEL {0}", n.value)); Toybox.Here.Bulbs.Flash(); Sfx.Go(); break;
                case What.BossUp: Sfx.Roar(); Shake(0.3f); break;
                case What.BossShield: hole.Wobble(); Sfx.Clank(); Pop(top, L.T("HIT THE HELPERS FIRST"), Color.white); break;
                case What.BossHit: Shake(0.35f); Hold(0.06f, 0.05f); Controls.Rumble(0.6f, 0.6f, 0.12f); Toybox.Here.Bulbs.Flash(); break;
                case What.BossHeal: Pop(top, L.T("IT ATE!"), Ui.Green); Sfx.Power(); break;
                case What.BossDuck: Fx.Puff(hole.transform.position, 14); break;
                case What.BossDown: Hold(0.7f, 0.25f); Controls.Rumble(1f, 1f, 0.5f); Fx.Sparkle(top); Fx.Stars(top); Sfx.Fanfare(); Shake(0.8f); ui.Say(L.T("DOWN IT GOES!")); break;
                case What.Drained: Sfx.PowerDown(); Sfx.Song(null); break;
                case What.Over: Over(); break;
            }
        }
        Round.news.Clear();
    }

    public static readonly string[] Powers = { "", "SLOW!", "DOUBLE POINTS!", "BIG MALLET!", "RECHARGED!", "QUAKE!" };

    void Over()
    {
        if (state != State.Playing) return;
        state = State.Ending;
        ending = 1.5f;
        hammer.Active = false;
        if (!Round.dead && !Round.Boss) { Sfx.Whistle(); ui.Say(L.T(Plan.mode == Mode.Rhythm ? "ENCORE!" : "TIME'S UP!")); }
        ui.Hud();
    }

    void Results()
    {
        state = State.Results;
        Clear();
        Hands(false);
        int old = Plan.mode switch { Mode.Campaign => Save.Me.best[Plan.step], Mode.Endless => Save.Me.endless[Plan.toy], Mode.Rhythm => Save.Me.rhythm[Plan.toy], _ => Save.Me.dailyDay == Plan.seed ? Save.Me.dailyBest : 0 };
        Record = Round.score > old && Round.score > 0;
        Paid = Save.Me.Book(Round);
        Fresh = Feats.Check(Save.Me);
        Save.Write();
        Toybox.Here.Bulbs.Chase();
        Sfx.Song(catalog.menuSong);
        ui.Results();
    }

    // ---- what is seen -------------------------------------------------------------------------------

    /// In the menu the toy plays by itself.
    void Attract()
    {
        if (!Toybox.Here) return;
        show ??= new Round(Plan.Endless(Toybox.Here.Card == null ? 0 : System.Array.IndexOf(catalog.toys, Toybox.Here.Card), 5), Mallet.Classic);
        show.Tick(Time.deltaTime * 0.8f);
        show.batteries = 3;
        show.news.Clear();
        for (int i = 0; i < 9; i++) Toybox.Here.Holes[i].Follow(show.holes[i], show.elapsed, Vector3.one * 99f);
        if ((idle += Time.deltaTime) < 1.1f) return;
        idle = 0f;
        for (int i = 0; i < 9; i++) if (show.holes[i].life == Life.Up && show.holes[i].role != Role.Bad) { Toybox.Here.Holes[i].Bonked(); var (x, z) = Round.At(i); show.Strike(x, z); break; }
    }

    void Pop(Vector3 world, string text, Color color)
    {
        var label = ui.Pop(text, color);
        popups.Add(new Popup { label = label, world = world });
        Place(popups[^1]);
    }

    void Place(Popup p)
    {
        Vector3 view = cam.WorldToViewportPoint(p.world + Vector3.forward * (p.age * 1.4f));
        var canvas = ui.ui.Root.rect;
        p.label.rectTransform.anchoredPosition = new Vector2(view.x * canvas.width, view.y * canvas.height);
        p.label.rectTransform.localScale = Vector3.one * (p.age < 0.1f ? Mathf.Lerp(0.4f, 1.2f, p.age / 0.1f) : Mathf.Lerp(1.2f, 1f, (p.age - 0.1f) * 5f));
        p.label.color = Ui.Fade(p.label.color, Mathf.Clamp01((0.9f - p.age) * 3f));
    }

    void Float()
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].age += Time.deltaTime;
            if (popups[i].label && popups[i].age <= 0.9f) { Place(popups[i]); continue; }
            if (popups[i].label) Destroy(popups[i].label.gameObject);
            popups.RemoveAt(i);
        }
    }

    void View()
    {
        bool side = state is State.Menu or State.Loading && Round == null;
        rig.position = Vector3.Lerp(rig.position, home + Vector3.right * (side ? MenuShift : 0f), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 5f));
        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.5f);
        cam.transform.localPosition = Random.insideUnitCircle * (shake * 0.25f);
    }

#if UNITY_EDITOR
    // ---- only to try things in the editor -----------------------------------------------------------

    public bool Bot { get; set; }
    float think;

    void Think()
    {
        if ((think -= Time.deltaTime) > 0f) return;
        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 9; i++)
        {
            var h = Round.holes[i];
            if (h.life != Life.Up || h.part == 0 && h.role == Role.Bad || h.part == 3 || Plan.mode == Mode.Rhythm && Round.elapsed < h.due - 0.08f) continue;
            if (h.part == 1 && (pass == 0 || Round.guards > 0 && Bosses.All[Plan.boss].eggs == 0)) continue;
            var (x, z) = Round.At(i);
            hammer.Go(new Vector3(x, 0f, z));
            think = 0.34f;
            return;
        }
    }

    public void TestPage(string p) => ui.Test(p);
    public void TestAll() { var m = Save.Me; for (int i = 0; i < 30; i++) { m.stars[i] = 1 + i % 3; m.best[i] = 900 + i * 70; } for (int i = 0; i < 24; i++) m.bonked[i] = i * 3; m.tickets = 640; m.mallets = 0b1011; m.prizes = 0b101011 | 3 << 24; m.bosses[0] = m.bosses[1] = 1; m.rhythmStars[0] = 2; m.rhythm[0] = 3100; m.endless[0] = 5200; m.hits = 812; m.swings = 1010; m.bestStreak = 31; Feats.Check(m); }
    public string TestState() => $"{state} {Plan?.mode} toy {Plan?.toy} step {Plan?.step} score {Round?.score} streak {Round?.streak} batteries {Round?.batteries} clock {Round?.clock:0.0} boss {Round?.health} stars {Round?.Stars}";
#endif
}
