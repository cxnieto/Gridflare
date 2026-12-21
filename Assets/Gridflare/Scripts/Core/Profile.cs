using System;
using System.Collections.Generic;

[Serializable]
public class LapEntry
{
    public string key;
    public float time;
}

[Serializable]
public class Profile
{
    public int credits, lifetimeCredits;
    public bool[] cars = new bool[Catalog.Cars.Length];
    public int[] liveries = new int[Catalog.Cars.Length];
    public int[] livery = new int[Catalog.Cars.Length];
    public bool[] tracks = new bool[Catalog.Tracks.Length];
    public bool[] mirrors = new bool[Catalog.Tracks.Length];
    public int[] cupBest = new int[Catalog.Cups.Length];
    public List<LapEntry> laps = new();
    public List<string> tags = new(), achievements = new();
    public int car, races, wins, podiums, drifts, bestDrift, gates, elimWins, hardWins, flawless, dailies, lastDaily, fluxAttackBest;
    public float km;

    public static Profile New()
    {
        var p = new Profile();
        p.cars[0] = p.cars[1] = true;
        for (int i = 0; i < p.liveries.Length; i++) p.liveries[i] = 1;
        p.tracks[0] = true;
        return p;
    }

    public void Earn(int amount)
    {
        if (amount <= 0) return;
        credits += amount;
        lifetimeCredits += amount;
    }

    bool Spend(int price)
    {
        if (credits < price) return false;
        credits -= price;
        return true;
    }

    public bool BuyCar(int i)
    {
        if (cars[i] || !Spend(Catalog.Cars[i].price)) return false;
        return cars[i] = true;
    }

    public bool OwnsLivery(int carIndex, int l) => (liveries[carIndex] & (1 << l)) != 0;

    public bool BuyLivery(int carIndex, int l)
    {
        if (OwnsLivery(carIndex, l) || !Spend(Catalog.LiveryPrice)) return false;
        liveries[carIndex] |= 1 << l;
        return true;
    }

    public bool BuyTrack(int i)
    {
        if (tracks[i] || !Spend(Catalog.Tracks[i].price)) return false;
        return tracks[i] = true;
    }

    public float BestLap(string key)
    {
        foreach (var e in laps) if (e.key == key) return e.time;
        return float.MaxValue;
    }

    public bool RecordLap(string key, float time)
    {
        if (time <= 0f) return false;
        foreach (var e in laps)
        {
            if (e.key != key) continue;
            if (time >= e.time) return false;
            e.time = time;
            return true;
        }
        laps.Add(new LapEntry { key = key, time = time });
        return true;
    }

    public bool CollectTag(int track, int index)
    {
        string id = $"{track}:{index}";
        if (tags.Contains(id)) return false;
        tags.Add(id);
        return true;
    }

    public int TagCount(int track)
    {
        int n = 0;
        foreach (var t in tags) if (t.StartsWith(track + ":")) n++;
        return n;
    }

    public bool CupUnlocked(int cup) => cup == 0 || (cupBest[cup - 1] >= 1 && cupBest[cup - 1] <= 3);

    public void FinishCup(int cup, int position)
    {
        if (cupBest[cup] == 0 || position < cupBest[cup]) cupBest[cup] = position;
        if (Catalog.Cups[cup].mirror || position > 3) return;
        foreach (int t in Catalog.Cups[cup].tracks) tracks[t] = true;
    }

    public void FinishRace(Mode mode, int track, int position, Difficulty difficulty, float distanceKm, int driftCount, int bestCombo, int gatesPassed, bool ledEveryLap)
    {
        races++;
        km += distanceKm;
        drifts += driftCount;
        gates += gatesPassed;
        if (bestCombo > bestDrift) bestDrift = bestCombo;
        if (mode == Mode.TimeTrial || mode == Mode.FluxAttack) return;
        if (position <= 3) podiums++;
        if (position != 1) return;
        wins++;
        mirrors[track] = true;
        if (mode == Mode.Elimination) elimWins++;
        if (difficulty == Difficulty.Hard) hardWins++;
        if (ledEveryLap) flawless++;
    }

    public bool CompleteDaily(int seed)
    {
        if (lastDaily == seed) return false;
        lastDaily = seed;
        dailies++;
        return true;
    }

    public int CarsOwned()
    {
        int n = 0;
        foreach (bool c in cars) if (c) n++;
        return n;
    }

    public int ExtraLiveries()
    {
        int n = 0;
        foreach (int mask in liveries)
            for (int m = mask >> 1; m != 0; m >>= 1) n += m & 1;
        return n;
    }

    public int TimeTrialTracks()
    {
        int n = 0;
        for (int t = 0; t < Catalog.Tracks.Length; t++)
            if (BestLap(Catalog.TrackKey(t, false)) < float.MaxValue || BestLap(Catalog.TrackKey(t, true)) < float.MaxValue) n++;
        return n;
    }
}
