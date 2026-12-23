using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public CarLooks display;

    static readonly Vector2 TL = new(0f, 1f), TR = new(1f, 1f), TC = new(0.5f, 1f), BL = Vector2.zero, BC = new(0.5f, 0f), C = new(0.5f, 0.5f), L = new(0f, 0.5f), R = new(1f, 0.5f);

    ComicUi ui;
    RectTransform current;
    readonly Dictionary<string, RectTransform> screens = new();
    readonly Stack<string> history = new();
    Text credits;
    Mode pending;
    int garageCar, pickTrack;
    Action refresh;

    Profile P => Save.Data;
    Transform cam;
    Vector3 homePos;
    Quaternion homeRot;
    static readonly Vector3 GaragePos = new(0f, 2.6f, 11.8f);

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Sound.Music("menu");
        cam = Camera.main.transform;
        homePos = cam.position;
        homeRot = cam.rotation;
        ui = new ComicUi("Menu", 10);
        ui.Credits(ui.Root, TR, new Vector2(-260f, -70f), out credits);
        BuildMain();
        Show("main", false);
        garageCar = P.car;
        ShowCar(garageCar, P.livery[garageCar]);
    }

    void Update()
    {
        credits.text = P.credits.ToString("N0");
        bool garage = current && current.name == "garage";
        Vector3 pos = garage ? GaragePos : homePos;
        Quaternion rot = garage ? Quaternion.LookRotation(new Vector3(0f, 0.8f, 0f) - GaragePos) : homeRot;
        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f);
        cam.SetPositionAndRotation(Vector3.Lerp(cam.position, pos, k), Quaternion.Slerp(cam.rotation, rot, k));
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back) Back();
    }

    RectTransform Screen(string id)
    {
        if (screens.TryGetValue(id, out var s)) Destroy(s.gameObject);
        s = ui.Group(ui.Root, id);
        screens[id] = s;
        return s;
    }

    void Show(string id, bool push = true)
    {
        if (current && push) history.Push(current.name);
        foreach (var s in screens.Values) s.gameObject.SetActive(false);
        current = screens[id];
        current.gameObject.SetActive(true);
        current.SetSiblingIndex(0);
        var first = current.GetComponentInChildren<Selectable>();
        if (first) EventSystem.current?.SetSelectedGameObject(first.gameObject);
    }

    void Back()
    {
        if (history.Count == 0) return;
        string id = history.Pop();
        if (id == "main") BuildMain();
        Show(id, false);
        ShowCar(P.car, P.livery[P.car]);
    }

    void ShowCar(int car, int livery) => display.Apply(car, livery);

    void Title(RectTransform s, string text) =>
        ui.Label(s, text, ComicUi.Title, 110, TL, new Vector2(80f, -40f), ComicUi.Yellow, TextAnchor.UpperLeft, 1400f, TL, 6f);

    void BackButton(RectTransform s) => ui.Button(s, "BACK", BL, new Vector2(80f, 50f), Back, 300f, 76f, BL);

    void BuildMain()
    {
        var s = Screen("main");
        ui.Image(s, "logo", TL, new Vector2(80f, -50f), new Vector2(900f, 220f), null, TL);
        ui.Tag(s, "NEON STREET RACING", TL, new Vector2(110f, -280f), TL);
        Vector2 mid = new(0f, 0.5f);
        int cup = NextCup();
        var hero = ui.Card(s, "GRAND PRIX", new Vector2(80f, -346f), new Vector2(940f, 196f), BuildCups);
        ui.Image(hero, P.cupBest[cup] == 1 ? "trophy_gold" : "trophy_silver", mid, new Vector2(36f, 6f), new Vector2(140f, 140f), null, mid);
        ui.Label(hero, "GRAND PRIX", ComicUi.Title, 92, TL, new Vector2(200f, -24f), ComicUi.Pink, TextAnchor.UpperLeft, 700f, TL, 4f);
        ui.Label(hero, $"NEXT UP: {Catalog.Cups[cup].name}  ·  4 DISTRICTS", ComicUi.Body, 28, TL, new Vector2(204f, -136f), ComicUi.Ink, TextAnchor.UpperLeft, 700f, TL);
        var modes = new (string name, string icon, string note, UnityEngine.Events.UnityAction go)[]
        {
            ("QUICK RACE", "mode_flag", "Your rules", () => BuildTracks(Mode.QuickRace)),
            ("TIME TRIAL", "mode_watch", $"{P.TimeTrialTracks()} / {Catalog.Tracks.Length} laps set", () => BuildTracks(Mode.TimeTrial)),
            ("ELIMINATION", "mode_skull", $"{P.elimWins} wins", () => BuildTracks(Mode.Elimination)),
            ("FLUX ATTACK", "mode_bolt", $"Best {P.fluxAttackBest:N0}", () => BuildTracks(Mode.FluxAttack)),
            ("DAILY RUN", "mode_day", "New every day", BuildDaily),
            ("GARAGE", "mode_wrench", $"{P.CarsOwned()} / {Catalog.Cars.Length} cars", BuildGarage),
        };
        for (int i = 0; i < modes.Length; i++)
        {
            var m = modes[i];
            var c = ui.Card(s, m.name, new Vector2(80f + i % 3 * 316f, -556f - i / 3 * 176f), new Vector2(308f, 168f), m.go);
            ui.Image(c, m.icon, mid, new Vector2(16f, 8f), new Vector2(92f, 92f), null, mid);
            ui.Label(c, m.name, ComicUi.Title, 38, TL, new Vector2(114f, -40f), ComicUi.Ink, TextAnchor.UpperLeft, 180f, TL);
            ui.Label(c, m.note, ComicUi.Light, 22, TL, new Vector2(116f, -92f), ComicUi.Ink, TextAnchor.UpperLeft, 180f, TL);
        }
        ui.Button(s, $"TROPHIES  {P.achievements.Count} / {Achievements.All.Length}", TL, new Vector2(80f, -916f), BuildTrophies, 440f, 72f, TL);
        ui.Button(s, "OPTIONS", TL, new Vector2(536f, -916f), BuildOptions, 256f, 72f, TL);
        ui.Button(s, "QUIT", TL, new Vector2(808f, -916f), Quit, 212f, 72f, TL);
        var spec = Catalog.Cars[P.car];
        var plate = ui.Panel(s, BR(), new Vector2(-60f, 84f), new Vector2(660f, 156f), "panel_dark", BR());
        ui.Label(plate, spec.name, ComicUi.Title, 72, TL, new Vector2(34f, -18f), ComicUi.Yellow, TextAnchor.UpperLeft, 400f, TL);
        ui.Label(plate, spec.tagline, ComicUi.Light, 25, TL, new Vector2(36f, -106f), ComicUi.Paper, TextAnchor.UpperLeft, 600f, TL);
        ui.Label(plate, $"SPEED {spec.speed}   ACCEL {spec.accel}   GRIP {spec.handling}", ComicUi.Body, 22, TR, new Vector2(-34f, -46f), ComicUi.Cyan, TextAnchor.UpperRight, 420f, TR);
        ui.Label(s, "W/S throttle · A/D steer · SPACE handbrake · SHIFT boost · C camera · R reset", ComicUi.Light, 24, BC, new Vector2(0f, 14f), ComicUi.Paper, TextAnchor.LowerCenter, 1800f, BC, 2f);
    }

    /// The first open cup that has not been won.
    int NextCup()
    {
        for (int i = 0; i < Catalog.Cups.Length; i++) if (P.CupUnlocked(i) && P.cupBest[i] != 1) return i;
        return Catalog.Cups.Length - 1;
    }

    static Vector2 BR() => new(1f, 0f);

    void BuildGarage()
    {
        var s = Screen("garage");
        Title(s, "GARAGE");
        var left = ui.Panel(s, L, new Vector2(80f, -20f), new Vector2(540f, 640f), "panel", L);
        var right = ui.Panel(s, R, new Vector2(-80f, -20f), new Vector2(540f, 640f), "panel", R);
        Text name = ui.Label(left, "", ComicUi.Title, 100, TL, new Vector2(34f, -20f), ComicUi.Pink, TextAnchor.UpperLeft, 480f, TL, 3f);
        Text tagline = ui.Paragraph(left, "", 28, TL, new Vector2(36f, -140f), new Vector2(470f, 80f), ComicUi.Ink, TL);
        var statRoot = ui.Group(left, "Stats");
        Button action = ui.Button(left, "", BL, new Vector2(30f, 36f), null, 470f, 80f, BL);
        ui.Label(right, "PAINT", ComicUi.Title, 90, TL, new Vector2(34f, -20f), ComicUi.Yellow, TextAnchor.UpperLeft, 480f, TL, 3f);
        var paintRoot = ui.Group(right, "Paint");
        ui.Button(s, "<", C, new Vector2(-260f, -40f), () => { garageCar = (garageCar + Catalog.Cars.Length - 1) % Catalog.Cars.Length; refresh(); }, 110f, 110f);
        ui.Button(s, ">", C, new Vector2(260f, -40f), () => { garageCar = (garageCar + 1) % Catalog.Cars.Length; refresh(); }, 110f, 110f);
        BackButton(s);

        refresh = () =>
        {
            var spec = Catalog.Cars[garageCar];
            bool owned = P.cars[garageCar];
            name.text = spec.name;
            tagline.text = spec.tagline;
            foreach (Transform c in statRoot) Destroy(c.gameObject);
            var stats = new[] { ("SPEED", spec.speed), ("ACCEL", spec.accel), ("HANDLING", spec.handling), ("FLUX", spec.flux) };
            for (int i = 0; i < stats.Length; i++)
            {
                ui.Label(statRoot, stats[i].Item1, ComicUi.Body, 32, TL, new Vector2(36f, -236f - i * 68f), ComicUi.Ink, TextAnchor.UpperLeft, 220f, TL);
                ui.Pips(statRoot, stats[i].Item2, TL, new Vector2(250f, -254f - i * 68f));
            }
            var label = action.GetComponentInChildren<Text>();
            action.onClick.RemoveAllListeners();
            action.onClick.AddListener(Sound.Click);
            if (!owned)
            {
                label.text = $"BUY  {spec.price:N0}";
                action.interactable = P.credits >= spec.price;
                action.onClick.AddListener(() => { if (P.BuyCar(garageCar)) { P.car = garageCar; Sound.Coin(); Commit(); } refresh(); });
            }
            else
            {
                label.text = P.car == garageCar ? "SELECTED" : "SELECT";
                action.interactable = P.car != garageCar;
                action.onClick.AddListener(() => { P.car = garageCar; Commit(); refresh(); });
            }
            foreach (Transform c in paintRoot) Destroy(c.gameObject);
            for (int l = 0; l < Catalog.LiveriesPerCar; l++)
            {
                int livery = l;
                var at = new Vector2(40f + (l % 2) * 240f, -150f - (l / 2) * 230f);
                var swatch = ui.Image(paintRoot, "white", TL, at, new Vector2(210f, 200f), ComicUi.Ink, TL);
                ui.Image(swatch.rectTransform, "white", TL, new Vector2(10f, -10f), new Vector2(190f, 120f), ComicUi.Hex(Catalog.Liveries[l, 0]), TL);
                ui.Image(swatch.rectTransform, "white", TL, new Vector2(10f, -130f), new Vector2(190f, 30f), ComicUi.Hex(Catalog.Liveries[l, 1]), TL);
                bool has = P.OwnsLivery(garageCar, l);
                bool on = has && P.livery[garageCar] == l;
                var btn = swatch.gameObject.AddComponent<Button>();
                swatch.raycastTarget = true;
                btn.targetGraphic = swatch;
                var colors = btn.colors;
                colors.highlightedColor = ComicUi.Pink;
                colors.selectedColor = ComicUi.Pink;
                btn.colors = colors;
                if (on) ui.Image(swatch.rectTransform, "star_on", TR, new Vector2(10f, 10f), new Vector2(60f, 60f), null, TR);
                if (!has)
                {
                    ui.Image(swatch.rectTransform, "lock", TL, new Vector2(70f, -30f), new Vector2(70f, 70f), null, TL);
                    ui.Label(swatch.rectTransform, Catalog.LiveryPrice.ToString(), ComicUi.Number, 30, BC, new Vector2(0f, 6f), ComicUi.Paper, TextAnchor.LowerCenter, 200f, BC);
                }
                btn.onClick.AddListener(() =>
                {
                    Sound.Click();
                    if (!P.cars[garageCar]) { ShowCar(garageCar, livery); return; }
                    if (!P.OwnsLivery(garageCar, livery) && !P.BuyLivery(garageCar, livery)) return;
                    P.livery[garageCar] = livery;
                    Sound.Coin();
                    Commit();
                    refresh();
                });
            }
            ShowCar(garageCar, P.OwnsLivery(garageCar, P.livery[garageCar]) ? P.livery[garageCar] : 0);
        };
        refresh();
        Show("garage");
    }

    void Commit()
    {
        Achievements.Evaluate(P);
        Save.Write();
    }

    void BuildTracks(Mode mode)
    {
        pending = mode;
        Session.mode = mode;
        if (mode == Mode.Elimination) Session.laps = 5;
        var s = Screen("tracks");
        Title(s, mode switch { Mode.TimeTrial => "TIME TRIAL", Mode.Elimination => "ELIMINATION", Mode.FluxAttack => "FLUX ATTACK", _ => "QUICK RACE" });
        var cards = ui.Group(s, "Cards");
        Button go = null;
        Text mirror = null, laps = null, diff = null;
        bool solo = mode == Mode.TimeTrial || mode == Mode.FluxAttack;
        pickTrack = P.tracks[Session.track] ? Session.track : 0;

        refresh = () =>
        {
            foreach (Transform c in cards) Destroy(c.gameObject);
            for (int t = 0; t < Catalog.Tracks.Length; t++) TrackCard(cards, t, t == pickTrack);
            if (!P.mirrors[pickTrack]) Session.mirror = false;
            mirror.text = P.mirrors[pickTrack] ? $"MIRROR  {(Session.mirror ? "ON" : "OFF")}" : "MIRROR  LOCKED";
            if (laps) laps.text = $"LAPS  {Session.laps}";
            if (diff) diff.text = Session.difficulty.ToString().ToUpper();
            go.interactable = P.tracks[pickTrack];
        };
        var row = new Vector2(0.5f, 0f);
        mirror = ui.Button(s, "", row, new Vector2(-660f, 150f), () => { if (P.mirrors[pickTrack]) Session.mirror = !Session.mirror; refresh(); }, 380f, 76f, row).GetComponentInChildren<Text>();
        if (mode != Mode.Elimination && mode != Mode.FluxAttack)
            laps = ui.Button(s, "", row, new Vector2(-240f, 150f), () => { Session.laps = Session.laps == 1 ? 3 : Session.laps == 3 ? 5 : 1; refresh(); }, 380f, 76f, row).GetComponentInChildren<Text>();
        if (!solo)
            diff = ui.Button(s, "", row, new Vector2(180f, 150f), () => { Session.difficulty = (Difficulty)(((int)Session.difficulty + 1) % 3); refresh(); }, 380f, 76f, row).GetComponentInChildren<Text>();
        go = ui.Button(s, "GO!", row, new Vector2(620f, 150f), () => Launch(pickTrack), 380f, 76f, row);
        BackButton(s);
        refresh();
        Show("tracks");
    }

    void TrackCard(Transform parent, int t, bool selected)
    {
        var spec = Catalog.Tracks[t];
        Color[] tint = { ComicUi.Cyan, ComicUi.Pink, ComicUi.Orange, ComicUi.Yellow };
        var card = ui.Panel(parent, TL, new Vector2(80f + t * 450f, -200f), new Vector2(420f, 600f), selected ? "panel_yellow" : "panel", TL);
        var btn = card.gameObject.AddComponent<Button>();
        card.GetComponent<Image>().raycastTarget = true;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => { Sound.Click(); pickTrack = t; refresh(); });
        var mapBg = ui.Image(card, "white", TL, new Vector2(24f, -24f), new Vector2(360f, 240f), ComicUi.Ink, TL);
        var line = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Minimap)).GetComponent<Minimap>();
        ComicUi.Place(line.gameObject, mapBg.rectTransform, BL, Vector2.zero, Vector2.zero, BL);
        line.points = Outline(TrackLayouts.All[t], 340f, 220f, 10f);
        line.color = tint[t];
        line.raycastTarget = false;
        ui.Label(card, spec.name, ComicUi.Title, 54, TL, new Vector2(28f, -284f), tint[t], TextAnchor.UpperLeft, 380f, TL, 3f);
        ui.Label(card, spec.district, ComicUi.Light, 28, TL, new Vector2(30f, -352f), ComicUi.Ink, TextAnchor.UpperLeft, 380f, TL);
        ui.Image(card, "spray", TL, new Vector2(30f, -404f), new Vector2(50f, 50f), null, TL);
        ui.Label(card, $"{P.TagCount(t)}/{Catalog.TagsPerTrack}", ComicUi.Number, 30, TL, new Vector2(90f, -410f), ComicUi.Ink, TextAnchor.UpperLeft, 200f, TL);
        float best = Mathf.Min(P.BestLap(Catalog.TrackKey(t, false)), P.BestLap(Catalog.TrackKey(t, true)));
        ui.Label(card, $"BEST  {TimeFormat.Lap(best)}", ComicUi.Number, 26, TL, new Vector2(30f, -474f), ComicUi.Ink, TextAnchor.UpperLeft, 380f, TL);
        if (P.tracks[t]) return;
        ui.Image(card, "lock", TL, new Vector2(150f, -70f), new Vector2(120f, 120f), null, TL);
        var buy = ui.Button(card, $"BUY {spec.price:N0}", BC, new Vector2(-4f, 20f), () => { if (P.BuyTrack(t)) { Sound.Coin(); Commit(); } refresh(); }, 360f, 64f, BC);
        buy.interactable = P.credits >= spec.price;
    }

    static Vector2[] Outline(Vector3[] pts, float w, float h, float pad)
    {
        Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
        foreach (var p in pts) { min = Vector2.Min(min, new Vector2(p.x, p.z)); max = Vector2.Max(max, new Vector2(p.x, p.z)); }
        float scale = Mathf.Min((w - pad * 2f) / (max.x - min.x), (h - pad * 2f) / (max.y - min.y));
        Vector2 offset = new Vector2(w, h) * 0.5f - (min + max) * 0.5f * scale;
        var o = new Vector2[pts.Length * 8];
        for (int i = 0; i < o.Length; i++)
        {
            float u = i / 8f;
            int k = (int)u;
            Vector3 a = pts[(k - 1 + pts.Length) % pts.Length], b = pts[k % pts.Length], c = pts[(k + 1) % pts.Length], d = pts[(k + 2) % pts.Length];
            float t = u - k;
            Vector3 p = 0.5f * (2f * b + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (-a + 3f * b - 3f * c + d) * t * t * t);
            o[i] = new Vector2(p.x, p.z) * scale + offset;
        }
        return o;
    }

    void BuildCups()
    {
        var s = Screen("cups");
        Title(s, "GRAND PRIX");
        for (int c = 0; c < Catalog.Cups.Length; c++)
        {
            int cup = c;
            var spec = Catalog.Cups[c];
            bool open = P.CupUnlocked(c);
            var card = ui.Panel(s, TL, new Vector2(100f + c * 590f, -210f), new Vector2(560f, 640f), open ? "panel" : "panel_dark", TL);
            ui.Label(card, spec.name, ComicUi.Title, 76, TL, new Vector2(30f, -24f), open ? ComicUi.Pink : ComicUi.Grey, TextAnchor.UpperLeft, 500f, TL, 3f);
            ui.Label(card, $"{spec.difficulty.ToString().ToUpper()}{(spec.mirror ? "  ·  MIRROR" : "")}", ComicUi.Body, 30, TL, new Vector2(34f, -120f), open ? ComicUi.Ink : ComicUi.Grey, TextAnchor.UpperLeft, 500f, TL);
            for (int i = 0; i < spec.tracks.Length; i++)
                ui.Label(card, $"{i + 1}. {Catalog.Tracks[spec.tracks[i]].name}", ComicUi.Body, 32, TL, new Vector2(34f, -190f - i * 56f), open ? ComicUi.Ink : ComicUi.Grey, TextAnchor.UpperLeft, 500f, TL);
            int best = P.cupBest[c];
            string icon = best == 1 ? "trophy_gold" : best == 2 ? "trophy_silver" : best == 3 ? "trophy_bronze" : open ? "" : "lock";
            if (icon != "") ui.Image(card, icon, TR, new Vector2(-30f, -190f), new Vector2(110f, 110f), null, TR);
            if (!open) ui.Paragraph(card, "Finish the previous cup on the podium.", 28, TL, new Vector2(34f, -440f), new Vector2(480f, 80f), ComicUi.Grey, TL);
            var b = ui.Button(card, "START", BC, new Vector2(-4f, 30f), () => { Session.StartCup(cup); SceneManager.LoadScene(Session.SceneFor(Session.track)); }, 460f, 80f, BC);
            b.interactable = open;
        }
        BackButton(s);
        Show("cups");
    }

    void BuildDaily()
    {
        var run = Daily.For(DateTime.Now);
        var s = Screen("daily");
        Title(s, "DAILY RUN");
        var card = ui.Panel(s, C, new Vector2(0f, -20f), new Vector2(900f, 560f), "panel_yellow");
        ui.Label(card, DateTime.Now.ToString("dddd d MMMM", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant(), ComicUi.Title, 64, TL, new Vector2(40f, -30f), ComicUi.Ink, TextAnchor.UpperLeft, 820f, TL);
        string[] rows =
        {
            $"DISTRICT   {Catalog.Tracks[run.track].name}{(run.mirror ? "  (MIRROR)" : "")}",
            $"CAR        {Catalog.Cars[run.car].name}",
            $"LAPS       {run.laps}",
            "RIVALS     HARD",
            P.lastDaily == run.seed ? "REWARD     ALREADY CLAIMED TODAY" : "REWARD     1,000 ON YOUR FIRST FINISH",
        };
        for (int i = 0; i < rows.Length; i++) ui.Label(card, rows[i], ComicUi.Body, 36, TL, new Vector2(44f, -140f - i * 64f), ComicUi.Ink, TextAnchor.UpperLeft, 820f, TL);
        ui.Button(card, "GO!", BC, new Vector2(-4f, 30f), () => { Session.StartDaily(); SceneManager.LoadScene(Session.SceneFor(Session.track)); }, 400f, 80f, BC);
        BackButton(s);
        ShowCar(run.car, 0);
        Show("daily");
    }

    void BuildTrophies()
    {
        var s = Screen("trophies");
        int done = P.achievements.Count;
        Title(s, $"TROPHIES  {done} / {Achievements.All.Length}");
        for (int i = 0; i < Achievements.All.Length; i++)
        {
            var a = Achievements.All[i];
            bool on = P.achievements.Contains(a.id);
            var card = ui.Panel(s, TL, new Vector2(70f + (i % 6) * 216f, -190f - (i / 6) * 150f), new Vector2(206f, 140f), on ? "panel" : "panel_dark", TL);
            ui.Image(card, on ? "star_on" : "star_off", TL, new Vector2(14f, -12f), new Vector2(56f, 56f), null, TL);
            ui.Label(card, a.title, ComicUi.Title, 30, TL, new Vector2(16f, -70f), on ? ComicUi.Ink : ComicUi.Grey, TextAnchor.UpperLeft, 180f, TL);
            var d = ui.Paragraph(card, a.detail, 17, TL, new Vector2(78f, -14f), new Vector2(112f, 60f), on ? ComicUi.Ink : ComicUi.Grey, TL);
            d.font = ComicUi.Light;
        }
        var stats = ui.Panel(s, TR, new Vector2(-60f, -190f), new Vector2(420f, 740f), "panel", TR);
        ui.Label(stats, "CAREER", ComicUi.Title, 64, TL, new Vector2(30f, -20f), ComicUi.Pink, TextAnchor.UpperLeft, 380f, TL);
        var rows = new[]
        {
            ("Races", P.races.ToString()), ("Wins", P.wins.ToString()), ("Podiums", P.podiums.ToString()), ("Distance", $"{P.km:0.0} km"),
            ("Drifts", P.drifts.ToString()), ("Best drift", P.bestDrift.ToString("N0")), ("Flux gates", P.gates.ToString()),
            ("Tags", $"{P.tags.Count}/{Catalog.Tracks.Length * Catalog.TagsPerTrack}"), ("Dailies", P.dailies.ToString()), ("Earned", P.lifetimeCredits.ToString("N0")),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            ui.Label(stats, rows[i].Item1, ComicUi.Body, 28, TL, new Vector2(30f, -110f - i * 60f), ComicUi.Ink, TextAnchor.UpperLeft, 200f, TL);
            ui.Label(stats, rows[i].Item2, ComicUi.Number, 26, TR, new Vector2(-30f, -112f - i * 60f), ComicUi.Ink, TextAnchor.UpperRight, 200f, TR);
        }
        BackButton(s);
        Show("trophies");
    }

    void BuildOptions()
    {
        var s = Screen("options");
        Title(s, "OPTIONS");
        var card = ui.Panel(s, C, new Vector2(0f, -20f), new Vector2(760f, 760f), "panel");
        var rows = new List<Text>();
        int reset = 0;
        void Row(int i, Func<string> label, Action change) =>
            rows.Add(ui.Button(card, "", TC, new Vector2(-6f, -40f - i * 92f), () => { change(); refresh(); }, 640f, 76f, TC).GetComponentInChildren<Text>());
        var labels = new List<Func<string>>();
        void Add(Func<string> label, Action change) { Row(labels.Count, label, change); labels.Add(label); }
        Add(() => $"MUSIC  {Mathf.RoundToInt(Options.Music * 100f)}%", () => { Options.Music = Step(Options.Music); Sound.MusicVolume(Options.Music); });
        Add(() => $"EFFECTS  {Mathf.RoundToInt(Options.Sfx * 100f)}%", () => Options.Sfx = Step(Options.Sfx));
        Add(() => $"FIELD OF VIEW  {Options.Fov:0}", () => Options.Fov = Options.Fov >= 75f ? 50f : Options.Fov + 5f);
        Add(() => $"UNITS  {(Options.Mph ? "MPH" : "KM/H")}", () => Options.Mph = !Options.Mph);
        Add(() => $"GRAPHICS  {QualityName(Options.Quality)}", () => Options.Quality = (Options.Quality + 1) % QualitySettings.names.Length);
        Add(() => $"VIBRATION  {(Options.Rumble ? "ON" : "OFF")}", () => Options.Rumble = !Options.Rumble);
        Add(() => reset == 0 ? "RESET PROGRESS" : "PRESS AGAIN TO ERASE", () =>
        {
            if (++reset < 2) return;
            Save.Reset();
            reset = 0;
        });
        ui.Label(card, "A game by Christian Xavier Nieto", ComicUi.Light, 26, BC, new Vector2(0f, 26f), ComicUi.Grey, TextAnchor.LowerCenter, 700f, BC);
        refresh = () => { for (int i = 0; i < rows.Count; i++) rows[i].text = labels[i](); };
        refresh();
        BackButton(s);
        Show("options");
    }

    static string QualityName(int q)
    {
        string n = QualitySettings.names[Mathf.Clamp(q, 0, QualitySettings.names.Length - 1)];
        return n.Contains("Mobile") ? "LOW" : n.Contains("PC") ? "HIGH" : n.ToUpper();
    }

    static float Step(float v) => v >= 0.99f ? 0f : Mathf.Min(1f, v + 0.2f);

    void Launch(int track)
    {
        Session.mode = pending;
        Session.track = track;
        if (pending == Mode.Elimination) Session.laps = 5;
        SceneManager.LoadScene(Session.SceneFor(track));
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
