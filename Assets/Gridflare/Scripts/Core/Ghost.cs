using System.Collections.Generic;
using UnityEngine;

public class Ghost
{
    public const float Interval = 0.1f;

    readonly List<float> data = new();

    public int Frames => data.Count / 7;
    public float Duration => Frames > 0 ? (Frames - 1) * Interval : 0f;

    public void Add(Vector3 p, Quaternion r)
    {
        data.Add(p.x); data.Add(p.y); data.Add(p.z);
        data.Add(r.x); data.Add(r.y); data.Add(r.z); data.Add(r.w);
    }

    public void Clear() => data.Clear();

    public bool Sample(float t, out Vector3 position, out Quaternion rotation)
    {
        position = default;
        rotation = Quaternion.identity;
        if (Frames < 2 || t < 0f || t > Duration) return false;
        float f = t / Interval;
        int i = Mathf.Min((int)f, Frames - 2);
        float u = f - i;
        position = Vector3.Lerp(Pos(i), Pos(i + 1), u);
        rotation = Quaternion.Slerp(Rot(i), Rot(i + 1), u);
        return true;
    }

    Vector3 Pos(int i) => new(data[i * 7], data[i * 7 + 1], data[i * 7 + 2]);
    Quaternion Rot(int i) => new(data[i * 7 + 3], data[i * 7 + 4], data[i * 7 + 5], data[i * 7 + 6]);

    public float[] ToArray() => data.ToArray();

    public static Ghost From(float[] values)
    {
        var g = new Ghost();
        if (values != null && values.Length % 7 == 0) g.data.AddRange(values);
        return g;
    }
}
