using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class RaceRulesTests
{
    [TestCase(1, 10)]
    [TestCase(6, 1)]
    [TestCase(7, 0)]
    public void PointsTable(int position, int points) => Assert.AreEqual(points, Catalog.PointsFor(position));

    [Test]
    public void CreditsScaleWithDifficultyAndExtras()
    {
        Assert.AreEqual(1000, Catalog.RaceCredits(1, Difficulty.Normal, 0, 0));
        Assert.AreEqual(1300, Catalog.RaceCredits(1, Difficulty.Hard, 0, 0));
        Assert.AreEqual(80 + 20 + 300, Catalog.RaceCredits(6, Difficulty.Easy, 1000, 2));
    }

    [Test]
    public void CupsUseEveryDistrict()
    {
        foreach (var cup in Catalog.Cups)
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, cup.tracks, cup.name);
    }

    [Test]
    public void DriftComboGrowsAndBanks()
    {
        var c = new DriftCombo();
        for (int i = 0; i < 40; i++) c.Update(0.1f, true, 20f, 30f);
        Assert.AreEqual(3, c.Multiplier);
        int expected = c.Current;
        Assert.AreEqual(0, c.Update(0.5f, false, 0f, 30f));
        Assert.AreEqual(expected, c.Update(0.5f, false, 0f, 30f));
        Assert.IsFalse(c.Active);
    }

    [Test]
    public void DriftComboCapsAndLosesEverythingOnCrash()
    {
        var c = new DriftCombo();
        for (int i = 0; i < 200; i++) c.Update(0.1f, true, 20f, 30f);
        Assert.AreEqual(DriftCombo.MaxMultiplier, c.Multiplier);
        c.Crash();
        Assert.AreEqual(0, c.Current);
        Assert.AreEqual(1, c.Multiplier);
    }

    [Test]
    public void EliminationDropsTheLastCarStillIn()
    {
        var order = new List<int> { 3, 0, 5, 1, 2, 4 };
        var out_ = new HashSet<int> { 4 };
        Assert.AreEqual(2, Elimination.Next(order, out_));
        Assert.AreEqual(5, Elimination.LapsFor(6));
    }

    [Test]
    public void FluxAttackClockStopsAtZero()
    {
        var c = new FluxAttackClock();
        c.Gate();
        c.Pad();
        Assert.AreEqual(FluxAttackClock.Start + 7f, c.Left, 1e-4f);
        c.Tick(100f);
        Assert.IsTrue(c.Over);
        c.Gate();
        Assert.AreEqual(0f, c.Left);
    }

    [Test]
    public void DailyIsStableForADay()
    {
        var a = Daily.For(new DateTime(2026, 12, 20, 1, 0, 0));
        var b = Daily.For(new DateTime(2026, 12, 20, 23, 0, 0));
        Assert.AreEqual(a.track, b.track);
        Assert.AreEqual(a.car, b.car);
        Assert.AreEqual(a.mirror, b.mirror);
        Assert.AreEqual(20261220, a.seed);
        Assert.That(a.laps, Is.InRange(2, 4));
    }

    [Test]
    public void GhostInterpolatesBetweenFrames()
    {
        var g = new Ghost();
        g.Add(Vector3.zero, Quaternion.identity);
        g.Add(new Vector3(10f, 0f, 0f), Quaternion.identity);
        Assert.IsTrue(g.Sample(0.05f, out var p, out _));
        Assert.AreEqual(5f, p.x, 1e-4f);
        Assert.IsFalse(g.Sample(0.2f, out _, out _));
        Assert.AreEqual(2, Ghost.From(g.ToArray()).Frames);
    }

    [Test]
    public void AnEliminatedCarNeverPassesTheOnesStillRacing()
    {
        int racing = Standing.Group(false, false), won = Standing.Group(true, false), outEarly = Standing.Group(false, true), outAtTheEnd = Standing.Group(true, true);
        Assert.Greater(Standing.Compare(outAtTheEnd, 6, 900f, racing, 0, 100f), 0);
        Assert.Less(Standing.Compare(won, 1, 100f, racing, 0, 900f), 0);
        Assert.Less(Standing.Compare(racing, 0, 900f, racing, 0, 100f), 0);
        Assert.Less(Standing.Compare(outAtTheEnd, 5, 0f, outEarly, 6, 0f), 0);
    }
}
