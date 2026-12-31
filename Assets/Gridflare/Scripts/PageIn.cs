using UnityEngine;

/// Slides a page in from the side, also while the race is stopped.
[RequireComponent(typeof(CanvasGroup))]
public class PageIn : MonoBehaviour
{
    const float Seconds = 0.16f;
    CanvasGroup all;
    float t;

    void Awake() { all = GetComponent<CanvasGroup>(); Show(); }

    void Update()
    {
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Seconds);
        Show();
        if (t >= 1f) Destroy(this);
    }

    void Show()
    {
        float k = 1f - (1f - t) * (1f - t);
        all.alpha = k;
        ((RectTransform)transform).anchoredPosition = new Vector2(-60f * (1f - k), 0f);
    }
}
