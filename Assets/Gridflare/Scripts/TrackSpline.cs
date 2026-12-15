using UnityEngine;

public class TrackSpline : MonoBehaviour
{
    public Vector3[] controlPoints;
    public float sampleSpacing = 2f;

    Vector3[] points, tangents;
    float step;

    public float Length { get; private set; }
    public int Count { get { EnsureBaked(); return points.Length; } }

    void Awake() => Bake();
    void OnValidate() => points = null;

    void EnsureBaked() { if (points == null || points.Length == 0) Bake(); }

    public void Bake()
    {
        int n = controlPoints.Length, sub = 64, m = n * sub;
        var dense = new Vector3[m];
        for (int i = 0; i < n; i++)
            for (int k = 0; k < sub; k++)
                dense[i * sub + k] = CatmullRom(controlPoints[(i - 1 + n) % n], controlPoints[i], controlPoints[(i + 1) % n], controlPoints[(i + 2) % n], k / (float)sub);

        var cum = new float[m + 1];
        for (int i = 0; i < m; i++) cum[i + 1] = cum[i] + Vector3.Distance(dense[i], dense[(i + 1) % m]);
        Length = cum[m];

        int count = Mathf.Max(8, Mathf.RoundToInt(Length / sampleSpacing));
        step = Length / count;
        points = new Vector3[count];
        tangents = new Vector3[count];
        for (int s = 0, j = 0; s < count; s++)
        {
            float target = s * step;
            while (j < m - 1 && cum[j + 1] < target) j++;
            float t = (target - cum[j]) / Mathf.Max(cum[j + 1] - cum[j], 1e-5f);
            points[s] = Vector3.Lerp(dense[j], dense[(j + 1) % m], t);
        }
        for (int s = 0; s < count; s++)
            tangents[s] = (points[(s + 1) % count] - points[(s - 1 + count) % count]).normalized;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
    {
        float t0 = 0f;
        float t1 = t0 + Mathf.Sqrt(Vector3.Distance(p0, p1));
        float t2 = t1 + Mathf.Sqrt(Vector3.Distance(p1, p2));
        float t3 = t2 + Mathf.Sqrt(Vector3.Distance(p2, p3));
        float t = Mathf.Lerp(t1, t2, u);
        Vector3 a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
        Vector3 a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
        Vector3 a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
        Vector3 b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2;
        Vector3 b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3;
        return (t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2;
    }

    public float Wrap(float d) { EnsureBaked(); return (d % Length + Length) % Length; }

    int Index(int i) => (i % points.Length + points.Length) % points.Length;

    public Vector3 PointAt(float d)
    {
        float f = Wrap(d) / step; int i = (int)f;
        return Vector3.Lerp(points[Index(i)], points[Index(i + 1)], f - i);
    }

    public Vector3 TangentAt(float d)
    {
        float f = Wrap(d) / step; int i = (int)f;
        return Vector3.Lerp(tangents[Index(i)], tangents[Index(i + 1)], f - i).normalized;
    }

    public Vector3 RightAt(float d) => Vector3.Cross(Vector3.up, TangentAt(d)).normalized;

    public float CurvatureAt(float d)
    {
        Vector3 a = TangentAt(d - 5f), b = TangentAt(d + 5f);
        a.y = b.y = 0f;
        return Vector3.Angle(a, b) * Mathf.Deg2Rad / 10f;
    }

    public float Project(Vector3 p, ref int hint)
    {
        EnsureBaked();
        int n = points.Length, best = 0;
        float bestSqr = float.MaxValue;
        int from = hint < 0 ? 0 : hint - 30, to = hint < 0 ? n : hint + 30;
        for (int k = from; k < to; k++)
        {
            int i = Index(k);
            float sq = (points[i] - p).sqrMagnitude;
            if (sq < bestSqr) { bestSqr = sq; best = i; }
        }
        hint = best;
        float result = best * step;
        bestSqr = float.MaxValue;
        for (int k = best - 1; k <= best; k++)
        {
            Vector3 a = points[Index(k)], b = points[Index(k + 1)];
            float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            float sq = (a + (b - a) * t - p).sqrMagnitude;
            if (sq < bestSqr) { bestSqr = sq; result = (k + t) * step; }
        }
        return Wrap(result);
    }

    void OnDrawGizmos()
    {
        if (controlPoints == null || controlPoints.Length < 4) return;
        EnsureBaked();
        Gizmos.color = Color.cyan;
        for (int i = 0; i < points.Length; i++) Gizmos.DrawLine(points[i], points[Index(i + 1)]);
    }
}
