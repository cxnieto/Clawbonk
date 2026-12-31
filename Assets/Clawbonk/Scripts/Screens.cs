using System;
using System.Linq;
using Bonk.Core;
using UnityEngine;
using UnityEngine.UI;

/// Every screen of the game. A page is built when it opens and thrown away when it closes.
public class Screens
{
    public readonly Ui ui = new();
    readonly Game game;
    readonly Sway logo;

    RectTransform page, hud, over;
    Action back;
    Image curtain, flash;
    Drum[] score;
    ComboBulb[] combo;
    BatteryIcon[] batteries;
    Dial dial;
    Text count, say, tag, goal;
    Image goalBar, bossBar;
    Image[] slips;
    readonly Image[] powers = new Image[6];
    float pop, said;
    int toy;
    bool sure, inPause;
    static bool? full;
    string shown;

    static Profile Me => Save.Me;
    static Color Soft => Ui.GreyDark;

    public Screens(Game game)
    {
        this.game = game;
        curtain = ui.Cover(ui.Root, Ui.Ink);
        curtain.gameObject.SetActive(false);
        ui.Root.gameObject.AddComponent<Ticker>().tick = Tick;
    }

    // ---- frame --------------------------------------------------------------------------------------

    void Tick()
    {
        if (curtain.gameObject.activeSelf) curtain.transform.SetAsLastSibling();
        if (!hud) return;
        float dt = Time.unscaledDeltaTime;
        count.rectTransform.localScale = Vector3.Lerp(count.rectTransform.localScale, Vector3.one, dt * 8f);
        flash.color = Ui.Fade(flash.color, Mathf.MoveTowards(flash.color.a, 0f, dt * 1.1f));
        if (said > 0f && (said -= dt) <= 0f) say.text = "";
        say.rectTransform.localScale = Vector3.Lerp(say.rectTransform.localScale, Vector3.one, dt * 9f);
    }

    public void Curtain(bool on) { curtain.gameObject.SetActive(on); curtain.color = Ui.Ink; }
    public void Back() => back?.Invoke();

    RectTransform Open(Action goBack, float dim = 0.62f)
    {
        if (page) UnityEngine.Object.Destroy(page.gameObject);
        if (over) UnityEngine.Object.Destroy(over.gameObject);
        page = ui.Screen("Page");
        back = goBack;
        shown = null;
        if (dim > 0f) ui.Cover(page, Ui.Fade(Ui.Ink, dim));
        return page;
    }

    void Focus(RectTransform screen, PushButton first)
    {
        var f = screen.gameObject.AddComponent<MenuFocus>();
        f.first = first.gameObject;
        if (UnityEngine.EventSystems.EventSystem.current) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    PushButton Red(Transform p, string text, Vector2 at, Action go, float w = 420f, float h = 112f, int size = 48) => ui.Button(p, text, at, Ui.Coral, Ui.CoralDark, () => go(), w, h, size);
    PushButton Blue(Transform p, string text, Vector2 at, Action go, float w = 420f, float h = 112f, int size = 48) => ui.Button(p, text, at, Ui.Teal, Ui.TealDark, () => go(), w, h, size);
    PushButton Grey(Transform p, string text, Vector2 at, Action go, float w = 420f, float h = 112f, int size = 48) => ui.Button(p, text, at, Ui.Grey, Ui.GreyDark, () => go(), w, h, size);
    PushButton Yellow(Transform p, string text, Vector2 at, Action go, float w = 420f, float h = 112f, int size = 48) => ui.Button(p, text, at, Ui.SunDark, new Color(0.62f, 0.4f, 0.03f), () => go(), w, h, size);

    /// Stars and tickets, always in the same corner.
    void Purse(Transform p)
    {
        var box = ui.Plastic(p, Ui.TopRight, new Vector2(-40f, 36f), new Vector2(470f, 92f), Ui.Ink, 40f).transform;
        ui.Stars(box, Ui.TopLeft, new Vector2(28f, 24f), 1, 46f, 1);
        ui.Label(box, Me.Stars + "/90", 40, Ui.TopLeft, new Vector2(84f, 22f), new Vector2(150f, 54f), Color.white, true, TextAnchor.MiddleLeft);
        var ticket = ui.Plastic(box, Ui.TopLeft, new Vector2(256f, 28f), new Vector2(58f, 38f), Ui.Sun, 8f);
        ui.Plastic(ticket.transform, Ui.TopLeft, new Vector2(14f, 6f), new Vector2(4f, 26f), Ui.SunDark, 0f);
        ui.Label(box, Me.tickets.ToString(), 40, Ui.TopLeft, new Vector2(326f, 22f), new Vector2(130f, 54f), Color.white, true, TextAnchor.MiddleLeft);
    }

    RectTransform Desk(string title, Action goBack)
    {
        bool turned = shown != title;
        var p = Open(goBack);
        shown = title;
        var desk = ui.Box(p, "Desk", Ui.Middle, Vector2.zero, new Vector2(1920f, 1080f));
        if (turned) desk.gameObject.AddComponent<PageIn>();
        var t = ui.Outlined(desk, title, 92, Ui.TopLeft, new Vector2(80f, 34f), Color.white);
        t.alignment = TextAnchor.MiddleLeft;
        Purse(p);
        return desk;
    }

    // ---- menu ---------------------------------------------------------------------------------------

    public void Title()
    {
        if (hud) UnityEngine.Object.Destroy(hud.gameObject);
        hud = null;
        sure = inPause = false;
        var p = Open(null, 0f);
        var left = ui.Box(p, "Left", Ui.Middle, new Vector2(-520f, 0f), new Vector2(800f, 1080f));
        left.gameObject.AddComponent<PageIn>();
        ui.Logo(left, new Vector2(40f, 60f), 720f).gameObject.AddComponent<Sway>();
        const float x = 70f, w = 322f;
        var play = Red(left, "PLAY", new Vector2(x, 350f), Campaign, 660f, 132f, 66);
        Blue(left, "ENDLESS", new Vector2(x, 494f), () => Toys("ENDLESS", "No clock. Five that get away cost a battery.", game.Endless, t => Me.endless[t] > 0 ? L.F("Best {0}", Me.endless[t]) : "", null), w, 100f, 40);
        Blue(left, "RHYTHM", new Vector2(x + 338f, 494f), () => Toys("RHYTHM", "Hit when the ring closes. It closes on the beat.", game.Rhythm, t => Me.rhythm[t] > 0 ? L.F("Best {0}", Me.rhythm[t]) : "", t => Me.rhythmStars[t]), w, 100f, 40);
        Blue(left, "TOY OF THE DAY", new Vector2(x, 604f), Daily, w, 100f, 40);
        Yellow(left, "MALLETS", new Vector2(x + 338f, 604f), Mallets, w, 100f, 40);
        Yellow(left, "PRIZES", new Vector2(x, 714f), Prizes, w, 100f, 40);
        Yellow(left, "TROPHIES", new Vector2(x + 338f, 714f), Trophies, w, 100f, 40);
        Grey(left, "HIGH SCORES", new Vector2(x, 824f), () => Label(-1), w, 100f, 40);
        Grey(left, "OPTIONS", new Vector2(x + 338f, 824f), () => Options(0), w, 100f, 40);
        Grey(left, "QUIT", new Vector2(x, 934f), game.Quit, w, 100f, 40);
        ui.Outlined(p, "A game by Christian Xavier Nieto", 26, Ui.BottomRight, new Vector2(-40f, -30f), Color.white, false).alignment = TextAnchor.MiddleRight;
        Purse(p);
        Focus(p, play);
    }

    void Home() => game.Menu();

    PushButton[] Tabs(Transform desk, Func<int, string> line, Func<int, int> stars, Action<int> pick)
    {
        var all = new PushButton[6];
        for (int i = 0; i < 6; i++)
        {
            int t = i;
            var card = game.Catalog.toys[t];
            bool open = Me.ToyOpen(t), on = t == toy;
            var b = ui.Tile(desk, card.title, new Vector2(80f + i * 296f, 170f), new Vector2(280f, 250f), on ? Ui.Sun : Ui.Cream, on ? Ui.SunDark : Ui.CreamDark, () => { if (open) pick(t); else Sfx.Tap(); });
            ui.Icon(b.Cap, card.models[0], Ui.Top, new Vector2(0f, 12f), 136f, !open);
            ui.Words(b.Cap, card.title, 38, new Vector2(12f, 144f), new Vector2(244f, 44f), Ui.Ink, TextAnchor.MiddleCenter, true);
            string s = open ? line(t) : "Finish the toy before";
            ui.Words(b.Cap, s, 25, new Vector2(12f, 186f), new Vector2(244f, 32f), Soft, TextAnchor.MiddleCenter);
            if (open && stars != null) ui.Stars(b.Cap, Ui.TopLeft, new Vector2(12f, 12f), stars(t), 30f);
            all[i] = b;
        }
        return all;
    }

    // ---- campaign -----------------------------------------------------------------------------------

    void Campaign()
    {
        for (int t = 5; t >= 0; t--) if (Me.ToyOpen(t)) { toy = t; break; }
        Rounds();
    }

    static int ToyStars(int t) { int n = 0; for (int i = 0; i < Plan.Rounds; i++) n += Me.stars[t * Plan.Rounds + i]; return n; }

    void Rounds()
    {
        var desk = Desk("TOYS", Home);
        Tabs(desk, t => L.F("{0} of 15 stars", ToyStars(t)), null, t => { toy = t; Rounds(); });
        var card = game.Catalog.toys[toy];
        ui.Words(desk, card.text, 36, new Vector2(84f, 434f), new Vector2(1750f, 50f), Color.white, TextAnchor.MiddleLeft);
        PushButton first = null;
        for (int i = 0; i < Plan.Rounds; i++)
        {
            int step = toy * Plan.Rounds + i;
            bool open = Me.Open(step), boss = i == 4;
            var b = ui.Tile(desk, "Round", new Vector2(80f + i * 356f, 500f), new Vector2(336f, 420f), boss ? Ui.Coral : Ui.Cream, boss ? Ui.CoralDark : Ui.CreamDark, () => { if (open) game.Campaign(step); else Sfx.Tap(); });
            var ink = boss ? Color.white : Ui.Ink;
            ui.Label(b.Cap, boss ? "THE BIG ONE" : L.F("ROUND {0}", i + 1), 30, Ui.Top, new Vector2(0f, 22f), new Vector2(300f, 40f), boss ? Ui.Sun : Soft);
            ui.Icon(b.Cap, boss ? Catalog.BossIcons[toy] : card.models[i % 4], Ui.Top, new Vector2(0f, 62f), 170f, !open);
            ui.Words(b.Cap, game.Catalog.RoundTitle(step), 36, new Vector2(14f, 234f), new Vector2(296f, 46f), ink, TextAnchor.MiddleCenter, true);
            if (open)
            {
                ui.Stars(b.Cap, Ui.Top, new Vector2(0f, 286f), Me.stars[step], 50f);
                ui.Label(b.Cap, Me.best[step] > 0 ? L.F("Best {0}", Me.best[step]) : boss ? "Beat it before the time runs out" : L.F("{0} for a star", card.Goals(i)[0]), 24, Ui.Top, new Vector2(0f, 344f), new Vector2(300f, 36f), boss ? Color.white : Soft, false);
            }
            else ui.Words(b.Cap, "Get a star in the round before", 24, new Vector2(20f, 296f), new Vector2(284f, 70f), boss ? Color.white : Soft, TextAnchor.MiddleCenter);
            if (open && (first == null || Me.stars[step] == 0)) first = b;
        }
        var home = Grey(desk, "BACK", new Vector2(80f, 950f), Home, 300f, 96f, 40);
        ui.Label(desk, L.F("Mallet: {0}", L.T(game.Catalog.mallets[Me.mallet].title)), 32, Ui.TopLeft, new Vector2(420f, 966f), new Vector2(900f, 60f), Color.white, false, TextAnchor.MiddleLeft);
        Focus(page, first ? first : home);
    }

    // ---- the other modes ----------------------------------------------------------------------------

    void Toys(string title, string text, Action<int> go, Func<int, string> line, Func<int, int> stars)
    {
        if (!Me.ToyOpen(toy)) toy = 0;
        var desk = Desk(title, Home);
        var tabs = Tabs(desk, line, stars, t => { toy = t; Toys(title, text, go, line, stars); });
        var card = game.Catalog.toys[toy];
        var panel = ui.Panel(desk, Ui.TopLeft, new Vector2(80f, 470f), new Vector2(1760f, 430f), Ui.Cream, Ui.CreamDark);
        ui.Label(panel, card.title, 72, Ui.TopLeft, new Vector2(60f, 50f), new Vector2(900f, 90f), Ui.Coral, true, TextAnchor.MiddleLeft);
        ui.Words(panel, text, 36, new Vector2(62f, 146f), new Vector2(860f, 100f), Ui.Ink);
        for (int i = 0; i < 4; i++)
        {
            ui.Icon(panel, card.models[i], Ui.TopLeft, new Vector2(960f + i * 195f, 60f), 180f);
            ui.Words(panel, card.names[i], 28, new Vector2(956f + i * 195f, 246f), new Vector2(188f, 70f), i == 3 ? Ui.CoralDark : Ui.Ink, TextAnchor.UpperCenter, true);
            ui.Words(panel, i == 3 ? "Leave it alone" : L.F("{0} points", Round.Worth[i]), 24, new Vector2(956f + i * 195f, 320f), new Vector2(188f, 34f), Soft, TextAnchor.MiddleCenter);
        }
        var start = Red(panel, "START", new Vector2(56f, 280f), () => go(toy), 460f, 120f, 56);
        Grey(desk, "BACK", new Vector2(80f, 950f), Home, 300f, 96f, 40);
        Focus(page, start);
    }

    void Daily()
    {
        var plan = Plan.Daily(Game.Today);
        var card = game.Catalog.toys[plan.toy];
        var desk = Desk("TOY OF THE DAY", Home);
        var panel = ui.Panel(desk, Ui.Top, new Vector2(0f, 200f), new Vector2(1300f, 660f), Ui.Cream, Ui.CreamDark);
        ui.Icon(panel, card.models[0], Ui.TopLeft, new Vector2(70f, 90f), 400f);
        ui.Label(panel, card.title, 84, Ui.TopLeft, new Vector2(540f, 80f), new Vector2(700f, 100f), Ui.Coral, true, TextAnchor.MiddleLeft);
        ui.Words(panel, L.T("Sixty seconds, the same for everybody.") + "\n" + L.F("Today: {0}", L.T(Traits[(int)plan.trait])), 36, new Vector2(544f, 196f), new Vector2(690f, 130f), Ui.Ink);
        ui.Words(panel, "Best today", 32, new Vector2(544f, 346f), new Vector2(400f, 44f), Soft);
        ui.Label(panel, Me.dailyDay == Game.Today ? Me.dailyBest.ToString() : "0", 72, Ui.TopLeft, new Vector2(540f, 388f), new Vector2(500f, 86f), Ui.Ink, true, TextAnchor.MiddleLeft);
        var start = Red(panel, "START", new Vector2(540f, 500f), game.Daily, 460f, 120f, 56);
        Grey(desk, "BACK", new Vector2(80f, 950f), Home, 300f, 96f, 40);
        Focus(page, start);
    }

    static readonly string[] Traits = { "nothing strange", "the ones that get away come up in another hole", "they come in pairs", "they are in a hurry", "they hop to the next hole", "they hide when the mallet is near" };

    // ---- the shop -----------------------------------------------------------------------------------

    void Mallets()
    {
        var desk = Desk("MALLETS", Home);
        PushButton first = null;
        for (int i = 0; i < 8; i++)
        {
            int m = i;
            var card = game.Catalog.mallets[m];
            bool own = Me.Owns(m), on = Me.mallet == m;
            var b = ui.Tile(desk, card.title, new Vector2(80f + i % 4 * 446f, 170f + i / 4 * 388f), new Vector2(426f, 372f), on ? Ui.Sun : Ui.Cream, on ? Ui.SunDark : Ui.CreamDark, () =>
            {
                if (own) Me.mallet = m;
                else if (!Me.BuyMallet(m)) { Sfx.Zap(); return; }
                else { Sfx.Cash(); Feats.Check(Me); }
                Save.Write();
                Mallets();
            });
            ui.Icon(b.Cap, card.icon, Ui.Top, new Vector2(0f, 14f), 170f);
            ui.Words(b.Cap, card.title, 38, new Vector2(16f, 188f), new Vector2(382f, 46f), Ui.Ink, TextAnchor.MiddleCenter, true);
            ui.Words(b.Cap, card.text, 26, new Vector2(24f, 234f), new Vector2(366f, 62f), Soft, TextAnchor.UpperCenter);
            ui.Label(b.Cap, on ? L.T("IN YOUR HAND") : own ? L.T("TAKE IT") : L.F("{0} tickets", Shop.Mallets[m]), 32, Ui.Top, new Vector2(0f, 298f), new Vector2(380f, 40f), on ? Ui.CoralDark : own ? Ui.TealDark : Me.tickets >= Shop.Mallets[m] ? Ui.Coral : Soft);
            if (on || first == null) first = b;
        }
        Grey(desk, "BACK", new Vector2(80f, 960f), Home, 300f, 96f, 40);
        Focus(page, first);
    }

    void Prizes() => Shelf(0);

    void Shelf(int pick)
    {
        var desk = Desk("PRIZES", Home);
        ui.Label(desk, Me.Prizes + "/30", 54, Ui.TopLeft, new Vector2(520f, 58f), new Vector2(300f, 70f), Ui.Sun, true, TextAnchor.MiddleLeft);
        PushButton first = null;
        for (int row = 0; row < 3; row++) ui.Plastic(desk, Ui.TopLeft, new Vector2(66f, 366f + row * 252f), new Vector2(1300f, 26f), Ui.SunDark, 10f);
        for (int i = 0; i < 30; i++)
        {
            int p = i;
            bool mine = Me.HasPrize(p), seen = mine || Me.CanWant(p);
            var b = ui.Tile(desk, "Prize", new Vector2(78f + i % 10 * 128f, 176f + i / 10 * 252f), new Vector2(122f, 196f), p == pick ? Ui.Sun : mine ? Ui.Cream : Ui.Fade(Ui.Grey, 1f), p == pick ? Ui.SunDark : mine ? Ui.CreamDark : Ui.GreyDark, () => Shelf(p));
            ui.Icon(b.Cap, game.Catalog.PrizeIcon(p), Ui.Top, new Vector2(0f, 26f), 104f, !seen);
            if (!mine && seen) ui.Label(b.Cap, Shop.Prize(p).ToString(), 28, Ui.Top, new Vector2(0f, 130f), new Vector2(110f, 36f), Color.white);
            if (p == pick) first = b;
        }
        bool has = Me.HasPrize(pick), can = Me.CanWant(pick);
        var card = ui.Panel(desk, Ui.TopLeft, new Vector2(1420f, 176f), new Vector2(420f, 716f), Ui.Cream, Ui.CreamDark);
        ui.Icon(card, game.Catalog.PrizeIcon(pick), Ui.Top, new Vector2(0f, 40f), 300f, !has && !can);
        ui.Words(card, has || can ? game.Catalog.PrizeName(pick) : "???", 46, new Vector2(20f, 356f), new Vector2(380f, 60f), Ui.Coral, TextAnchor.MiddleCenter, true);
        ui.Words(card, has ? pick < 24 ? L.F("Bonked {0} times", Me.bonked[pick]) : L.F("Beaten {0} times", Me.bosses[pick - 24]) : can ? "Take it home for your shelf" : pick < 24 ? "Bonk one to know what it is" : "Beat it to win it", 30, new Vector2(30f, 424f), new Vector2(360f, 90f), Soft, TextAnchor.UpperCenter);
        if (!has && can) Red(card, L.F("{0} TICKETS", Shop.Prize(pick)), new Vector2(40f, 560f), () => { if (Me.BuyPrize(pick)) { Sfx.Cash(); Feats.Check(Me); Save.Write(); Shelf(pick); } else Sfx.Zap(); }, 340f, 110f, 40);
        Grey(desk, "BACK", new Vector2(80f, 950f), Home, 300f, 96f, 40);
        Focus(page, first);
    }

    // ---- trophies, names and options ----------------------------------------------------------------

    void Trophies()
    {
        var desk = Desk("TROPHIES", Home);
        ui.Label(desk, Me.feats.Count + "/30", 54, Ui.TopLeft, new Vector2(620f, 58f), new Vector2(300f, 70f), Ui.Sun, true, TextAnchor.MiddleLeft);
        for (int i = 0; i < Feats.All.Length; i++)
        {
            var f = Feats.All[i];
            bool won = Me.feats.Contains(i);
            var row = ui.Plastic(desk, Ui.TopLeft, new Vector2(80f + i % 3 * 592f, 164f + i / 3 * 77f), new Vector2(576f, 69f), won ? Ui.Cream : Ui.Fade(Ui.Ink, 0.62f), 18f).transform;
            ui.Stars(row, Ui.TopLeft, new Vector2(14f, 12f), won ? 1 : 0, 44f, 1);
            ui.Words(row, f.Name, 29, new Vector2(72f, 5f), new Vector2(390f, 34f), won ? Ui.Ink : Color.white, TextAnchor.MiddleLeft, true);
            ui.Words(row, f.Text, 22, new Vector2(72f, 37f), new Vector2(480f, 28f), won ? Soft : Ui.Fade(Color.white, 0.85f), TextAnchor.MiddleLeft);
            if (!won) ui.Label(row, Mathf.Min(f.Now(Me), f.Goal) + "/" + f.Goal, 24, Ui.TopRight, new Vector2(-16f, 4f), new Vector2(150f, 32f), Ui.Sun, true, TextAnchor.MiddleRight);
        }
        ui.Label(desk, L.F("{0} rounds, {1} bonks, {2}% on target.", Me.rounds, Me.hits, Me.swings == 0 ? 0 : 100 * Me.hits / Me.swings), 30, Ui.TopRight, new Vector2(-84f, 968f), new Vector2(1100f, 50f), Color.white, false, TextAnchor.MiddleRight);
        Focus(page, Grey(desk, "BACK", new Vector2(80f, 950f), Home, 300f, 96f, 40));
    }

    /// The seven best of Endless, signed on the label of the toy.
    void Label(int lit)
    {
        var desk = Desk("HIGH SCORES", Home);
        var table = Save.Table;
        var card = ui.Panel(desk, Ui.Top, new Vector2(0f, 170f), new Vector2(900f, 740f), Ui.Cream, Ui.CreamDark);
        ui.Words(card, "The best seven of Endless", 32, new Vector2(50f, 36f), new Vector2(800f, 46f), Soft, TextAnchor.MiddleCenter);
        for (int i = 0; i < HighScores.Size; i++)
        {
            bool used = i < table.Entries.Count;
            var row = ui.Plastic(card, Ui.TopLeft, new Vector2(50f, 96f + i * 88f), new Vector2(800f, 76f), i == lit ? Ui.Sun : Ui.Fade(Ui.CreamDark, 0.55f), 20f).transform;
            ui.Label(row, (i + 1).ToString(), 44, Ui.TopLeft, new Vector2(20f, 6f), new Vector2(60f, 70f), Ui.Ink);
            ui.Label(row, used ? table.Entries[i].Name : "---", 44, Ui.TopLeft, new Vector2(130f, 6f), new Vector2(260f, 70f), Ui.Ink, true, TextAnchor.MiddleLeft);
            ui.Label(row, used ? table.Entries[i].Score.ToString() : "", 44, Ui.TopRight, new Vector2(-30f, 6f), new Vector2(300f, 70f), Ui.CoralDark, true, TextAnchor.MiddleRight);
        }
        Focus(page, Grey(desk, "BACK", new Vector2(80f, 950f), Home, 300f, 96f, 40));
    }

    void Options(int at)
    {
        void Close() { PlayerPrefs.Save(); sure = false; if (!inPause) { Home(); return; } UnityEngine.Object.Destroy(page.gameObject); page = null; hud.gameObject.SetActive(true); Pause(); }
        if (inPause) hud.gameObject.SetActive(false);
        var desk = Desk("OPTIONS", Close);
        full ??= Screen.fullScreen;
        var rows = new System.Collections.Generic.List<PushButton>();
        void Row(string name, string value, Action go)
        {
            int i = rows.Count;
            var b = ui.Tile(desk, name, new Vector2(460f, 164f + i * 84f), new Vector2(1000f, 80f), Ui.Cream, Ui.CreamDark, () => { if (name != "Erase progress") sure = false; go(); Options(i); });
            ui.Label(b.Cap, name, 36, Ui.TopLeft, new Vector2(36f, 7f), new Vector2(640f, 54f), Ui.Ink, true, TextAnchor.MiddleLeft);
            ui.Label(b.Cap, value, 36, Ui.TopRight, new Vector2(-36f, 7f), new Vector2(400f, 54f), Ui.CoralDark, true, TextAnchor.MiddleRight);
            rows.Add(b);
        }
        float Step(float v) => v > 0.95f ? 0f : Mathf.Round((v + 0.1f) * 10f) / 10f;
        Row("Music", Mathf.RoundToInt(Save.Music * 100f) + "%", () => { Save.Music = Step(Save.Music); Sfx.Levels(); });
        Row("Sound", Mathf.RoundToInt(Save.Sound * 100f) + "%", () => { Save.Sound = Step(Save.Sound); Sfx.Levels(); });
        Row("Camera shake", Save.Shake ? "On" : "Off", () => Save.Shake = !Save.Shake);
        Row("Flash when zapped", Save.Flash ? "On" : "Off", () => Save.Flash = !Save.Flash);
        Row("Vibration", Save.Vibration ? "On" : "Off", () => { Save.Vibration = !Save.Vibration; Controls.Rumble(0.4f, 0.6f, 0.15f); });
        Row("Language", L.Spanish ? "Español" : "English", () => L.Spanish = !L.Spanish);
        Row("Full screen", full.Value ? "On" : "Off", () => { full = !full; Fill(full.Value); });
        Row("Vertical sync", Save.Sync ? "On" : "Off", () => Save.Sync = !Save.Sync);
        if (!inPause) Row("Erase progress", sure ? "Sure?" : "", () => { if (sure) Save.Clear(); sure = !sure; });
        Grey(desk, "BACK", new Vector2(80f, 950f), Close, 300f, 96f, 40);
        Focus(page, rows[at]);
    }

    static void Fill(bool on)
    {
        var r = Screen.currentResolution;
        if (on) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(r.width * 3 / 4, r.height * 3 / 4, FullScreenMode.Windowed);
    }

    // ---- playing ------------------------------------------------------------------------------------

    public void Play()
    {
        if (page) UnityEngine.Object.Destroy(page.gameObject);
        if (over) UnityEngine.Object.Destroy(over.gameObject);
        if (hud) UnityEngine.Object.Destroy(hud.gameObject);
        var r = game.Round;
        hud = ui.Screen("Hud");
        back = null;
        inPause = false;
        var panel = ui.Panel(hud, Ui.TopLeft, new Vector2(40f, 36f), new Vector2(470f, 150f), Ui.Coral, Ui.CoralDark);
        score = ui.Counter(panel, new Vector2(39f, 34f), 5);
        Drum.Show(score, 0, true);
        var times = ui.Panel(hud, Ui.TopRight, new Vector2(-40f, 36f), new Vector2(390f, 150f), Ui.Teal, Ui.TealDark);
        combo = Enumerable.Range(0, 4).Select(i => ui.Bulb(times, new Vector2(18f + i * 90f, 42f), i + 1)).ToArray();
        batteries = Enumerable.Range(0, r.most).Select(i => ui.Battery(hud, new Vector2(56f + i * 96f, 52f))).ToArray();
        dial = ui.Dial(hud);
        count = ui.Outlined(hud, "", 260, Ui.Middle, new Vector2(0f, -20f), Color.white);
        say = ui.Outlined(hud, "", 110, Ui.Middle, new Vector2(0f, -200f), Ui.Sun);
        flash = ui.Cover(hud, Color.clear);
        flash.raycastTarget = false;
        tag = ui.Outlined(hud, "", 30, Ui.TopRight, new Vector2(-40f, 214f), Color.white);
        tag.alignment = TextAnchor.MiddleRight;
        tag.text = game.Plan.mode switch { Mode.Campaign => L.T(game.Catalog.RoundTitle(game.Plan.step)), Mode.Endless => L.T("ENDLESS"), Mode.Rhythm => L.T("RHYTHM"), _ => L.T("TOY OF THE DAY") };
        goalBar = bossBar = null;
        goal = null;
        slips = null;
        if (r.Boss)
        {
            var bar = ui.Box(hud, "Boss", Ui.Top, new Vector2(0f, 262f), new Vector2(760f, 46f));
            ui.Plastic(bar, Ui.TopLeft, Vector2.zero, bar.sizeDelta, Ui.Ink, 20f);
            ui.Plastic(bar, Ui.TopLeft, new Vector2(7f, 7f), new Vector2(746f, 32f), Ui.GreyDark, 14f);
            bossBar = ui.Plastic(bar, Ui.TopLeft, new Vector2(7f, 7f), new Vector2(746f, 32f), Ui.Coral, 14f);
            ui.Icon(bar, Catalog.BossIcons[game.Plan.boss], Ui.TopLeft, new Vector2(-104f, -38f), 120f);
            var name = ui.Outlined(bar, L.T(Bosses.All[game.Plan.boss].name), 28, Ui.Middle, Vector2.zero, Color.white);
            name.alignment = TextAnchor.MiddleCenter;
            // the boss is named on its own bar, so the corner does not say it again
            if (game.Plan.mode == Mode.Campaign) tag.text = "";
        }
        else if (game.Plan.mode == Mode.Campaign)
        {
            var bar = ui.Box(hud, "Goal", Ui.TopLeft, new Vector2(48f, 226f), new Vector2(454f, 30f));
            ui.Plastic(bar, Ui.TopLeft, Vector2.zero, bar.sizeDelta, Ui.Ink, 14f);
            goalBar = ui.Plastic(bar, Ui.TopLeft, new Vector2(5f, 5f), new Vector2(444f, 20f), Ui.Sun, 9f);
            goal = ui.Outlined(hud, "", 28, Ui.TopLeft, new Vector2(48f, 258f), Color.white, false);
            goal.alignment = TextAnchor.MiddleLeft;
        }
        else if (game.Plan.mode == Mode.Endless)
        {
            slips = Enumerable.Range(0, Round.Slips).Select(i => ui.Disc(hud, Ui.BottomLeft, new Vector2(56f + i * 40f, -204f), new Vector2(30f, 30f), Ui.Ink)).ToArray();
        }
        string[] icon = { null, "PowerFreeze", "PowerDouble", "PowerWide" };
        for (int i = 1; i < 4; i++) { powers[i] = ui.Icon(hud, icon[i], Ui.BottomRight, new Vector2(-50f - (i - 1) * 130f, -40f), 120f); powers[i].type = Image.Type.Filled; powers[i].fillMethod = Image.FillMethod.Radial360; }
        Hud();
    }

    public void Hud()
    {
        var r = game.Round;
        if (r == null || !hud) return;
        Drum.Show(score, r.score);
        for (int i = 0; i < 4; i++) combo[i].Set(i < r.Times);
        for (int i = 0; i < batteries.Length; i++) batteries[i].Set(i < r.batteries);
        if (game.Plan.mode == Mode.Endless) dial.Level(r.level, r.elapsed / 20f % 1f);
        else dial.Set(r.clock, game.Plan.seconds);
        for (int i = 1; i < 4; i++) { powers[i].gameObject.SetActive(r.left[i] > 0f); powers[i].fillAmount = r.left[i] / (i == 1 ? 5f : 8f); }
        if (bossBar) bossBar.rectTransform.sizeDelta = new Vector2(Mathf.Max(28f, 746f * r.health / r.healthMax), 32f);
        if (goalBar)
        {
            int s = r.Stars, from = s == 0 ? 0 : game.Plan.goals[s - 1], to = s == 3 ? from + 1 : game.Plan.goals[s];
            goalBar.rectTransform.sizeDelta = new Vector2(Mathf.Max(20f, 444f * (s == 3 ? 1f : (r.score - from) / (float)(to - from))), 20f);
            goal.text = s == 3 ? L.T("Three stars!") : L.F("Star {0} at {1}", s + 1, to);
        }
        if (slips != null) for (int i = 0; i < slips.Length; i++) slips[i].color = i < r.slips ? Ui.Coral : Ui.Fade(Ui.Ink, 0.7f);
        var bulbs = Toybox.Here.Bulbs;
        int full = r.StepSize * 3;
        if (r.batteries == 0) bulbs.Dark(); else bulbs.Meter(Mathf.CeilToInt((float)bulbs.Count * Mathf.Min(r.streak, full) / full));
    }

    public void Count(string text)
    {
        if (count.text == text) return;
        count.text = text;
        count.rectTransform.localScale = Vector3.one * 1.5f;
    }

    public void Say(string text) { say.text = text; said = 1.4f; say.rectTransform.localScale = Vector3.one * 1.6f; }
    public void Flash(Color c) { if (Save.Flash) flash.color = Ui.Fade(c, 0.5f); }

    public Text Pop(string text, Color color)
    {
        var label = ui.Outlined(hud ? hud : ui.Root, text, 60, Ui.BottomLeft, Vector2.zero, color);
        label.rectTransform.pivot = Ui.Middle;
        return label;
    }

    public void Pause()
    {
        if (over) UnityEngine.Object.Destroy(over.gameObject);
        inPause = true;
        back = game.Resume;
        over = ui.Screen("Pause");
        ui.Cover(over, Ui.Fade(Ui.Ink, 0.6f));
        var card = ui.Panel(over, Ui.Middle, Vector2.zero, new Vector2(600f, 730f), Ui.Cream, Ui.CreamDark);
        card.gameObject.AddComponent<PageIn>();
        ui.Label(card, "PAUSED", 96, Ui.Top, new Vector2(0f, 56f), new Vector2(600f, 130f), Ui.Ink);
        var first = Red(card, "RESUME", new Vector2(90f, 196f), game.Resume);
        Blue(card, "OPTIONS", new Vector2(90f, 324f), () => Options(0));
        Blue(card, "RESTART", new Vector2(90f, 452f), game.Again);
        Grey(card, "MENU", new Vector2(90f, 580f), game.Menu);
        Focus(over, first);
    }

    public void Resume() { if (over) UnityEngine.Object.Destroy(over.gameObject); }

    // ---- results ------------------------------------------------------------------------------------

    public void Results()
    {
        if (hud) UnityEngine.Object.Destroy(hud.gameObject);
        hud = null;
        var r = game.Round;
        var plan = game.Plan;
        var p = Open(null, 0.5f);
        inPause = false;
        bool sign = plan.mode == Mode.Endless && Save.Table.Qualifies(r.score);
        float tall = sign ? 900f : plan.mode is Mode.Campaign or Mode.Rhythm ? 720f : 560f;
        var card = ui.Panel(p, Ui.Middle, new Vector2(-230f, -10f), new Vector2(1000f, tall), Ui.Cream, Ui.CreamDark);
        string title = r.batteries <= 0 ? "OUT OF JUICE!" : r.Boss ? r.health <= 0 ? "BIG BONK!" : "IT GOT AWAY!" : plan.mode == Mode.Rhythm ? "ENCORE!" : "TIME'S UP!";
        card.gameObject.AddComponent<PageIn>().seconds = 0.35f;
        ui.Label(card, title, 96, Ui.Top, new Vector2(0f, 46f), new Vector2(960f, 120f), Ui.Coral);
        var drums = ui.Counter(card, new Vector2(304f, 180f), 5);
        Drum.Show(drums, 0, true);
        Drum.Show(drums, r.score);
        int stars = plan.mode == Mode.Campaign ? r.Stars : plan.mode == Mode.Rhythm ? Profile.RhythmStars(r) : -1;
        float y = 312f;
        if (stars >= 0)
        {
            ui.Stars(card, Ui.Top, new Vector2(0f, y), 0, 100f);
            for (int i = 0; i < stars; i++)
            {
                var won = ui.Star(card, new Vector2((i - 1) * 105f, y), 100f).gameObject.AddComponent<Stamp>();
                won.after = 0.6f + i * 0.35f;
                won.landed = Sfx.Gold;
            }
            y += 118f;
        }
        var best = ui.Label(card, game.Record ? "NEW BEST!" : "", 48, Ui.Top, new Vector2(0f, y), new Vector2(900f, 60f), Ui.SunDark).gameObject.AddComponent<Stamp>();
        best.after = 0.6f + Mathf.Max(0, stars) * 0.35f;
        if (game.Record) best.landed = Sfx.Power;
        y += 62f;
        string stats = plan.mode == Mode.Rhythm ? L.F("{0} perfect     {1} good     {2} notes", r.perfect, r.good, r.Notes) : L.F("{0} bonks     {1}% on target     best streak {2}", r.hits, HitRate(r), r.bestStreak);
        ui.Words(card, stats, 32, new Vector2(40f, y), new Vector2(920f, 44f), Soft, TextAnchor.MiddleCenter);
        y += 50f;
        ui.Words(card, L.F("+{0} tickets", game.Paid), 38, new Vector2(40f, y), new Vector2(920f, 50f), Ui.TealDark, TextAnchor.MiddleCenter, true);
        y += 56f;
        if (stars == 0) ui.Words(card, r.Boss ? r.guards > 0 || Bosses.All[plan.boss].guards > 0 ? "Hit its helpers first, then the big one" : "Watch where it comes up next" : plan.mode == Mode.Campaign ? L.F("{0} points for a star", plan.goals[0]) : "Hit when the ring closes", 32, new Vector2(40f, y), new Vector2(920f, 46f), Ui.Ink, TextAnchor.MiddleCenter);

        var table = Save.Table;
        PushButton first;
        if (!sign) back = game.Menu;
        var side = ui.Box(p, "Side", Ui.Middle, new Vector2(530f, -10f), new Vector2(420f, tall));
        side.gameObject.AddComponent<PageIn>().seconds = 0.35f;
        if (sign)
        {
            ui.Words(card, "New high score! Sign the label", 38, new Vector2(40f, 500f), new Vector2(920f, 50f), Ui.Ink, TextAnchor.MiddleCenter);
            string name = HighScores.Clean(Save.Name);
            var wheels = Enumerable.Range(0, 3).Select(i => { var w = ui.Wheel(card, new Vector2(275f + i * 160f, 560f)); w.Letter = name[i]; return w; }).ToArray();
            void Done(Action then) { Save.Name = string.Concat(wheels.Select(w => w.Letter)); int place = table.Add(Save.Name, r.score); Save.Sign(table); then?.Invoke(); if (then == null) { game.Menu(); Label(place); } }
            first = Red(side, "SIGN", new Vector2(0f, 60f), () => Done(null));
            Blue(side, "PLAY AGAIN", new Vector2(0f, 188f), () => Done(game.Again));
            Focus(page, first);
            page.GetComponent<MenuFocus>().first = wheels[0].gameObject;
            for (int i = 0; i < 3; i++) wheels[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? wheels[i - 1] : null, selectOnRight = i < 2 ? wheels[i + 1] : first };
        }
        else
        {
            float b = 60f;
            first = null;
            if (plan.mode == Mode.Campaign && plan.step + 1 < Plan.Total && Me.Open(plan.step + 1)) { first = Red(side, "NEXT ROUND", new Vector2(0f, b), game.Next); b += 128f; }
            var again = (first ? (Func<Transform, string, Vector2, Action, float, float, int, PushButton>)Blue : Red)(side, "PLAY AGAIN", new Vector2(0f, b), game.Again, 420f, 112f, 48);
            b += 128f;
            first = first ? first : again;
            if (plan.mode == Mode.Campaign) { Blue(side, "TOYS", new Vector2(0f, b), () => { int t = plan.toy; game.Menu(); toy = t; Rounds(); }); b += 128f; }
            Grey(side, "MENU", new Vector2(0f, b), game.Menu);
            Focus(page, first);
        }
        side.GetComponent<PageIn>().focus = sign ? page.GetComponent<MenuFocus>().first : first.gameObject;
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        for (int i = 0; i < Mathf.Min(3, game.Fresh.Count); i++)
        {
            var row = ui.Plastic(side, Ui.TopLeft, new Vector2(0f, 584f + i * 76f), new Vector2(420f, 68f), Ui.Cream, 18f).transform;
            ui.Stars(row, Ui.TopLeft, new Vector2(14f, 12f), 1, 44f, 1);
            ui.Words(row, Feats.All[game.Fresh[i]].Name, 30, new Vector2(72f, 10f), new Vector2(330f, 48f), Ui.Ink, TextAnchor.MiddleLeft, true);
        }
        if (stars != 0) Sfx.Fanfare();
    }

    static int HitRate(Round r) => r.swings == 0 ? 0 : 100 * r.landed / r.swings;

#if UNITY_EDITOR
    public void Test(string p)
    {
        switch (p)
        {
            case "title": Title(); break;
            case "endless": Toys("ENDLESS", "No clock. Five that get away cost a battery.", game.Endless, t => "", null); break;
            case "rhythm": Toys("RHYTHM", "Hit when the ring closes. It closes on the beat.", game.Rhythm, t => "", t => Me.rhythmStars[t]); break;
            case "daily": Daily(); break;
            case "mallets": Mallets(); break;
            case "prizes": Shelf(5); break;
            case "trophies": Trophies(); break;
            case "scores": Label(0); break;
            case "options": Options(0); break;
            default: toy = int.Parse(p); Rounds(); break;
        }
    }
#endif
}
