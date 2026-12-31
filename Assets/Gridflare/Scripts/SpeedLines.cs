using UnityEngine;
using UnityEngine.UI;

/// Lines of ink from the edges of the panel towards the road. They are drawn again a few times a second, like the next page.
public class SpeedLines : MaskableGraphic
{
    const int Lines = 34;
    float power, due;
    int page;

    public void Set(float to, float dt)
    {
        power = Mathf.MoveTowards(power, to, dt * 2.5f);
        enabled = power > 0.01f;
        if ((due -= dt) > 0f || !enabled) return;
        due = 0.055f;
        page++;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r = rectTransform.rect;
        float reach = r.size.magnitude * 0.52f;
        var rng = new System.Random(page);
        for (int i = 0; i < Lines; i++)
        {
            float a = (i + (float)rng.NextDouble()) / Lines * Mathf.PI * 2f, wide = (0.006f + 0.014f * (float)rng.NextDouble()) * power;
            float from = reach * Mathf.Lerp(1f, 0.56f + 0.2f * (float)rng.NextDouble(), power);
            Vector2 At(float angle, float d) => new Vector2(Mathf.Cos(angle) * d, Mathf.Sin(angle) * d * 0.8f);
            int v = vh.currentVertCount;
            vh.AddVert(At(a, from), color, Vector2.zero);
            vh.AddVert(At(a - wide, reach * 1.3f), color, Vector2.zero);
            vh.AddVert(At(a + wide, reach * 1.3f), color, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2);
        }
    }
}
