public static class TimeFormat
{
    public static string Lap(float t) => t >= 1e6f || t < 0f ? "--:--.---" : $"{(int)(t / 60f):00}:{t % 60f:00.000}";

    public static string Delta(float d) => (d < 0f ? "-" : "+") + $"{System.Math.Abs(d):0.000}";
}
