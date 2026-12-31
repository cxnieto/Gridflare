using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// The options and the keys. The menu and the pause show the same two cards.
public class OptionsPages : MonoBehaviour
{
    static readonly Vector2 C = new(0.5f, 0.5f), TC = new(0.5f, 1f), BC = new(0.5f, 0f);
    static readonly string[] does = { "THROTTLE", "BRAKE", "LEFT", "RIGHT", "HANDBRAKE", "BOOST", "LOOK BACK", "CAMERA", "RESET CAR" };

    ComicUi ui;
    RectTransform card;
    Action leave;
    bool racing;
    int asking = -1, sure;
    readonly List<Text> names = new();

    public static OptionsPages Make(ComicUi ui, RectTransform on, bool racing, Action leave)
    {
        var p = on.gameObject.AddComponent<OptionsPages>();
        (p.ui, p.racing, p.leave) = (ui, racing, leave);
        if (racing) ui.Button(on, "BACK", Vector2.zero, new Vector2(80f, 50f), p.Back, 300f, 76f, Vector2.zero);
        p.Main(0);
        return p;
    }

    /// One step out: from a key to the keys, from the keys to the options and from there to where it came from.
    public void Back()
    {
        if (asking >= 0) { asking = -1; Keys(0); }
        else if (names.Count > 0) Main(0);
        else { PlayerPrefs.Save(); leave(); }
    }

    RectTransform Card(float height)
    {
        if (card) Destroy(card.gameObject);
        names.Clear();
        return card = ui.Panel(transform, C, new Vector2(0f, -20f), new Vector2(760f, height), "panel");
    }

    void Main(int at)
    {
        var c = Card(racing ? 800f : 880f);
        var rows = new List<Button>();
        void Row(string text, Action change)
        {
            int i = rows.Count;
            rows.Add(ui.Button(c, text, TC, new Vector2(-6f, -34f - i * 82f), () => { change(); if (names.Count == 0) Main(i); }, 640f, 70f, TC));
        }
        static float Step(float v) => v >= 0.99f ? 0f : Mathf.Min(1f, v + 0.2f);
        Row($"MUSIC  {Mathf.RoundToInt(Options.Music * 100f)}%", () => Options.Music = Step(Options.Music));
        Row($"EFFECTS  {Mathf.RoundToInt(Options.Sfx * 100f)}%", () => Options.Sfx = Step(Options.Sfx));
        Row($"FIELD OF VIEW  {Options.Fov:0}", () => Options.Fov = Options.Fov >= 75f ? 50f : Options.Fov + 5f);
        Row($"UNITS  {(Options.Mph ? "MPH" : "KM/H")}", () => Options.Mph = !Options.Mph);
        Row($"GRAPHICS  {QualityName(Options.Quality)}", () => Options.Quality = (Options.Quality + 1) % QualitySettings.names.Length);
        Row($"VSYNC  {(Options.Sync ? "ON" : "OFF")}", () => Options.Sync = !Options.Sync);
        Row($"VIBRATION  {(Options.Rumble ? "ON" : "OFF")}", () => Options.Rumble = !Options.Rumble);
        Row($"CAMERA SHAKE  {(Options.Shake ? "ON" : "OFF")}", () => Options.Shake = !Options.Shake);
        Row("KEYS", () => Keys(0));
        if (!racing) Row(sure == 0 ? "RESET PROGRESS" : "PRESS AGAIN TO ERASE", () =>
        {
            if (++sure < 2) return;
            Save.Reset();
            sure = 0;
        });

        if (at != rows.Count - 1) sure = 0;
        EventSystem.current?.SetSelectedGameObject(rows[at].gameObject);
    }

    static string QualityName(int q)
    {
        string n = QualitySettings.names[Mathf.Clamp(q, 0, QualitySettings.names.Length - 1)];
        return n.Contains("Mobile") ? "LOW" : n.Contains("PC") ? "HIGH" : n.ToUpper();
    }

    void Keys(int at)
    {
        var c = Card(880f);
        var rows = new List<Button>();
        for (int i = 0; i < does.Length; i++)
        {
            int k = i;
            var b = ui.Button(c, does[i], TC, new Vector2(-6f, -34f - i * 78f), () => { asking = k; names[k].text = "PRESS A KEY"; }, 640f, 68f, TC);
            var label = b.GetComponentInChildren<Text>();
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.anchoredPosition = new Vector2(26f, 2f);
            var key = ui.Label(b.transform, Controls.Name((Act)i), ComicUi.Number, 32, new Vector2(1f, 0.5f), new Vector2(-34f, 2f), ComicUi.Pink, TextAnchor.MiddleRight, 340f);
            var line = key.gameObject.AddComponent<Outline>();
            (line.effectColor, line.effectDistance) = (ComicUi.Paper, new Vector2(2f, -2f));
            names.Add(key);
            rows.Add(b);
        }
        rows.Add(ui.Button(c, "AS THEY WERE", TC, new Vector2(-6f, -34f - does.Length * 78f), () => { Controls.Usual(); Keys(0); }, 640f, 68f, TC));
        ui.Label(c, "The arrows always drive too", ComicUi.Light, 24, BC, new Vector2(0f, 22f), ComicUi.Grey, TextAnchor.LowerCenter, 700f, BC);
        EventSystem.current?.SetSelectedGameObject(rows[at].gameObject);
    }

    void Update()
    {
        if (asking < 0) return;
        var k = Controls.Typed();
        if (k == Key.None) return;
        int at = asking;
        // the arrows already drive, and Enter chooses
        if (k is not (Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow or Key.Enter)) Controls.Set((Act)at, k);
        asking = -1;
        Sound.Coin();
        Keys(at);
    }
}
