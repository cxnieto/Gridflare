using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

using UnityEngine.UI;

public class RaceHUD : MonoBehaviour
{
    RaceManager rm;
    ComicUi ui;
    RectTransform hud, pauseRoot, resultsRoot, introRoot, popLayer, mapRect;
    Text pos, posOf, lapTag, timer, delta, standings, speed, unit, gear, combo, tags, toast, count, wrongWay, modeInfo, draft;
    SpeedLines lines;
    OptionsPages options;
    RectTransform pauseCard;
    int pausedAt = -1;
    Image flux, fluxBack;
    readonly List<Image> dots = new();
    Vector2 mapMin, mapScale;
    float toastTimer, deltaTimer, popCooldown;
    Button firstPause, firstResult;
    int lastLap, achievementCount;
    int shownPos = -9, shownOf = -9, shownOrder, shownLap = -9, shownClock = -9, shownSpeed = -9, shownGear = -9, shownTags = -9, shownDrift = -9, shownCount = -9;

    static bool Moved(ref int shown, int now)
    {
        if (shown == now) return false;
        shown = now;
        return true;
    }

    int Left()
    {
        int n = 0;
        foreach (var r in rm.racers) if (!r.eliminated) n++;
        return n;
    }

    int Order()
    {
        int key = 17;
        foreach (var r in rm.order) key = key * 31 + r.name.GetHashCode() + r.position + (r.eliminated ? 1000 : 0);
        return key;
    }

    void Start()
    {
        rm = RaceManager.Instance;
        rm.Grid();
        ui = new ComicUi("HUD", 10);
        lines = new GameObject("Speed lines", typeof(RectTransform), typeof(CanvasRenderer), typeof(SpeedLines)).GetComponent<SpeedLines>();
        lines.transform.SetParent(ui.Root, false);
        (lines.rectTransform.anchorMin, lines.rectTransform.anchorMax, lines.rectTransform.offsetMin, lines.rectTransform.offsetMax) = (Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        (lines.color, lines.raycastTarget) = (new Color(1f, 0.97f, 0.9f, 0.75f), false);
        hud = ui.Group(ui.Root, "HUD");
        popLayer = ui.Group(ui.Root, "Pops");
        BuildHud();
        BuildPause();
        BuildIntro();
        rm.OnPop += Pop;
        rm.OnToast += Toast;
        rm.OnAchievement += Achievement;
        rm.OnResults += Results;
        pauseRoot.gameObject.SetActive(false);
        introRoot.gameObject.SetActive(rm.CurrentState == RaceManager.State.Intro);
        if (introRoot.gameObject.activeSelf) Invoke(nameof(StartFromIntro), 7f);
    }

    static readonly Vector2 TL = new(0f, 1f), TR = new(1f, 1f), BL = new(0f, 0f), BR = new(1f, 0f), TC = new(0.5f, 1f), C = new(0.5f, 0.5f);

    void BuildHud()
    {
        bool solo = Session.Solo;
        pos = ui.Label(hud, "", ComicUi.Title, 200, TL, new Vector2(60f, -10f), ComicUi.Yellow, TextAnchor.UpperLeft, 220f, TL, 5f);
        posOf = ui.Label(hud, "", ComicUi.Title, 86, TL, new Vector2(170f, -80f), ComicUi.Paper, TextAnchor.UpperLeft, 200f, TL, 4f);
        if (!solo)
        {
            var panel = ui.Panel(hud, TL, new Vector2(50f, -260f), new Vector2(330f, 360f), "panel_dark", TL);
            standings = ui.Label(panel, "", ComicUi.Body, 32, TL, new Vector2(30f, -24f), ComicUi.Paper, TextAnchor.UpperLeft, 300f, TL);
            standings.lineSpacing = 1.15f;
        }
        pos.gameObject.SetActive(!solo);
        posOf.gameObject.SetActive(!solo);

        lapTag = ui.Tag(hud, "LAP 1 / 3", TC, new Vector2(0f, -36f), TC).GetComponentInChildren<Text>();
        timer = ui.Label(hud, "00:00.000", ComicUi.Number, 56, TC, new Vector2(0f, -92f), ComicUi.Paper, TextAnchor.UpperCenter, 600f, TC, 3f);
        delta = ui.Label(hud, "", ComicUi.Number, 38, TC, new Vector2(0f, -164f), ComicUi.Lime, TextAnchor.UpperCenter, 600f, TC, 3f);
        modeInfo = ui.Label(hud, "", ComicUi.Title, 60, TC, new Vector2(0f, -214f), ComicUi.Cyan, TextAnchor.UpperCenter, 900f, TC, 4f);
        toast = ui.Label(hud, "", ComicUi.Title, 52, TC, new Vector2(0f, -290f), ComicUi.Yellow, TextAnchor.UpperCenter, 1200f, TC, 4f);

        var map = ui.Panel(hud, TR, new Vector2(-40f, -40f), new Vector2(320f, 320f), "panel_dark", TR);
        BuildMinimap(map);

        speed = ui.Label(hud, "0", ComicUi.Number, 120, BR, new Vector2(-170f, 110f), ComicUi.Paper, TextAnchor.LowerRight, 400f, new Vector2(1f, 0f), 5f);
        unit = ui.Label(hud, Options.Mph ? "MPH" : "KM/H", ComicUi.Body, 36, BR, new Vector2(-50f, 118f), ComicUi.Yellow, TextAnchor.LowerLeft, 120f, new Vector2(1f, 0f), 3f);
        gear = ui.Label(hud, "1", ComicUi.Number, 46, BR, new Vector2(-160f, 176f), ComicUi.Cyan, TextAnchor.LowerLeft, 120f, new Vector2(0f, 0f), 3f);
        ui.Label(hud, "FLUX", ComicUi.Title, 46, BR, new Vector2(-560f, 66f), ComicUi.Cyan, TextAnchor.LowerLeft, 140f, new Vector2(0f, 0f), 3f);
        draft = ui.Label(hud, "SLIPSTREAM", ComicUi.Title, 40, BR, new Vector2(-560f, 124f), ComicUi.Lime, TextAnchor.LowerLeft, 300f, Vector2.zero, 3f);
        fluxBack = ui.Image(hud, "white", BR, new Vector2(-60f, 40f), new Vector2(560f, 40f), ComicUi.Ink, new Vector2(1f, 0f));
        flux = ui.Image(fluxBack.rectTransform, "white", new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(548f, 28f), ComicUi.Cyan, new Vector2(0f, 0.5f));

        ui.Image(hud, "spray", BL, new Vector2(60f, 40f), new Vector2(52f, 52f), null, Vector2.zero);
        tags = ui.Label(hud, "", ComicUi.Body, 32, BL, new Vector2(122f, 44f), ComicUi.Paper, TextAnchor.LowerLeft, 400f, Vector2.zero, 2f);
        combo = ui.Label(hud, "", ComicUi.Title, 64, BL, new Vector2(60f, 110f), ComicUi.Pink, TextAnchor.LowerLeft, 800f, Vector2.zero, 4f);
        count = ui.Label(hud, "", ComicUi.Title, 300, C, new Vector2(0f, 60f), ComicUi.Yellow, TextAnchor.MiddleCenter, 900f, C, 8f);
        wrongWay = ui.Label(hud, "WRONG WAY!", ComicUi.Title, 110, C, new Vector2(0f, 180f), ComicUi.Orange, TextAnchor.MiddleCenter, 1200f, C, 6f);
        wrongWay.gameObject.SetActive(false);
        draft.gameObject.SetActive(false);
    }

    void BuildMinimap(RectTransform map)
    {
        var area = ui.Group(map, "Map");
        area.offsetMin = new Vector2(26f, 30f);
        area.offsetMax = new Vector2(-36f, -26f);
        mapRect = area;
        var t = rm.track;
        int n = 80;
        var pts = new Vector2[n];
        Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = t.PointAt(t.Length * i / n);
            pts[i] = new Vector2(p.x, p.z);
            min = Vector2.Min(min, pts[i]);
            max = Vector2.Max(max, pts[i]);
        }
        float size = 258f, span = Mathf.Max(max.x - min.x, max.y - min.y);
        mapScale = Vector2.one * (size / span);
        mapMin = min - (Vector2.one * span - (max - min)) * 0.5f;
        var line = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Minimap)).GetComponent<Minimap>();
        ComicUi.Place(line.gameObject, area, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        for (int i = 0; i < n; i++) pts[i] = ToMap(new Vector3(pts[i].x, 0f, pts[i].y));
        line.points = pts;
        line.color = ComicUi.Paper;
        line.raycastTarget = false;
        foreach (var r in rm.racers)
        {
            var d = ui.Image(area, "white", Vector2.zero, Vector2.zero, Vector2.one * (r.isPlayer ? 20f : 14f), r.isPlayer ? ComicUi.Yellow : ComicUi.Pink);
            var o = d.gameObject.AddComponent<Outline>();
            o.effectColor = ComicUi.Ink;
            o.effectDistance = new Vector2(3f, -3f);
            dots.Add(d);
        }
    }

    Vector2 ToMap(Vector3 p) => (new Vector2(p.x, p.z) - mapMin) * mapScale;

    void BuildPause()
    {
        pauseRoot = ui.Group(ui.Root, "Pause");
        ui.Image(pauseRoot, "white", C, Vector2.zero, new Vector2(4000f, 4000f), new Color(0.08f, 0.06f, 0.1f, 0.6f));
        var p = pauseCard = ui.Panel(pauseRoot, C, Vector2.zero, new Vector2(620f, 655f), "panel_yellow");
        p.gameObject.AddComponent<CanvasGroup>();
        ui.Label(p, "PAUSED", ComicUi.Title, 120, TC, new Vector2(0f, -30f), ComicUi.Ink, TextAnchor.UpperCenter, 600f, TC);
        firstPause = ui.Button(p, "RESUME", TC, new Vector2(-6f, -190f), rm.TogglePause, 480f);
        ui.Button(p, "RESTART", TC, new Vector2(-6f, -285f), rm.Restart, 480f);
        ui.Button(p, "OPTIONS", TC, new Vector2(-6f, -380f), ShowOptions, 480f);
        ui.Button(p, "MENU", TC, new Vector2(-6f, -475f), rm.Menu, 480f);
    }

    void ShowOptions()
    {
        pauseCard.gameObject.SetActive(false);
        options = OptionsPages.Make(ui, ui.Group(pauseRoot, "Options"), true, CloseOptions);
    }

    void CloseOptions()
    {
        if (options) Destroy(options.gameObject);
        options = null;
        unit.text = Options.Mph ? "MPH" : "KM/H";
        shownSpeed = -9;
        pauseCard.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(firstPause.gameObject);
    }

    void BuildIntro()
    {
        introRoot = ui.Group(ui.Root, "Intro");
        if (Session.mode != Mode.GrandPrix) return;
        ui.Image(introRoot, "white", C, Vector2.zero, new Vector2(4000f, 4000f), ComicUi.Paper);
        var cup = Catalog.Cups[Session.cup];
        var rival = Catalog.Rivals[Session.cupRace % Catalog.Rivals.Length];
        Panel(new Vector2(60f, -60f), new Vector2(900f, 560f), ComicUi.Pink, out var a);
        ui.Label(a, cup.name, ComicUi.Title, 150, C, new Vector2(0f, 40f), ComicUi.Yellow, TextAnchor.MiddleCenter, 880f, C, 7f);
        ui.Label(a, $"RACE {Session.cupRace + 1} OF {cup.tracks.Length}  ·  {Catalog.Tracks[Session.track].name}{(Session.mirror ? "  ·  MIRROR" : "")}", ComicUi.Body, 38, C, new Vector2(0f, -90f), ComicUi.Ink, TextAnchor.MiddleCenter, 880f);
        Panel(new Vector2(1000f, -60f), new Vector2(860f, 400f), ComicUi.Cyan, out var b);
        ui.Image(b, "bubble", C, new Vector2(60f, 50f), new Vector2(560f, 330f));
        ui.Label(b, rival.quote, ComicUi.Body, 34, C, new Vector2(60f, 76f), ComicUi.Ink, TextAnchor.MiddleCenter, 440f).horizontalOverflow = HorizontalWrapMode.Wrap;
        ui.Label(b, rival.name, ComicUi.Title, 76, BL, new Vector2(40f, 20f), ComicUi.Paper, TextAnchor.LowerLeft, 400f, Vector2.zero, 4f);
        Panel(new Vector2(1000f, -500f), new Vector2(860f, 520f), ComicUi.Yellow, out var c);
        ui.Image(c, "burst_pink", C, Vector2.zero, new Vector2(440f, 440f));
        ui.Label(c, "GO!", ComicUi.Title, 170, C, new Vector2(0f, 10f), ComicUi.Yellow, TextAnchor.MiddleCenter, 600f, C, 7f);
        Panel(new Vector2(60f, -660f), new Vector2(900f, 360f), ComicUi.Orange, out var d);
        ui.Label(d, "STANDINGS", ComicUi.Title, 60, TL, new Vector2(40f, -20f), ComicUi.Ink, TextAnchor.UpperLeft, 600f, TL);
        var list = new List<(string, int)>();
        for (int i = 0; i < Session.cupPoints.Length; i++) list.Add((i == 0 ? "YOU" : Catalog.Rivals[(i - 1) % Catalog.Rivals.Length].name, Session.cupPoints[i]));
        list.Sort((x, y) => y.Item2.CompareTo(x.Item2));
        var sb = new StringBuilder();
        for (int i = 0; i < 3; i++) sb.AppendLine($"{i + 1}. {list[i].Item1}  —  {list[i].Item2} PTS");
        ui.Label(d, sb.ToString(), ComicUi.Body, 40, TL, new Vector2(40f, -100f), ComicUi.Ink, TextAnchor.UpperLeft, 820f, TL);
        ui.Label(introRoot, "PRESS ANY KEY", ComicUi.Title, 40, new Vector2(0.5f, 0f), new Vector2(0f, 16f), ComicUi.Ink, TextAnchor.LowerCenter, 600f, new Vector2(0.5f, 0f));
    }

    void Panel(Vector2 pos, Vector2 size, Color color, out RectTransform rect)
    {
        ui.Image(introRoot, "white", TL, pos + new Vector2(14f, -14f), size, ComicUi.Ink, TL);
        var face = ui.Image(introRoot, "white", TL, pos, size, ComicUi.Ink, TL);
        rect = ui.Image(face.rectTransform, "white", C, Vector2.zero, size - Vector2.one * 20f, color).rectTransform;
    }

    void StartFromIntro()
    {
        if (!introRoot.gameObject.activeSelf) return;
        introRoot.gameObject.SetActive(false);
        rm.BeginCountdown();
    }

    void Update()
    {
        if (introRoot.gameObject.activeSelf)
        {
            if (UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true || UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true
                || UnityEngine.InputSystem.Gamepad.current?.buttonSouth.wasPressedThisFrame == true) StartFromIntro();
            return;
        }
        // not the same press that stopped the race
        if (rm.Paused && pausedAt >= 0 && Time.frameCount > pausedAt)
        {
            if (options ? Controls.Back : Controls.Back || Controls.Pause) { if (options) options.Back(); else rm.TogglePause(); }
            Controls.KeepFocus(pauseRoot);
        }
        else if (resultsRoot) Controls.KeepFocus(resultsRoot);
        if (pauseRoot.gameObject.activeSelf != rm.Paused)
        {
            pauseRoot.gameObject.SetActive(rm.Paused);
            pausedAt = rm.Paused ? Time.frameCount : -1;
            if (rm.Paused)
            {
                if (!pauseCard.GetComponent<PageIn>()) pauseCard.gameObject.AddComponent<PageIn>();
                EventSystem.current?.SetSelectedGameObject(firstPause.gameObject);
            }
            else if (options) CloseOptions();
        }
        if (rm.PlayerRacer == null) return;
        var me = rm.PlayerRacer;
        var car = rm.player;
        float dt = Time.unscaledDeltaTime;

        lines.Set(rm.Paused || rm.CurrentState != RaceManager.State.Racing || !Options.Shake ? 0f : car.IsBoosting ? 1f : Mathf.InverseLerp(190f, 300f, car.SpeedKmh) * 0.6f, dt);
        if (draft.gameObject.activeSelf != car.IsDrafting) draft.gameObject.SetActive(car.IsDrafting);
        if (Moved(ref shownPos, me.position)) { pos.text = me.position.ToString(); pos.transform.localScale = Vector3.one * 1.35f; }
        pos.transform.localScale = Vector3.MoveTowards(pos.transform.localScale, Vector3.one, dt * 2f);
        if (Moved(ref shownOf, rm.racers.Count)) posOf.text = $"/{rm.racers.Count}";
        if (standings && Moved(ref shownOrder, Order()))
        {
            var sb = new StringBuilder();
            foreach (var r in rm.order)
            {
                string col = r.isPlayer ? "#FFE600" : r.eliminated ? "#8C8494" : "#FFF8E7";
                sb.Append($"<color={col}>{r.position}  {r.name}{(r.eliminated ? "  OUT" : "")}</color>\n");
            }
            standings.text = sb.ToString();
        }

        int lap = Mathf.Clamp(me.lap + 1, 1, rm.Laps);
        int progress = Session.mode switch
        {
            Mode.FluxAttack => Mathf.RoundToInt(Mathf.Max(0f, me.total)),
            Mode.Elimination => Left(),
            _ => lap
        };
        if (Moved(ref shownLap, progress))
        {
            lapTag.text = Session.mode switch
            {
                Mode.FluxAttack => $"FLUX ATTACK  ·  {progress} M",
                Mode.Elimination => $"ELIMINATION  ·  {progress} LEFT",
                _ => $"LAP {lap} / {rm.Laps}"
            };
            var tagRect = lapTag.transform.parent as RectTransform;
            tagRect.sizeDelta = new Vector2(lapTag.text.Length * 15f + 56f, 46f);
            lapTag.rectTransform.sizeDelta = new Vector2(tagRect.sizeDelta.x, lapTag.rectTransform.sizeDelta.y);
        }
        timer.text = TimeFormat.Lap(rm.CurrentState == RaceManager.State.Countdown ? 0f : rm.RaceTime);
        if (Session.mode == Mode.FluxAttack && Moved(ref shownClock, Mathf.RoundToInt(rm.fluxClock.Left * 10f))) modeInfo.text = $"{shownClock / 10f:0.0}";
        modeInfo.color = rm.fluxClock.Left < 10f ? ComicUi.Orange : ComicUi.Cyan;

        if (me.lap > lastLap && me.lap > 0)
        {
            lastLap = me.lap;
            if (rm.PrevBest < float.MaxValue)
            {
                float d = me.lastLap - rm.PrevBest;
                delta.text = TimeFormat.Delta(d);
                delta.color = d <= 0f ? ComicUi.Lime : ComicUi.Orange;
            }
            else delta.text = TimeFormat.Lap(me.lastLap);
            deltaTimer = 4f;
        }
        deltaTimer -= dt;
        if (deltaTimer <= 0f) delta.text = "";

        float sp = car.SpeedKmh * (Options.Mph ? 0.621371f : 1f);
        if (Moved(ref shownSpeed, Mathf.RoundToInt(sp))) speed.text = shownSpeed.ToString();
        if (Moved(ref shownGear, car.Gear)) gear.text = car.Gear < 0 ? "R" : car.Gear.ToString();
        flux.rectTransform.sizeDelta = new Vector2(548f * car.Flux, 28f);
        flux.color = car.IsBoosting ? ComicUi.Yellow : ComicUi.Cyan;
        if (Moved(ref shownTags, Save.Data.TagCount(Session.track))) tags.text = $"TAG {shownTags}/{Catalog.TagsPerTrack}";
        if (Moved(ref shownDrift, rm.drift.Active ? rm.drift.Current * 8 + rm.drift.Multiplier : -1))
            combo.text = rm.drift.Active ? $"DRIFT {rm.drift.Current:N0}  x{rm.drift.Multiplier}" : "";

        if (Moved(ref shownCount, rm.CurrentState == RaceManager.State.Countdown ? Mathf.CeilToInt(rm.CountdownLeft) : -1))
            count.text = shownCount < 0 ? "" : shownCount.ToString();
        wrongWay.gameObject.SetActive(me.wrongWay > 1.2f && rm.CurrentState == RaceManager.State.Racing);

        for (int i = 0; i < dots.Count && i < rm.racers.Count; i++)
        {
            var r = rm.racers[i];
            dots[i].enabled = !r.eliminated;
            dots[i].rectTransform.anchoredPosition = ToMap(r.car.transform.position);
            if (r.isPlayer) dots[i].rectTransform.SetAsLastSibling();
        }

        toastTimer -= dt;
        var tc = toast.color;
        toast.color = new Color(tc.r, tc.g, tc.b, Mathf.Clamp01(toastTimer * 2f));
        popCooldown -= dt;
    }

    void Pop(string big, string small, Color color)
    {
        var root = (RectTransform)new GameObject("Pop", typeof(RectTransform)).transform;
        ComicUi.Place(root.gameObject, popLayer, C, new Vector2(0f, 120f), new Vector2(600f, 600f));
        ui.Image(root, color == ComicUi.Pink ? "burst" : "burst_pink", C, Vector2.zero, new Vector2(460f, 460f), color == ComicUi.Pink ? Color.white : color);
        ui.Label(root, big, ComicUi.Title, 130, C, new Vector2(0f, 20f), color == ComicUi.Pink ? ComicUi.Pink : ComicUi.Paper, TextAnchor.MiddleCenter, 900f, C, 6f);
        if (!string.IsNullOrEmpty(small)) ui.Label(root, small, ComicUi.Number, 50, C, new Vector2(0f, -80f), ComicUi.Paper, TextAnchor.MiddleCenter, 700f, C, 4f);
        root.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));
        root.gameObject.AddComponent<Pop>().scale = 0.6f;
        foreach (Transform other in popLayer) if (other != root) Destroy(other.gameObject);
    }

    void Toast(string text)
    {
        toast.text = text;
        toastTimer = 2.5f;
    }

    void Achievement(Achievement a)
    {
        var root = ui.Panel(ui.Root, new Vector2(1f, 0.5f), new Vector2(-40f, 60f + 160f * (achievementCount++ % 3)), new Vector2(520f, 140f), "panel_yellow", new Vector2(1f, 0.5f));
        ui.Image(root, "star_on", new Vector2(0f, 0.5f), new Vector2(24f, 4f), new Vector2(90f, 90f), null, new Vector2(0f, 0.5f));
        ui.Label(root, a.title, ComicUi.Title, 48, TL, new Vector2(130f, -18f), ComicUi.Ink, TextAnchor.UpperLeft, 380f, TL);
        ui.Label(root, a.detail, ComicUi.Light, 26, TL, new Vector2(130f, -76f), ComicUi.Ink, TextAnchor.UpperLeft, 380f, TL);
        root.gameObject.AddComponent<Pop>().life = 4f;
        Sound.Star();
    }

    void Results()
    {
        hud.gameObject.SetActive(false);
        lines.gameObject.SetActive(false);
        resultsRoot = ui.Group(ui.Root, "Results");
        resultsRoot.gameObject.AddComponent<CanvasGroup>();
        resultsRoot.gameObject.AddComponent<PageIn>();
        int p = rm.PlayerPosition;
        string head = Session.mode switch
        {
            Mode.FluxAttack => $"{Mathf.RoundToInt(rm.PlayerRacer.total):N0} METERS!",
            Mode.TimeTrial => "SESSION OVER",
            _ => p == 1 ? "1ST PLACE!" : p == 2 ? "2ND PLACE!" : p == 3 ? "3RD PLACE!" : $"{p}TH PLACE"
        };
        ui.Label(resultsRoot, head, ComicUi.Title, 150, TC, new Vector2(0f, -30f), ComicUi.Yellow, TextAnchor.UpperCenter, 1600f, TC, 7f);
        if (!Session.Solo && p <= 3) ui.Image(resultsRoot, p == 1 ? "trophy_gold" : p == 2 ? "trophy_silver" : "trophy_bronze", TC, new Vector2(0f, -210f), new Vector2(150f, 150f));

        var left = ui.Panel(resultsRoot, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(460f, 640f), "panel", new Vector2(0f, 0.5f));
        ui.Label(left, "RACE", ComicUi.Title, 64, TL, new Vector2(36f, -26f), ComicUi.Ink, TextAnchor.UpperLeft, 400f, TL);
        var rows = new List<(string, string)>
        {
            ("Best lap", TimeFormat.Lap(rm.PlayerRacer.bestLap)),
            ("Drift score", rm.DriftTotal.ToString("N0")),
            ("New tags", rm.NewTags.ToString()),
            ("Credits", $"+{rm.Credits:N0}"),
            ("Bank", Save.Data.credits.ToString("N0")),
        };
        if (!Session.Solo) rows.Insert(0, ("Position", $"{p} / {rm.racers.Count}"));
        for (int i = 0; i < rows.Count; i++)
        {
            ui.Label(left, rows[i].Item1, ComicUi.Body, 32, TL, new Vector2(36f, -120f - i * 76f), ComicUi.Ink, TextAnchor.UpperLeft, 240f, TL);
            ui.Label(left, rows[i].Item2, ComicUi.Number, 30, TR, new Vector2(-40f, -122f - i * 76f), i == 3 ? ComicUi.Pink : ComicUi.Ink, TextAnchor.UpperRight, 240f, TR);
        }

        var right = ui.Panel(resultsRoot, new Vector2(1f, 0.5f), new Vector2(-60f, 0f), new Vector2(460f, 640f), "panel", new Vector2(1f, 0.5f));
        bool gp = Session.mode == Mode.GrandPrix;
        ui.Label(right, gp ? "CUP POINTS" : Session.Solo ? "RECORDS" : "FINISH", ComicUi.Title, 64, TL, new Vector2(36f, -26f), ComicUi.Ink, TextAnchor.UpperLeft, 400f, TL);
        var list = new List<(string, string)>();
        if (gp)
        {
            var pts = new List<(string, int)>();
            foreach (var r in rm.racers) pts.Add((r.name, Session.cupPoints[rm.CarIndex(r)]));
            pts.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            foreach (var x in pts) list.Add(($"{list.Count + 1}. {x.Item1}", x.Item2.ToString()));
        }
        else if (Session.Solo)
        {
            list.Add(("This track", TimeFormat.Lap(Save.Data.BestLap(Session.TrackKey))));
            list.Add(("Flux Attack", $"{Save.Data.fluxAttackBest:N0} m"));
            list.Add(("Tags here", $"{Save.Data.TagCount(Session.track)}/{Catalog.TagsPerTrack}"));
        }
        else foreach (var r in rm.order) list.Add(($"{r.position}. {r.name}", r.eliminated ? "OUT" : r.finished ? TimeFormat.Lap(r.finishTime) : "—"));
        for (int i = 0; i < list.Count; i++)
        {
            ui.Label(right, list[i].Item1, ComicUi.Body, 32, TL, new Vector2(36f, -120f - i * 76f), ComicUi.Ink, TextAnchor.UpperLeft, 260f, TL);
            ui.Label(right, list[i].Item2, ComicUi.Number, 30, TR, new Vector2(-40f, -122f - i * 76f), ComicUi.Ink, TextAnchor.UpperRight, 220f, TR);
        }

        bool more = gp && Session.cupRace < Catalog.Cups[Session.cup].tracks.Length - 1;
        if (gp && !more)
        {
            int best = Save.Data.cupBest[Session.cup];
            ui.Tag(resultsRoot, $"{Catalog.Cups[Session.cup].name} FINISHED  ·  BEST {best}{(best == 1 ? "ST" : best == 2 ? "ND" : best == 3 ? "RD" : "TH")}", new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(0.5f, 0f));
        }
        var b = new Vector2(0.5f, 0f);
        if (gp) firstResult = ui.Button(resultsRoot, more ? "NEXT RACE" : "CUP DONE", b, new Vector2(-220f, 50f), rm.NextRace, 400f, 84f, b);
        else firstResult = ui.Button(resultsRoot, "RETRY", b, new Vector2(-220f, 50f), rm.Restart, 400f, 84f, b);
        ui.Button(resultsRoot, "MENU", b, new Vector2(220f, 50f), rm.Menu, 400f, 84f, b);
        EventSystem.current?.SetSelectedGameObject(firstResult.gameObject);
        Sound.Coin();
    }
}
