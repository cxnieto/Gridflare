using System;

public readonly struct DailyRun
{
    public readonly int track, car, laps, seed;
    public readonly bool mirror;
    public DailyRun(int track, bool mirror, int car, int laps, int seed) { this.track = track; this.mirror = mirror; this.car = car; this.laps = laps; this.seed = seed; }
}

public static class Daily
{
    public static int Seed(DateTime day) => day.Year * 10000 + day.Month * 100 + day.Day;

    public static DailyRun For(DateTime day)
    {
        int seed = Seed(day);
        var rng = new Random(seed);
        return new DailyRun(rng.Next(Catalog.Tracks.Length), rng.Next(2) == 1, rng.Next(Catalog.Cars.Length), 2 + rng.Next(3), seed);
    }
}
