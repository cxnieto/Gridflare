using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class RaceHUD : MonoBehaviour
{
    static readonly Color Cyan = new(0.1f, 0.95f, 1f), Pink = new(1f, 0.2f, 0.6f), Dim = new(0f, 0f, 0f, 0.55f);

    RaceManager rm;
    CarController car;
    Font font, display;
    Text pos, lap, time, best, standings, center, sub, speed, gear, status, finish;
    RectTransform rpmFill, fluxFill;
    Image rpmImg, fluxImg;
    GameObject finishPanel;
    string message;
    float messageTimer;
    readonly StringBuilder sb = new();

    void Start()
    {
        rm = RaceManager.Instance;
        car = rm.player;
        car.OnEvent += m => { message = m; messageTimer = 1.6f; };
        font = Resources.Load<Font>("Fonts/Rajdhani-Bold");
        display = Resources.Load<Font>("Fonts/Orbitron-ExtraBold");

        var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var root = (RectTransform)go.transform;

        pos = Label(root, new(0f, 1f), new(40f, -24f), 80, TextAnchor.UpperLeft);
        lap = Label(root, new(0f, 1f), new(44f, -120f), 34, TextAnchor.UpperLeft);
        standings = Label(root, new(0f, 1f), new(44f, -175f), 24, TextAnchor.UpperLeft, 420f);
        time = Label(root, new(1f, 1f), new(-40f, -28f), 48, TextAnchor.UpperRight);
        best = Label(root, new(1f, 1f), new(-40f, -92f), 26, TextAnchor.UpperRight);
        center = Label(root, new(0.5f, 0.5f), new(0f, 140f), 130, TextAnchor.MiddleCenter, 200f);
        sub = Label(root, new(0.5f, 0.5f), new(0f, 40f), 34, TextAnchor.MiddleCenter);
        speed = Label(root, new(1f, 0f), new(-40f, 70f), 120, TextAnchor.LowerRight, 140f);
        Label(root, new(1f, 0f), new(-44f, 40f), 24, TextAnchor.LowerRight).text = "KM/H";
        gear = Label(root, new(1f, 0f), new(-330f, 82f), 84, TextAnchor.LowerRight, 120f);
        rpmFill = Bar(root, new(1f, 0f), new(-40f, 20f), new(440f, 12f), out rpmImg);
        Label(root, new(0f, 0f), new(40f, 92f), 26, TextAnchor.LowerLeft).text = "FLUX";
        fluxFill = Bar(root, new(0f, 0f), new(40f, 60f), new(460f, 24f), out fluxImg);
        status = Label(root, new(0f, 0f), new(40f, 130f), 34, TextAnchor.LowerLeft);

        finishPanel = new GameObject("Finish", typeof(RectTransform), typeof(Image));
        var fr = (RectTransform)finishPanel.transform;
        fr.SetParent(root, false);
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        finishPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        finish = Label(fr, new(0.5f, 0.5f), Vector2.zero, 40, TextAnchor.MiddleCenter, 600f);
        finishPanel.SetActive(false);
    }

    Text Label(RectTransform parent, Vector2 anchor, Vector2 position, int size, TextAnchor align, float height = 0f)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(900f, height > 0f ? height : size * 1.4f);
        var t = go.GetComponent<Text>();
        t.font = size >= 48 ? display : font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        go.GetComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
        return t;
    }

    static RectTransform Bar(RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size, out Image fill)
    {
        var bg = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)bg.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        var bgImg = bg.GetComponent<Image>();
        bgImg.color = Dim;
        bgImg.raycastTarget = false;

        var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        var fr = (RectTransform)f.transform;
        fr.SetParent(rt, false);
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = new Vector2(0f, 1f);
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        fill = f.GetComponent<Image>();
        fill.color = Cyan;
        fill.raycastTarget = false;
        return fr;
    }

    void Update()
    {
        var me = rm.PlayerRacer;
        if (me == null) return;

        pos.text = $"P{me.position}<size=40>/{rm.racers.Count}</size>";
        lap.text = $"LAP {Mathf.Clamp(me.lap + 1, 1, rm.laps)}/{rm.laps}";
        time.text = Format(me.finished ? me.finishTime : rm.RaceTime);
        best.text = $"LAST {Format(me.lastLap)}   BEST {Format(me.bestLap)}";

        sb.Clear();
        foreach (var r in rm.racers)
        {
            string line = $"{r.position}  {r.name}";
            if (r == me) sb.Append("<color=#19F2FF>").Append(line).Append("</color>\n");
            else sb.Append(line).Append('\n');
        }
        standings.text = sb.ToString();

        speed.text = Mathf.RoundToInt(car.SpeedKmh).ToString();
        gear.text = car.Gear < 0 ? "R" : car.Gear.ToString();
        float rpm01 = Mathf.Clamp01(car.Rpm / car.redline);
        rpmFill.anchorMax = new Vector2(rpm01, 1f);
        rpmImg.color = rpm01 > 0.9f ? Pink : Color.white;
        fluxFill.anchorMax = new Vector2(car.Flux, 1f);
        fluxImg.color = car.IsBoosting ? Pink : Cyan;
        status.text = car.IsBoosting ? "<color=#FF3399>FLUX BOOST</color>"
            : car.IsDrafting ? "SLIPSTREAM"
            : car.IsDrifting ? "DRIFT"
            : car.Flux > 0.99f ? "FLUX FULL - HOLD SHIFT" : "";

        messageTimer -= Time.unscaledDeltaTime;
        center.fontSize = 130;
        if (rm.Paused)
        {
            center.text = "PAUSED";
            sub.text = "ESC resume   ENTER restart   M menu";
        }
        else if (rm.CurrentState == RaceManager.State.Countdown)
        {
            center.text = Mathf.CeilToInt(rm.CountdownLeft).ToString();
            sub.text = "GRIDFLARE  -  drift, draft and hit gates to charge FLUX";
        }
        else if (me.wrongWay > 1f)
        {
            center.text = "<color=#FF3399>WRONG WAY</color>";
            sub.text = "R to reset";
        }
        else
        {
            center.fontSize = 72;
            center.text = messageTimer > 0f ? message : "";
            sub.text = "";
        }

        finishPanel.SetActive(me.finished);
        if (me.finished)
            finish.text = $"FINISHED  P{me.position}\n\nTIME  {Format(me.finishTime)}\nBEST LAP  {Format(me.bestLap)}\nRECORD  {Format(RaceSettings.BestLap)}\n\nENTER  race again     M  menu";
    }

    static string Format(float t) => RaceSettings.FormatTime(t);
}
