using System;

public enum Difficulty { Easy, Normal, Hard }
public enum Mode { QuickRace, GrandPrix, TimeTrial, Elimination, FluxAttack, Daily }

[Serializable]
public struct CarSpec
{
    public string name, tagline;
    public int speed, accel, handling, flux, price;
    public CarSpec(string name, string tagline, int speed, int accel, int handling, int flux, int price)
    {
        this.name = name; this.tagline = tagline; this.speed = speed; this.accel = accel; this.handling = handling; this.flux = flux; this.price = price;
    }
}

public struct TrackSpec
{
    public string name, district;
    public int price;
    public TrackSpec(string name, string district, int price) { this.name = name; this.district = district; this.price = price; }
}

public struct CupSpec
{
    public string name;
    public int[] tracks;
    public bool mirror;
    public Difficulty difficulty;
    public CupSpec(string name, int[] tracks, bool mirror, Difficulty difficulty) { this.name = name; this.tracks = tracks; this.mirror = mirror; this.difficulty = difficulty; }
}

public struct Rival
{
    public string name, quote;
    public float skill, aggression;
    public Rival(string name, string quote, float skill, float aggression) { this.name = name; this.quote = quote; this.skill = skill; this.aggression = aggression; }
}

public static class Catalog
{
    public const int LiveriesPerCar = 4, LiveryPrice = 400, TagsPerTrack = 5;

    public static readonly CarSpec[] Cars =
    {
        new("VOLT", "Does everything. Brags about none of it.", 3, 3, 3, 3, 0),
        new("KITE", "Light, twitchy, sticks to corners.", 2, 4, 5, 3, 0),
        new("BRICK", "Slow to start. Impossible to stop.", 5, 2, 2, 3, 1500),
        new("HEX", "Built around the flux tank.", 3, 3, 3, 5, 2500),
        new("ROOK", "Off the line before the light goes green.", 3, 5, 3, 2, 3500),
        new("APEX", "The original. Still the fastest thing on the grid.", 5, 4, 4, 4, 6000),
    };

    public static readonly string[,] Liveries =
    {
        { "19E3FF", "FF2E88" }, { "FFE600", "15131F" }, { "FF5A1F", "FFFFFF" }, { "7CFF4F", "3A1D8F" },
    };

    public static readonly TrackSpec[] Tracks =
    {
        new("NEON DOCKS", "Harbor district", 0),
        new("SKYLINE RUN", "Elevated freeway", 1000),
        new("MARKET MAZE", "Night market", 2000),
        new("DUSTLINE CANYON", "Spillway canyon", 3000),
    };

    public static readonly CupSpec[] Cups =
    {
        new("ROOKIE CUP", new[] { 0, 1, 2, 3 }, false, Difficulty.Easy),
        new("PRO CUP", new[] { 2, 0, 3, 1 }, false, Difficulty.Normal),
        new("MIRROR CUP", new[] { 3, 1, 0, 2 }, true, Difficulty.Hard),
    };

    public static readonly Rival[] Rivals =
    {
        new("NOVA", "Keep up or keep out of my mirrors.", 1.02f, 0.6f),
        new("DREDGE", "I don't brake. The walls do.", 0.97f, 1f),
        new("PIXIE", "Saw your line. Cute.", 1.04f, 0.3f),
        new("CINDER", "Every corner is a drift if you're brave.", 0.99f, 0.8f),
        new("MOTH", "Lights on, mind off.", 0.95f, 0.5f),
    };

    public static readonly int[] Points = { 10, 8, 6, 4, 2, 1 };
    public static readonly int[] Payout = { 1000, 700, 500, 300, 200, 100 };

    public static float SkillScale(Difficulty d) => d switch { Difficulty.Easy => 0.9f, Difficulty.Hard => 1.08f, _ => 1f };
    public static float CreditScale(Difficulty d) => d switch { Difficulty.Easy => 0.8f, Difficulty.Hard => 1.3f, _ => 1f };

    public static int PointsFor(int position) => position >= 1 && position <= Points.Length ? Points[position - 1] : 0;

    public static int RaceCredits(int position, Difficulty d, int driftScore, int newTags)
    {
        int place = position >= 1 && position <= Payout.Length ? Payout[position - 1] : 0;
        return (int)System.Math.Round(place * CreditScale(d)) + driftScore / 50 + newTags * 150;
    }

    public static string TrackKey(int track, bool mirror) => mirror ? $"{track}m" : track.ToString();
}
