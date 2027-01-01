using System;
using System.Collections.Generic;
using NUnit.Framework;

public class CareerSessionTests
{
    // Two tiers of Catalog.RivalsPerTier rivals; the last of each tier is a boss. Rival i pays 100 + i.
    internal static Catalog TestCatalog()
    {
        var cars = new List<CarSpec>
        {
            new CarSpec("c0", "Car Zero", 0, 0, 1600f, 85f, 1.5f),
            new CarSpec("c1", "Car One", 1, 15000, 2000f, 100f, 1.8f),
        };
        var rivals = new List<RivalSpec>();
        for (int i = 0; i < 2 * Catalog.RivalsPerTier; i++)
        {
            bool boss = i % Catalog.RivalsPerTier == Catalog.RivalsPerTier - 1;
            rivals.Add(new RivalSpec("r" + i, "Rival " + i, i < Catalog.RivalsPerTier ? "c0" : "c1",
                new[] { 1, 0, 0, 0, 0 }, 0.5f, 0.3f, 1f, boss, 100 + i));
        }
        return new Catalog(cars, rivals);
    }

    private static CareerSession NewSession(out PlayerProfile p)
    {
        var c = TestCatalog();
        p = PlayerProfile.NewGame(c.Car("c0"));
        return new CareerSession(c, p);
    }

    [Test]
    public void WinAdvancesLadderAndPays()
    {
        var s = NewSession(out var p);
        s.StartRace();
        var r = s.FinishRace(true, 0);
        Assert.That(r.Won, Is.True);
        Assert.That(r.Cash, Is.EqualTo(100));
        Assert.That(r.AdvancedLadder, Is.True);
        Assert.That(p.Cash, Is.EqualTo(100));
        Assert.That(p.LadderIndex, Is.EqualTo(1));
        Assert.That(s.NextRival.Id, Is.EqualTo("r1"));
    }

    [Test]
    public void LossPaysButDoesNotAdvance()
    {
        var s = NewSession(out var p);
        s.StartRace();
        var r = s.FinishRace(false, 0);
        Assert.That(r.Cash, Is.EqualTo(40));
        Assert.That(r.AdvancedLadder, Is.False);
        Assert.That(p.LadderIndex, Is.EqualTo(0));
        Assert.That(p.Cash, Is.EqualTo(40));
    }

    [Test]
    public void ReRacingABeatenRivalPaysButDoesNotAdvance()
    {
        var s = NewSession(out var p);
        p.LadderIndex = 3;
        s.StartRace(1);
        var r = s.FinishRace(true, 0);
        Assert.That(r.Cash, Is.EqualTo(101));
        Assert.That(r.AdvancedLadder, Is.False);
        Assert.That(p.LadderIndex, Is.EqualTo(3));
    }

    [Test]
    public void CannotStartAnUnreachedRival()
    {
        var s = NewSession(out _);
        Assert.Throws<ArgumentOutOfRangeException>(() => s.StartRace(2));
    }

    [Test]
    public void BeatingBossUnlocksNextTierCar()
    {
        var s = NewSession(out var p);
        p.LadderIndex = Catalog.RivalsPerTier - 1;
        Assert.That(s.CarUnlocked(s.Catalog.Car("c1")), Is.False);
        s.StartRace();
        var r = s.FinishRace(true, 0);
        Assert.That(r.BeatBoss, Is.True);
        Assert.That(s.CarUnlocked(s.Catalog.Car("c1")), Is.True);
        Assert.That(s.CarUnlocked(s.Catalog.Car("c0")), Is.True);
    }

    [Test]
    public void AbandonedRaceGivesNothing()
    {
        var s = NewSession(out var p);
        s.StartRace();
        s.AbandonRace();
        Assert.That(s.RaceInProgress, Is.False);
        Assert.That(p.Cash, Is.EqualTo(0));
        Assert.That(p.LadderIndex, Is.EqualTo(0));
        Assert.That(p.RacesSinceInterstitial, Is.EqualTo(0));
    }

    [Test]
    public void FinishWithoutStartThrows()
    {
        var s = NewSession(out _);
        Assert.Throws<InvalidOperationException>(() => s.FinishRace(true, 0));
    }

    [Test]
    public void FinishingTwiceThrows()
    {
        var s = NewSession(out var p);
        s.StartRace();
        s.FinishRace(true, 0);
        Assert.Throws<InvalidOperationException>(() => s.FinishRace(true, 0));
        Assert.That(p.Cash, Is.EqualTo(100));
    }

    [Test]
    public void FinishedRaceCountsTowardInterstitial()
    {
        var s = NewSession(out var p);
        s.StartRace();
        s.FinishRace(false, 0);
        Assert.That(p.RacesSinceInterstitial, Is.EqualTo(1));
    }

    [Test]
    public void RaceSetupUsesPlayersCurrentCarLevels()
    {
        var s = NewSession(out var p);
        p.LevelsFor("c0")[(int)UpgradeKind.Tyres] = 2;
        var setup = s.StartRace();
        var expected = Tuning.Compute(s.Catalog.Car("c0"), new[] { 0, 0, 2, 0, 0 });
        Assert.That(setup.Player.TyreGrip, Is.EqualTo(expected.TyreGrip));
        Assert.That(setup.Player.MaxTorque, Is.EqualTo(expected.MaxTorque));
    }

    [Test]
    public void RaceSetupUsesRivalCarAndLevels()
    {
        var s = NewSession(out var p);
        p.LadderIndex = Catalog.RivalsPerTier;
        var setup = s.StartRace();
        var expected = Tuning.Compute(s.Catalog.Car("c1"), new[] { 1, 0, 0, 0, 0 });
        Assert.That(setup.Rival.MaxTorque, Is.EqualTo(expected.MaxTorque));
        Assert.That(setup.RivalSkill, Is.EqualTo(0.5f));
        Assert.That(setup.RivalReaction, Is.EqualTo(0.3f));
        Assert.That(setup.WeatherGrip, Is.EqualTo(1f));
        Assert.That(setup.Rival.Equals(default(CarStats)), Is.False);
    }

    [Test]
    public void FinishedLadderKeepsOfferingLastBoss()
    {
        var s = NewSession(out var p);
        p.LadderIndex = 2 * Catalog.RivalsPerTier;
        Assert.That(s.NextRival.Id, Is.EqualTo("r19"));
        s.StartRace();
        var r = s.FinishRace(true, 0);
        Assert.That(r.AdvancedLadder, Is.False);
        Assert.That(p.LadderIndex, Is.EqualTo(2 * Catalog.RivalsPerTier));
    }

    [Test]
    public void TierUnlockRule()
    {
        Assert.That(Catalog.TierUnlocked(0, 0), Is.True);
        Assert.That(Catalog.TierUnlocked(1, Catalog.RivalsPerTier - 1), Is.False);
        Assert.That(Catalog.TierUnlocked(1, Catalog.RivalsPerTier), Is.True);
    }

    private static CareerSession DefaultSession(out PlayerProfile p)
    {
        p = PlayerProfile.NewGame(Catalog.Default.Cars[0]);
        return new CareerSession(Catalog.Default, p);
    }

    private static List<string> ForSale(CareerSession s) => s.CarsForSale().ConvertAll(c => c.Id);

    [Test]
    public void CarsForSaleGoByTierThenCatalogOrder()
    {
        var s = DefaultSession(out _);
        Assert.That(ForSale(s), Is.EqualTo(new[] { "vortex_gt4", "kestrel_r", "kurogane_kx", "ironclad_gt",
            "monarch_rs8", "halcyon_x", "nordic_680", "aether_v12" }));
    }

    [Test]
    public void CarsForSaleSkipsOwnedCars()
    {
        var s = DefaultSession(out var p);
        foreach (CarSpec c in s.Catalog.Cars) if (c.Id != "nordic_680") p.GiveCar(c);
        Assert.That(ForSale(s), Is.EqualTo(new[] { "nordic_680" }));
        p.GiveCar(s.Catalog.Car("nordic_680"));
        Assert.That(s.CarsForSale(), Is.Empty);
    }

    [Test]
    public void SkippingACarStillOffersTheNext()
    {
        var s = DefaultSession(out var p);
        p.GiveCar(s.Catalog.Car("kurogane_kx"));
        Assert.That(ForSale(s), Does.Contain("kestrel_r").And.Contain("ironclad_gt").And.Contain("monarch_rs8"));
    }

    [Test]
    public void GarageSuggestsTheNextTiersCar()
    {
        var s = DefaultSession(out var p);
        Assert.That(s.CarsForSale()[s.SuggestedCarIndex()].Id, Is.EqualTo("kestrel_r"));
        p.GiveCar(s.Catalog.Car("kurogane_kx"));
        p.TrySelectCar("kurogane_kx");
        Assert.That(s.CarsForSale()[s.SuggestedCarIndex()].Id, Is.EqualTo("ironclad_gt"));
        p.GiveCar(s.Catalog.Car("aether_v12"));
        p.TrySelectCar("aether_v12");
        Assert.That(s.SuggestedCarIndex(), Is.EqualTo(0)); // nothing above it
    }
}
