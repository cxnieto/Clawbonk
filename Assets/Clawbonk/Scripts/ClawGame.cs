using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class ClawGame : MonoBehaviour
{
    enum State { Menu, Countdown, Playing, Paused, Results }

    class Popup
    {
        public Text label;
        public Vector3 world;
        public float age;
    }

    public Critter[] critters;
    public Mallet mallet;
    public Transform shakeRoot;

    State state;
    float timeLeft, elapsed, spawnTimer, countdown, shake, lastTick;
    int score, streak, bestStreak, hits, swings, best;
    Camera cam;
    Ui ui;
    RectTransform menu, hud, pause, results;
    Text scoreLabel, timerLabel, comboLabel, count, bestLabel, volumeLabel, resultScore, resultRank, resultStats, resultBest;
    Image comboFill;
    readonly List<Popup> popups = new();
    Vector3 camHome;

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        cam = Camera.main;
        camHome = shakeRoot.localPosition;
        best = PlayerPrefs.GetInt("Clawbonk.Best", 0);
        var holes = new Vector3[critters.Length];
        for (int i = 0; i < critters.Length; i++)
        {
            holes[i] = critters[i].transform.position;
            critters[i].escaped = OnEscaped;
        }
        mallet.SetHoles(holes);
        mallet.impact = OnImpact;
        BuildUi();
        ShowMenu();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);
        var dimColor = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.86f);

        menu = ui.Group(ui.Root);
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        var logoTex = Resources.Load<Texture2D>("UI/logo");
        Ui.Place(logo, menu, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(880f, 880f * logoTex.height / logoTex.width));
        logo.GetComponent<RawImage>().texture = logoTex;
        logo.GetComponent<RawImage>().raycastTarget = false;
        logo.AddComponent<Bob>();
        var card = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(500f, 430f), dimColor);
        var play = ui.MakeButton(card, "PLAY", new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Coral, StartRound, 420f);
        volumeLabel = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -140f), Ui.Teal, CycleVolume, 420f).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Color(0.42f, 0.5f, 0.6f), Quit, 420f);
        bestLabel = ui.Label(card, "", 36, new Vector2(0.5f, 0f), new Vector2(0f, 42f), Ui.Sun, true);
        var guide = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1320f, 84f), dimColor);
        ui.Label(guide, "CRAB +10     GOLD CRAB +30 AND +2 SEC     HERMIT TAKES 2 BONKS     JELLYFISH -15", 30,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), Color.white, true);
        ui.Label(guide, "mouse + click, gamepad stick + A, or Q W E / A S D / Z X C for the nine holes", 22,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Color(1f, 1f, 1f, 0.75f));
        menu.gameObject.AddComponent<MenuFocus>().first = play.gameObject;

        hud = ui.Group(ui.Root);
        var scorePanel = ui.Panel(hud, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(340f, 140f), dimColor);
        scorePanel.pivot = new Vector2(0f, 1f);
        ui.Label(scorePanel, "SCORE", 26, new Vector2(0.5f, 1f), new Vector2(0f, -16f), Ui.Sun, true);
        scoreLabel = ui.Label(scorePanel, "0", 58, new Vector2(0.5f, 0f), new Vector2(0f, 14f), Color.white, true);
        var timerPanel = ui.Panel(hud, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(220f, 140f), dimColor);
        timerLabel = ui.Label(timerPanel, "60", 80, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);
        var comboPanel = ui.Panel(hud, new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(340f, 140f), dimColor);
        comboPanel.pivot = new Vector2(1f, 1f);
        ui.Label(comboPanel, "COMBO", 26, new Vector2(0.5f, 1f), new Vector2(0f, -16f), Ui.Sun, true);
        comboLabel = ui.Label(comboPanel, "x1", 50, new Vector2(0.5f, 0f), new Vector2(0f, 38f), Color.white, true);
        var barBack = ui.Panel(comboPanel, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(280f, 18f), new Color(1f, 1f, 1f, 0.15f));
        comboFill = ui.Panel(barBack, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(280f, 18f), Ui.Sun).GetComponent<Image>();
        comboFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        count = ui.Label(hud, "", 220, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), Color.white, true);

        pause = ui.Group(ui.Root);
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        Ui.Place(dim, pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f)).SetAsFirstSibling();
        dim.GetComponent<Image>().color = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.6f);
        ui.Label(pause, "PAUSED", 120, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), Color.white, true);
        var resume = ui.MakeButton(pause, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), Ui.Coral, Resume);
        ui.MakeButton(pause, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), Ui.Teal, StartRound);
        ui.MakeButton(pause, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Color(0.42f, 0.5f, 0.6f), ShowMenu);
        pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        results = ui.Group(ui.Root);
        var rc = ui.Panel(results, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 640f), dimColor);
        ui.Label(rc, "TIME'S UP!", 84, new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Sun, true);
        resultScore = ui.Label(rc, "", 110, new Vector2(0.5f, 1f), new Vector2(0f, -150f), Color.white, true);
        resultRank = ui.Label(rc, "", 46, new Vector2(0.5f, 1f), new Vector2(0f, -258f), Ui.Coral, true);
        resultStats = ui.Label(rc, "", 30, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Color(1f, 1f, 1f, 0.85f));
        resultBest = ui.Label(rc, "", 32, new Vector2(0.5f, 1f), new Vector2(0f, -372f), Ui.Sun, true);
        var retry = ui.MakeButton(rc, "RETRY", new Vector2(0.5f, 0f), new Vector2(-150f, 50f), Ui.Coral, StartRound, 260f);
        ui.MakeButton(rc, "MENU", new Vector2(0.5f, 0f), new Vector2(150f, 50f), Ui.Teal, ShowMenu, 260f);
        results.gameObject.AddComponent<MenuFocus>().first = retry.gameObject;
    }

    void Show(RectTransform panel)
    {
        menu.gameObject.SetActive(panel == menu);
        hud.gameObject.SetActive(panel == hud || panel == pause);
        pause.gameObject.SetActive(panel == pause);
        results.gameObject.SetActive(panel == results);
        mallet.gameObject.SetActive(panel == hud || panel == pause);
        Cursor.visible = panel != hud;
        Cursor.lockState = panel == hud ? CursorLockMode.Confined : CursorLockMode.None;
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        mallet.Active = false;
        ClearField();
        bestLabel.text = best > 0 ? $"BEST  {best}" : "NO BEST SCORE YET";
        RefreshVolume();
        Show(menu);
    }

    void StartRound()
    {
        Time.timeScale = 1f;
        ClearField();
        score = streak = bestStreak = hits = swings = 0;
        timeLeft = Rules.RoundLength;
        elapsed = 0f;
        spawnTimer = 0.4f;
        countdown = 3.999f;
        lastTick = 11f;
        timerLabel.text = "60";
        timerLabel.color = Color.white;
        state = State.Countdown;
        mallet.Active = true;
        Sfx.Beep();
        RefreshHud();
        Show(hud);
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = State.Playing;
        Show(hud);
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
        mallet.Active = false;
        ClearField();
        Sfx.Whistle();
        bool record = score > best;
        if (record)
        {
            best = score;
            PlayerPrefs.SetInt("Clawbonk.Best", best);
            PlayerPrefs.Save();
        }
        resultScore.text = score.ToString();
        resultRank.text = Rules.Rank(score).ToUpper();
        resultStats.text = $"bonks {hits}   ·   accuracy {Rules.Accuracy(hits, swings)}%   ·   best combo {bestStreak}";
        resultBest.text = record ? "NEW BEST SCORE!" : $"BEST  {best}";
        Show(results);
    }

    void OnImpact(Vector3 at)
    {
        if (state != State.Playing && state != State.Countdown) return;
        Shake(0.12f);
        if (state == State.Countdown)
        {
            Fx.Sand(at, 6);
            return;
        }
        swings++;

        Critter target = null;
        float bestDistance = 0.95f;
        foreach (var c in critters)
        {
            if (!c.Hittable) continue;
            Vector3 d = c.transform.position - at;
            d.y = 0f;
            if (d.magnitude < bestDistance)
            {
                bestDistance = d.magnitude;
                target = c;
            }
        }

        if (!target)
        {
            Fx.Sand(at);
            Sfx.Sand();
            BreakStreak();
            return;
        }

        Vector3 top = target.transform.position + Vector3.up * 0.6f;
        if (target.Kind == CritterKind.Jelly)
        {
            target.Hit();
            score = Mathf.Max(0, score + Rules.Points(CritterKind.Jelly));
            Fx.Zap(top);
            Sfx.Zap();
            Shake(0.35f);
            BreakStreak();
            AddPopup(top, Rules.Points(CritterKind.Jelly).ToString(), new Color(0.7f, 0.9f, 1f));
            RefreshHud();
            return;
        }

        bool done = target.Hit();
        if (!done)
        {
            Sfx.Shell();
            Fx.Sand(top, 6);
            AddPopup(top, "ONE MORE!", Color.white);
            return;
        }

        hits++;
        streak++;
        bestStreak = Mathf.Max(bestStreak, streak);
        int mult = Rules.Multiplier(streak - 1);
        int gained = Rules.Points(target.Kind) * mult;
        score += gained;
        Sfx.Bonk(mult);
        Fx.Stars(top);
        if (target.Kind == CritterKind.Gold)
        {
            timeLeft += Rules.GoldBonusTime;
            Fx.Sparkle(top);
            Sfx.Gold();
            AddPopup(top + Vector3.up * 0.5f, $"+{Rules.GoldBonusTime:0} SEC", Ui.Sun);
        }
        AddPopup(top, mult > 1 ? $"+{gained}  x{mult}" : $"+{gained}", mult > 1 ? Ui.Sun : Color.white);
        RefreshHud();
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

    void AddPopup(Vector3 world, string text, Color color)
    {
        var label = ui.Label(hud, text, 46, new Vector2(0f, 0f), Vector2.zero, color, true);
        label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        popups.Add(new Popup { label = label, world = world });
        UpdatePopup(popups[^1]);
    }

    void UpdatePopup(Popup p)
    {
        Vector3 screen = cam.WorldToScreenPoint(p.world + Vector3.up * p.age * 1.4f);
        var canvasRect = ui.Root;
        p.label.rectTransform.anchoredPosition = new Vector2(screen.x / Screen.width * canvasRect.rect.width, screen.y / Screen.height * canvasRect.rect.height);
        float scale = p.age < 0.1f ? Mathf.Lerp(0.4f, 1.2f, p.age / 0.1f) : Mathf.Lerp(1.2f, 1f, (p.age - 0.1f) * 5f);
        p.label.rectTransform.localScale = Vector3.one * scale;
        var c = p.label.color;
        c.a = Mathf.Clamp01((0.9f - p.age) * 3f);
        p.label.color = c;
    }

    void RefreshHud()
    {
        scoreLabel.text = score.ToString();
        int mult = Rules.Multiplier(streak);
        comboLabel.text = $"x{mult}";
        comboLabel.color = mult > 1 ? Ui.Sun : Color.white;
        float fill = mult >= 4 ? 1f : (streak % 5) / 5f;
        comboFill.rectTransform.sizeDelta = new Vector2(280f * fill, 18f);
    }

    void RefreshVolume() => volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(Sfx.Volume * 100f)}%";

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

    void Update()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        bool pausePressed = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        switch (state)
        {
            case State.Countdown:
                int before = Mathf.CeilToInt(countdown - 1f);
                countdown -= Time.deltaTime;
                int now = Mathf.CeilToInt(countdown - 1f);
                count.text = now > 0 ? now.ToString() : "BONK!";
                if (now != before) count.rectTransform.localScale = Vector3.one * 1.4f;
                if (now != before && now > 0) Sfx.Beep();
                if (now <= 0)
                {
                    state = State.Playing;
                    Sfx.Go();
                }
                break;
            case State.Playing:
                Tick();
                if (pausePressed)
                {
                    state = State.Paused;
                    Time.timeScale = 0f;
                    mallet.Active = false;
                    Show(pause);
                }
                break;
            case State.Paused:
                if (pausePressed)
                {
                    mallet.Active = true;
                    Resume();
                }
                break;
        }
        if (state == State.Paused) mallet.Active = false;
        else if (state is State.Playing or State.Countdown) mallet.Active = true;

        if (state == State.Playing && countdown > -0.6f)
        {
            countdown -= Time.deltaTime;
            if (countdown <= -0.6f) count.text = "";
        }
        count.rectTransform.localScale = Vector3.Lerp(count.rectTransform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].age += Time.deltaTime;
            if (popups[i].age > 0.9f)
            {
                Destroy(popups[i].label.gameObject);
                popups.RemoveAt(i);
            }
            else UpdatePopup(popups[i]);
        }

        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.5f);
        shakeRoot.localPosition = camHome + (Vector3)(Random.insideUnitCircle * shake * 0.25f);
    }

    void Tick()
    {
        elapsed += Time.deltaTime;
        timeLeft -= Time.deltaTime;
        int shown = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
        timerLabel.text = shown.ToString();
        timerLabel.color = timeLeft <= 10f ? Ui.Coral : Color.white;
        if (timeLeft <= 10f && shown < lastTick && shown > 0)
        {
            lastTick = shown;
            Sfx.Tick();
            timerLabel.rectTransform.localScale = Vector3.one * 1.25f;
        }
        timerLabel.rectTransform.localScale = Vector3.Lerp(timerLabel.rectTransform.localScale, Vector3.one, Time.deltaTime * 8f);
        if (timeLeft <= 0f)
        {
            EndRound();
            return;
        }

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = Rules.SpawnInterval(elapsed) * Random.Range(0.8f, 1.2f);
        int active = 0;
        foreach (var c in critters) if (c.Busy) active++;
        if (active >= Rules.MaxActive(elapsed)) return;
        int pick = Random.Range(0, critters.Length);
        for (int i = 0; i < critters.Length && critters[pick].Busy; i++) pick = (pick + 1) % critters.Length;
        if (critters[pick].Busy) return;
        var kind = Rules.Roll(Random.value, elapsed);
        critters[pick].Show(kind, Rules.UpTime(elapsed) * (kind == CritterKind.Jelly ? 1.3f : 1f));
        Sfx.Pop();
        Fx.Sand(critters[pick].transform.position, 5);
    }
}
