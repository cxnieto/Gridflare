using UnityEngine;
using UnityEngine.UI;

public class Minimap : MaskableGraphic
{
    public Vector2[] points;
    public float width = 7f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (points == null || points.Length < 2) return;
        int n = points.Length;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = points[i], b = points[(i + 1) % n];
            Vector2 d = (b - a).normalized, nrm = new(-d.y, d.x);
            int v = vh.currentVertCount;
            Add(vh, a - nrm * width * 0.5f); Add(vh, a + nrm * width * 0.5f); Add(vh, b + nrm * width * 0.5f); Add(vh, b - nrm * width * 0.5f);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }

    void Add(VertexHelper vh, Vector2 p) => vh.AddVert(p, color, Vector2.zero);
}
