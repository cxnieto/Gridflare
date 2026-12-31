using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class ComicUi
{
    public static readonly Color Ink = Hex("141018"), Paper = Hex("FFF8E7"), Yellow = Hex("FFE600"), Pink = Hex("FF2E88"), Cyan = Hex("19E3FF"),
        Orange = Hex("FF5A1F"), Lime = Hex("7CFF4F"), Purple = Hex("3A1D8F"), Grey = Hex("8C8494");

    public static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;

    public readonly RectTransform Root;
    public static Font Title => Load("Fonts/Bangers-Regular");
    public static Font Number => Load("Fonts/Bungee-Regular");
    public static Font Body => Load("Fonts/Rubik-Bold");
    public static Font Light => Load("Fonts/Rubik-Medium");

    static readonly System.Collections.Generic.Dictionary<string, Object> cache = new();
    static Font Load(string path) => Get<Font>(path);
    static T Get<T>(string path) where T : Object
    {
        if (!cache.TryGetValue(path, out var o) || !o) cache[path] = o = Resources.Load<T>(path);
        return (T)o;
    }
    public static Sprite Sprite(string name) => Get<Sprite>("UI/" + name);

    public ComicUi(string name, int order)
    {
        if (!Object.FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Root = (RectTransform)go.transform;
    }

    public static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot ?? anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public RectTransform Group(Transform parent, string name = "Group")
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    public Image Image(Transform parent, string sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color? color = null, Vector2? pivot = null)
    {
        var go = new GameObject(sprite, typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = Sprite(sprite);
        bool sliced = img.sprite && img.sprite.border != Vector4.zero;
        img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        img.preserveAspect = !sliced && sprite != "white";
        img.color = color ?? Color.white;
        img.raycastTarget = false;
        Place(go, parent, anchor, pos, size, pivot);
        return img;
    }

    public Text Label(Transform parent, string text, Font font, int size, Vector2 anchor, Vector2 pos, Color color,
        TextAnchor align = TextAnchor.MiddleLeft, float width = 900f, Vector2? pivot = null, float outline = 0f)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        Place(go, parent, anchor, pos, new Vector2(width, size * 1.25f), pivot);
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        if (outline > 0f)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(outline, -outline);
            var s = go.AddComponent<Shadow>();
            s.effectColor = Ink;
            s.effectDistance = new Vector2(outline * 1.6f, -outline * 1.6f);
        }
        return t;
    }

    public Text Paragraph(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, Color color, Vector2? pivot = null)
    {
        var t = Label(parent, text, Light, size, anchor, pos, color, TextAnchor.UpperLeft, box.x, pivot);
        t.rectTransform.sizeDelta = box;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    public RectTransform Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string kind = "panel", Vector2? pivot = null) =>
        Image(parent, kind, anchor, pos, size, null, pivot).rectTransform;

    public RectTransform Tag(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2? pivot = null)
    {
        float w = text.Length * 15f + 56f;
        var tag = Image(parent, "tag", anchor, pos, new Vector2(w, 46f), null, pivot).rectTransform;
        Label(tag, text, Body, 26, new Vector2(0.5f, 0.5f), Vector2.zero, Yellow, TextAnchor.MiddleCenter, w);
        return tag;
    }

    public Button Button(Transform parent, string text, Vector2 anchor, Vector2 pos, UnityAction action, float width = 520f, float height = 76f, Vector2? pivot = null)
    {
        var img = Image(parent, "button", anchor, pos, new Vector2(width, height), null, pivot);
        img.raycastTarget = true;
        img.name = text;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("button_on");
        b.spriteState = new SpriteState { selectedSprite = on, pressedSprite = on };
        b.targetGraphic = img;
        b.onClick.AddListener(Sound.Click);
        if (action != null) b.onClick.AddListener(action);
        var label = Label(img.rectTransform, text, Title, (int)(height * 0.6f), new Vector2(0.5f, 0.5f), new Vector2(-4f, 2f), Ink, TextAnchor.MiddleCenter, width);
        img.gameObject.AddComponent<ComicButton>().label = label;
        return b;
    }

    /// A card that works as a button. It turns yellow when it is chosen.
    public RectTransform Card(Transform parent, string name, Vector2 pos, Vector2 size, UnityAction action, string kind = "panel")
    {
        var img = Image(parent, kind, new Vector2(0f, 1f), pos + new Vector2(size.x, -size.y) * 0.5f, size, null, new Vector2(0.5f, 0.5f));
        img.raycastTarget = true;
        img.name = name;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("panel_yellow");
        b.spriteState = new SpriteState { selectedSprite = on, pressedSprite = on };
        b.targetGraphic = img;
        b.onClick.AddListener(Sound.Click);
        b.onClick.AddListener(action);
        img.gameObject.AddComponent<ComicButton>().grow = 1.03f;
        return img.rectTransform;
    }

    public void Credits(Transform parent, Vector2 anchor, Vector2 pos, out Text value)
    {
        Image(parent, "coin", anchor, pos, new Vector2(56f, 56f), null, new Vector2(1f, 0.5f));
        value = Label(parent, "", Number, 40, anchor, pos + new Vector2(10f, 0f), Yellow, TextAnchor.MiddleLeft, 300f, new Vector2(0f, 0.5f), 3f);
    }

    public Image Pips(Transform parent, int value, Vector2 anchor, Vector2 pos)
    {
        Image last = null;
        for (int i = 0; i < 5; i++) last = Image(parent, i < value ? "pip_on" : "pip_off", anchor, pos + new Vector2(i * 46f, 0f), new Vector2(42f, 56f), null, new Vector2(0f, 0.5f));
        return last;
    }
}

public class ComicButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    public Text label;
    public float grow = 1.05f;
    bool selected;
    Selectable sel;

    void Awake() => sel = GetComponent<Selectable>();
    void OnEnable() { selected = false; transform.localScale = Vector3.one; }

    void Update()
    {
        bool lit = selected && sel && sel.interactable;
        if (label) label.color = sel && !sel.interactable ? ComicUi.Grey : lit ? ComicUi.Paper : ComicUi.Ink;
        float target = lit ? grow : 1f;
        transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 16f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(transform.localEulerAngles.z > 180f ? transform.localEulerAngles.z - 360f : transform.localEulerAngles.z, lit ? 1.5f : 0f, Time.unscaledDeltaTime * 16f));
    }

    public void OnSelect(BaseEventData e) { selected = true; Sound.Hover(); }
    public void OnDeselect(BaseEventData e) => selected = false;
    /// The mouse chooses like the gamepad, so there is only one button lit.
    public void OnPointerEnter(PointerEventData e) { if (sel && sel.interactable && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject); }
}

public class Pop : MonoBehaviour
{
    public float life = 1.2f, scale = 1f;
    float t;
    CanvasGroup group;

    void Awake() => group = gameObject.AddComponent<CanvasGroup>();

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float s = t < 0.15f ? Mathf.Lerp(0.3f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.15f) / 0.1f));
        transform.localScale = Vector3.one * (s * scale);
        group.alpha = Mathf.Clamp01((life - t) / 0.3f);
        if (t >= life) Destroy(gameObject);
    }
}
