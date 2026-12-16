using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Screens
{
    public class Actions
    {
        public UnityAction play, scores, volume, quit, resume, menu, sign, retry;
    }

    public readonly Ui ui = new();
    public readonly RectTransform menu, hud, pause, results, scores;
    public readonly Text volume, best, count, resultTitle, resultRank, resultStats, resultLine;
    public readonly Drum[] score, resultScore;
    public readonly BatteryIcon[] batteries = new BatteryIcon[Rules.Batteries];
    public readonly ComboBulb[] combo = new ComboBulb[Rules.MaxMultiplier];
    public readonly Clock clock;
    public readonly LetterWheel[] wheels = new LetterWheel[3];
    public readonly Image flash;
    public readonly MenuFocus resultFocus;
    public readonly PushButton done, retry;

    readonly Image[] rows = new Image[HighScores.Size];
    readonly Text[] names = new Text[HighScores.Size], points = new Text[HighScores.Size];

    public Screens(Actions act)
    {
        menu = ui.Screen("Menu");
        var left = ui.Box(menu, "Left", Middle, new Vector2(-520f, 0f), new Vector2(800f, 1080f));
        ui.Logo(left, new Vector2(0f, 96f), 800f).gameObject.AddComponent<Sway>();
        ui.Outlined(left, "Bonk the crabs, spare the jellies", 38, Ui.Top, new Vector2(0f, 302f), Color.white, false);
        var play = ui.Button(left, "PLAY", new Vector2(190f, 390f), Ui.Coral, Ui.CoralDark, act.play);
        ui.Button(left, "HIGH SCORES", new Vector2(190f, 524f), Ui.Teal, Ui.TealDark, act.scores);
        volume = ui.Button(left, "VOLUME", new Vector2(190f, 658f), Ui.Grey, Ui.GreyDark, act.volume).label;
        ui.Button(left, "QUIT", new Vector2(190f, 792f), Ui.Grey, Ui.GreyDark, act.quit);
        best = ui.Outlined(left, "", 40, Ui.Top, new Vector2(0f, 926f), Ui.Sun);
        Focus(menu, play);

        hud = ui.Screen("Hud");
        var scorePanel = ui.Panel(hud, Ui.TopLeft, new Vector2(40f, 36f), new Vector2(390f, 150f), Ui.Coral, Ui.CoralDark);
        score = ui.Counter(scorePanel, new Vector2(39f, 34f), 4);
        var comboPanel = ui.Panel(hud, Ui.TopRight, new Vector2(-40f, 36f), new Vector2(390f, 150f), Ui.Teal, Ui.TealDark);
        for (int i = 0; i < combo.Length; i++) combo[i] = ui.Bulb(comboPanel, new Vector2(18f + i * 90f, 42f), i + 1);
        for (int i = 0; i < batteries.Length; i++) batteries[i] = ui.Battery(hud, new Vector2(56f + i * 96f, 52f));
        clock = ui.Clock(hud);
        count = ui.Outlined(hud, "", 260, Middle, new Vector2(0f, -20f), Color.white);
        flash = ui.Cover(hud, Color.clear);
        flash.raycastTarget = false;

        pause = ui.Screen("Pause");
        ui.Cover(pause, Ui.Fade(Ui.Ink, 0.6f));
        var paused = ui.Panel(pause, Middle, Vector2.zero, new Vector2(600f, 600f), Ui.Cream, Ui.CreamDark);
        ui.Label(paused, "PAUSED", 96, Ui.Top, new Vector2(0f, 56f), new Vector2(600f, 130f), Ui.Ink);
        var resume = ui.Button(paused, "RESUME", new Vector2(90f, 196f), Ui.Coral, Ui.CoralDark, act.resume);
        ui.Button(paused, "RESTART", new Vector2(90f, 324f), Ui.Teal, Ui.TealDark, act.play);
        ui.Button(paused, "MENU", new Vector2(90f, 452f), Ui.Grey, Ui.GreyDark, act.menu);
        Focus(pause, resume);

        results = ui.Screen("Results");
        ui.Cover(results, Ui.Fade(Ui.Ink, 0.45f));
        var card = ui.Panel(results, Middle, new Vector2(0f, -10f), new Vector2(1000f, 900f), Ui.Cream, Ui.CreamDark);
        resultTitle = ui.Label(card, "", 96, Ui.Top, new Vector2(0f, 50f), new Vector2(1000f, 120f), Ui.Coral);
        resultScore = ui.Counter(card, new Vector2(344f, 186f), 4);
        resultRank = ui.Label(card, "", 54, Ui.Top, new Vector2(0f, 312f), new Vector2(1000f, 70f), Ui.Ink);
        resultStats = ui.Label(card, "", 32, Ui.Top, new Vector2(0f, 382f), new Vector2(1000f, 44f), Ui.GreyDark, false);
        resultLine = ui.Label(card, "", 38, Ui.Top, new Vector2(0f, 446f), new Vector2(1000f, 50f), Ui.Ink, false);
        for (int i = 0; i < wheels.Length; i++) wheels[i] = ui.Wheel(card, new Vector2(275f + i * 160f, 515f));
        done = ui.Button(card, "DONE", new Vector2(55f, 752f), Ui.Coral, Ui.CoralDark, act.sign);
        retry = ui.Button(card, "PLAY AGAIN", new Vector2(525f, 752f), Ui.Teal, Ui.TealDark, act.retry);
        for (int i = 0; i < wheels.Length; i++)
            wheels[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? wheels[i - 1] : null,
                selectOnRight = i < wheels.Length - 1 ? wheels[i + 1] : done
            };
        done.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = wheels[0], selectOnRight = retry };
        retry.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = wheels[2], selectOnLeft = done };
        resultFocus = Focus(results, done);

        scores = ui.Screen("High scores");
        ui.Cover(scores, Ui.Fade(Ui.Ink, 0.45f));
        var label = ui.Panel(scores, Middle, new Vector2(0f, -10f), new Vector2(800f, 900f), Ui.Cream, Ui.CreamDark);
        ui.Label(label, "HIGH SCORES", 84, Ui.Top, new Vector2(0f, 44f), new Vector2(800f, 110f), Ui.Coral);
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = ui.Plastic(label, Ui.TopLeft, new Vector2(50f, 166f + i * 81f), new Vector2(700f, 70f), Ui.Sun, 20f);
            var row = rows[i].transform;
            ui.Label(row, (i + 1).ToString(), 42, Ui.TopLeft, new Vector2(20f, 3f), new Vector2(60f, 70f), Ui.Ink);
            names[i] = ui.Label(row, "", 42, Ui.TopLeft, new Vector2(120f, 3f), new Vector2(260f, 70f), Ui.Ink, true, TextAnchor.MiddleLeft);
            points[i] = ui.Label(row, "", 42, Ui.TopRight, new Vector2(-30f, 3f), new Vector2(260f, 70f), Ui.CoralDark, true, TextAnchor.MiddleRight);
        }
        Focus(scores, ui.Button(label, "BACK", new Vector2(190f, 756f), Ui.Grey, Ui.GreyDark, act.menu));
    }

    static Vector2 Middle => Ui.Middle;

    static MenuFocus Focus(RectTransform screen, PushButton first)
    {
        screen.gameObject.SetActive(false);
        var focus = screen.gameObject.AddComponent<MenuFocus>();
        focus.first = first.gameObject;
        return focus;
    }

    public void Show(RectTransform screen)
    {
        foreach (var s in new[] { menu, hud, pause, results, scores }) s.gameObject.SetActive(s == screen || s == hud && screen == pause);
    }

    public void ShowSigning(bool signing)
    {
        foreach (var w in wheels) w.gameObject.SetActive(signing);
        done.label.text = signing ? "DONE" : "MENU";
        resultFocus.first = signing ? wheels[0].gameObject : retry.gameObject;
    }

    public void ShowTable(HighScores table, int highlight)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            bool used = i < table.Entries.Count;
            rows[i].color = i == highlight ? Ui.Sun : Ui.Fade(Ui.CreamDark, 0.55f);
            names[i].text = used ? table.Entries[i].Name : "---";
            points[i].text = used ? table.Entries[i].Score.ToString() : "";
        }
    }
}
