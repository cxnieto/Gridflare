using System;
using System.Collections.Generic;

public readonly struct Achievement
{
    public readonly string id, title, detail;
    public readonly Func<Profile, bool> done;
    public Achievement(string id, string title, string detail, Func<Profile, bool> done) { this.id = id; this.title = title; this.detail = detail; this.done = done; }
}

public static class Achievements
{
    public static readonly Achievement[] All =
    {
        new("race1", "GREEN LIGHT", "Finish a race", p => p.races >= 1),
        new("races25", "REGULAR", "Finish 25 races", p => p.races >= 25),
        new("win1", "FIRST FLAG", "Win a race", p => p.wins >= 1),
        new("win10", "HEADLINER", "Win 10 races", p => p.wins >= 10),
        new("podium5", "BOX SEAT", "Reach the podium 5 times", p => p.podiums >= 5),
        new("km100", "ODOMETER", "Drive 100 km", p => p.km >= 100f),
        new("km500", "NIGHT SHIFT", "Drive 500 km", p => p.km >= 500f),
        new("drift1k", "SIDEWAYS", "Bank a 1,000 point drift", p => p.bestDrift >= 1000),
        new("drift5k", "SMOKE SHOW", "Bank a 5,000 point drift", p => p.bestDrift >= 5000),
        new("drifts100", "TIRE BILL", "Bank 100 drifts", p => p.drifts >= 100),
        new("gates50", "GATEKEEPER", "Pass 50 flux gates", p => p.gates >= 50),
        new("gates250", "FLUX HUNGRY", "Pass 250 flux gates", p => p.gates >= 250),
        new("tag1", "SPRAY CAN", "Find a graffiti tag", p => p.tags.Count >= 1),
        new("tag10", "BOMBER", "Find 10 graffiti tags", p => p.tags.Count >= 10),
        new("tagAll", "ALL CITY", "Find every graffiti tag", p => p.tags.Count >= Catalog.Tracks.Length * Catalog.TagsPerTrack),
        new("cars3", "GARAGE", "Own 3 cars", p => p.CarsOwned() >= 3),
        new("carsAll", "FULL GRID", "Own every car", p => p.CarsOwned() >= Catalog.Cars.Length),
        new("livery5", "PAINT SHOP", "Buy 5 liveries", p => p.ExtraLiveries() >= 5),
        new("tracksAll", "CITY PASS", "Unlock every district", p => Array.TrueForAll(p.tracks, t => t)),
        new("cup0", "ROOKIE GOLD", "Win the Rookie Cup", p => p.cupBest[0] == 1),
        new("cup1", "PRO GOLD", "Win the Pro Cup", p => p.cupBest[1] == 1),
        new("cup2", "MIRROR GOLD", "Win the Mirror Cup", p => p.cupBest[2] == 1),
        new("elim", "LAST ONE STANDING", "Win an elimination", p => p.elimWins >= 1),
        new("flux2k", "FLUX ATTACK", "Cover 2,000 m in Flux Attack", p => p.fluxAttackBest >= 2000),
        new("daily1", "CLOCKED IN", "Finish a daily run", p => p.dailies >= 1),
        new("daily7", "WEEK ON THE GRID", "Finish 7 daily runs", p => p.dailies >= 7),
        new("ttAll", "STOPWATCH", "Set a time trial lap on every district", p => p.TimeTrialTracks() >= Catalog.Tracks.Length),
        new("hard", "NO MERCY", "Win a race on Hard", p => p.hardWins >= 1),
        new("credits10k", "BANKROLL", "Earn 10,000 credits", p => p.lifetimeCredits >= 10000),
        new("flawless", "WIRE TO WIRE", "Win leading every lap", p => p.flawless >= 1),
    };

    public static List<Achievement> Evaluate(Profile p)
    {
        var fresh = new List<Achievement>();
        foreach (var a in All)
        {
            if (p.achievements.Contains(a.id) || !a.done(p)) continue;
            p.achievements.Add(a.id);
            fresh.Add(a);
        }
        return fresh;
    }
}
