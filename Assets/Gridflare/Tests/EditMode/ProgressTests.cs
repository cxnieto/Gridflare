using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class ProgressTests
{
    [Test]
    public void NewProfileStartsWithTwoCarsAndTheDocks()
    {
        var p = Profile.New();
        Assert.AreEqual(2, p.CarsOwned());
        Assert.IsTrue(p.tracks[0]);
        Assert.IsFalse(p.tracks[1]);
        Assert.IsTrue(p.OwnsLivery(3, 0));
        Assert.AreEqual(0, p.ExtraLiveries());
    }

    [Test]
    public void BuyingNeedsCreditsAndOnlyChargesOnce()
    {
        var p = Profile.New();
        Assert.IsFalse(p.BuyCar(2));
        p.Earn(2000);
        Assert.IsTrue(p.BuyCar(2));
        Assert.AreEqual(500, p.credits);
        Assert.IsFalse(p.BuyCar(2));
        Assert.AreEqual(500, p.credits);
        Assert.IsTrue(p.BuyLivery(2, 3));
        Assert.AreEqual(100, p.credits);
        Assert.AreEqual(1, p.ExtraLiveries());
        Assert.AreEqual(2000, p.lifetimeCredits);
    }

    [Test]
    public void KeepsOnlyFasterLaps()
    {
        var p = Profile.New();
        Assert.IsTrue(p.RecordLap("0", 70f));
        Assert.IsFalse(p.RecordLap("0", 75f));
        Assert.IsTrue(p.RecordLap("0", 68f));
        Assert.AreEqual(68f, p.BestLap("0"));
        Assert.AreEqual(float.MaxValue, p.BestLap("0m"));
    }

    [Test]
    public void TagsCountOncePerTrack()
    {
        var p = Profile.New();
        Assert.IsTrue(p.CollectTag(1, 2));
        Assert.IsFalse(p.CollectTag(1, 2));
        p.CollectTag(1, 4);
        p.CollectTag(2, 0);
        Assert.AreEqual(2, p.TagCount(1));
        Assert.AreEqual(1, p.TagCount(2));
    }

    [Test]
    public void CupPodiumUnlocksNextCupAndItsTracks()
    {
        var p = Profile.New();
        Assert.IsTrue(p.CupUnlocked(0));
        Assert.IsFalse(p.CupUnlocked(1));
        p.FinishCup(0, 5);
        Assert.IsFalse(p.CupUnlocked(1));
        p.FinishCup(0, 2);
        Assert.IsTrue(p.CupUnlocked(1));
        Assert.IsTrue(Array.TrueForAll(p.tracks, t => t));
        p.FinishCup(0, 4);
        Assert.AreEqual(2, p.cupBest[0]);
    }

    [Test]
    public void WinsCountForModesThatRaceOthers()
    {
        var p = Profile.New();
        p.FinishRace(Mode.Elimination, 2, 1, Difficulty.Hard, 3.5f, 4, 800, 6, true);
        p.FinishRace(Mode.TimeTrial, 0, 1, Difficulty.Normal, 2f, 1, 1200, 3, false);
        Assert.AreEqual(2, p.races);
        Assert.AreEqual(1, p.wins);
        Assert.AreEqual(1, p.elimWins);
        Assert.AreEqual(1, p.hardWins);
        Assert.AreEqual(1, p.flawless);
        Assert.IsTrue(p.mirrors[2]);
        Assert.AreEqual(1200, p.bestDrift);
        Assert.AreEqual(5.5f, p.km, 1e-4f);
    }

    [Test]
    public void DailyPaysOncePerDay()
    {
        var p = Profile.New();
        Assert.IsTrue(p.CompleteDaily(20261220));
        Assert.IsFalse(p.CompleteDaily(20261220));
        Assert.IsTrue(p.CompleteDaily(20261221));
        Assert.AreEqual(2, p.dailies);
    }

    [Test]
    public void SurvivesJsonRoundTrip()
    {
        var p = Profile.New();
        p.Earn(900);
        p.RecordLap("3m", 81.5f);
        p.CollectTag(3, 1);
        p.achievements.Add("race1");
        var q = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(p));
        Assert.AreEqual(900, q.credits);
        Assert.AreEqual(81.5f, q.BestLap("3m"));
        Assert.AreEqual(1, q.TagCount(3));
        Assert.AreEqual(2, q.CarsOwned());
        CollectionAssert.Contains(q.achievements, "race1");
    }

    [Test]
    public void AchievementsUnlockOnce()
    {
        var p = Profile.New();
        Assert.AreEqual(0, Achievements.Evaluate(p).Count);
        p.FinishRace(Mode.QuickRace, 0, 1, Difficulty.Normal, 1f, 0, 0, 0, false);
        var fresh = Achievements.Evaluate(p);
        CollectionAssert.AreEquivalent(new[] { "race1", "win1" }, fresh.ConvertAll(a => a.id));
        Assert.AreEqual(0, Achievements.Evaluate(p).Count);
    }

    [Test]
    public void ThereAreThirtyAchievementsWithUniqueIds()
    {
        var ids = new HashSet<string>();
        foreach (var a in Achievements.All) Assert.IsTrue(ids.Add(a.id), a.id);
        Assert.AreEqual(30, ids.Count);
    }
}
