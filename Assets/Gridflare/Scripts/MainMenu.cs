using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    static readonly Color Cyan = new(0.1f, 0.95f, 1f), Panel = new(0.04f, 0.03f, 0.1f, 0.96f);

    Font title, body;
    Text lapsLabel, volumeLabel;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        title = Resources.Load<Font>("Fonts/Orbitron-ExtraBold");
        body = Resources.Load<Font>("Fonts/Rajdhani-Bold");

        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvas = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var root = (RectTransform)canvas.transform;

        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        var logoRect = Place(logo, root, new Vector2(0f, 1f), new Vector2(120f, -110f), new Vector2(900f, 230f));
        logoRect.pivot = new Vector2(0f, 1f);
        logo.GetComponent<RawImage>().texture = Resources.Load<Texture2D>("UI/gridflare_logo");
        logo.GetComponent<RawImage>().raycastTarget = false;

        Label(root, "NEON CIRCUIT RACING", body, 34, new Vector2(140f, -330f), Cyan);

        var race = MakeButton(root, "RACE", new Vector2(140f, -430f), () => SceneManager.LoadScene(1));
        lapsLabel = MakeButton(root, "", new Vector2(140f, -520f), CycleLaps).GetComponentInChildren<Text>();
        volumeLabel = MakeButton(root, "", new Vector2(140f, -610f), CycleVolume).GetComponentInChildren<Text>();
        MakeButton(root, "QUIT", new Vector2(140f, -700f), Quit);
        RefreshLabels();

        Label(root, $"BEST LAP  {RaceSettings.FormatTime(RaceSettings.BestLap)}", title, 28, new Vector2(140f, -820f), Color.white);
        Label(root, "W/S throttle and brake   A/D steer   SPACE handbrake   SHIFT flux boost   C camera   R reset", body, 26,
            new Vector2(140f, -1010f), new Color(1f, 1f, 1f, 0.6f));

        EventSystem.current?.SetSelectedGameObject(race);
    }

    RectTransform Place(GameObject go, RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    Text Label(RectTransform parent, string text, Font font, int size, Vector2 position, Color color)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        Place(go, parent, new Vector2(0f, 1f), position, new Vector2(1600f, size * 1.5f));
        var label = go.GetComponent<Text>();
        label.text = text;
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return label;
    }

    GameObject MakeButton(RectTransform parent, string text, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
        Place(go, parent, new Vector2(0f, 1f), position, new Vector2(420f, 72f));
        go.GetComponent<Image>().color = Cyan;

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        var fillRect = (RectTransform)fill.transform;
        fillRect.SetParent(go.transform, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        fill.GetComponent<Image>().color = Panel;
        fill.GetComponent<Image>().raycastTarget = false;

        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.35f);
        colors.highlightedColor = new Color(1f, 0.25f, 0.65f);
        colors.selectedColor = new Color(1f, 0.25f, 0.65f);
        colors.pressedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(action);

        var label = Label((RectTransform)go.transform, text, title, 30, new Vector2(28f, -16f), Color.white);
        label.rectTransform.sizeDelta = new Vector2(380f, 44f);
        return go;
    }

    void RefreshLabels()
    {
        lapsLabel.text = $"LAPS  {RaceSettings.Laps}";
        volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(RaceSettings.Volume * 100f)}%";
    }

    void CycleLaps()
    {
        int i = System.Array.IndexOf(RaceSettings.LapOptions, RaceSettings.Laps);
        RaceSettings.Laps = RaceSettings.LapOptions[(i + 1) % RaceSettings.LapOptions.Length];
        RefreshLabels();
    }

    void CycleVolume()
    {
        float next = RaceSettings.Volume + 0.2f;
        RaceSettings.Volume = next > 1.01f ? 0f : next;
        RefreshLabels();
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
