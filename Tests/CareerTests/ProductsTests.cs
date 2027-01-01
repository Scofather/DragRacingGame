using System.Collections.Generic;
using NUnit.Framework;

public class ProductsTests
{
    private static Catalog C => CareerSessionTests.TestCatalog();
    private static PlayerProfile NewP(Catalog c) => PlayerProfile.NewGame(c.Car("c0"));

    [Test]
    public void CashPackGrantsCash()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill(Products.CashSmall, "t1", false, p, c), Is.True);
        Assert.That(p.Cash, Is.EqualTo(5000));
    }

    [Test]
    public void EmptyTransactionIdIsRefusedAndNotRecorded()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill(Products.CashSmall, "", false, p, c), Is.False);
        Assert.That(Products.Fulfill(Products.CashSmall, null, false, p, c), Is.False);
        Assert.That(p.Cash, Is.EqualTo(0));
        Assert.That(p.FulfilledTransactions, Is.Empty);
    }

    [Test]
    public void TransactionKeyFallsBackToTheReceipt()
    {
        Assert.That(Products.TransactionKey("GPA.1", "r"), Is.EqualTo("GPA.1"));
        string a = Products.TransactionKey("", "receipt-a"), b = Products.TransactionKey(null, "receipt-b");
        Assert.That(a, Is.Not.Empty);
        Assert.That(a, Is.Not.EqualTo(b));
        Assert.That(Products.TransactionKey("", "receipt-a"), Is.EqualTo(a));
        Assert.That(Products.TransactionKey("", ""), Is.Null);
    }

    [Test]
    public void SameTransactionTwiceGrantsOnce()
    {
        var c = C; var p = NewP(c);
        Products.Fulfill(Products.CashLarge, "t1", false, p, c);
        Assert.That(Products.Fulfill(Products.CashLarge, "t1", false, p, c), Is.False);
        Assert.That(p.Cash, Is.EqualTo(150000));
    }

    [Test]
    public void RemoveAdsSetsFlag()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill(Products.RemoveAds, "t1", false, p, c), Is.True);
        Assert.That(p.RemoveAds, Is.True);
    }

    [Test]
    public void StarterPackOnlyOnce()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill(Products.StarterPack, "t1", false, p, c), Is.True);
        Assert.That(p.Cash, Is.EqualTo(20000));
        Assert.That(p.OwnedCars, Does.Contain("c1"));
        Assert.That(p.StarterPackBought, Is.True);
        Assert.That(Products.Fulfill(Products.StarterPack, "t2", false, p, c), Is.False);
        Assert.That(p.Cash, Is.EqualTo(20000));
    }

    [Test]
    public void CarProductRefusedWhileTierLocked()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill(Products.CarPrefix + "c1", "t1", false, p, c), Is.False);
        Assert.That(p.OwnedCars, Does.Not.Contain("c1"));
        Assert.That(p.FulfilledTransactions, Does.Not.Contain("t1"));
    }

    [Test]
    public void CarProductGrantsUnlockedCar()
    {
        var c = C; var p = NewP(c);
        p.LadderIndex = Catalog.RivalsPerTier;
        Assert.That(Products.Fulfill(Products.CarPrefix + "c1", "t1", false, p, c), Is.True);
        Assert.That(p.OwnedCars, Does.Contain("c1"));
        Assert.That(p.Cash, Is.EqualTo(0));
    }

    [Test]
    public void RestoredCarIsGrantedEvenWhenLocked()
    {
        // After a reinstall the local career is new, but the player did buy the car.
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill(Products.CarPrefix + "c1", "t1", true, p, c), Is.True);
        Assert.That(p.OwnedCars, Does.Contain("c1"));
    }

    [Test]
    public void UnknownProductChangesNothing()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Fulfill("gems_9000", "t1", false, p, c), Is.False);
        Assert.That(Products.Fulfill(Products.CarPrefix + "ghost", "t2", true, p, c), Is.False);
        Assert.That(p.Cash, Is.EqualTo(0));
        Assert.That(p.FulfilledTransactions, Is.Empty);
    }

    [Test]
    public void ShopOffersFollowProgress()
    {
        var c = C; var p = NewP(c);
        Assert.That(Products.Offered(p, c), Is.EqualTo(new[] { Products.RemoveAds, Products.CashSmall, Products.CashMedium, Products.CashLarge }));

        p.LadderIndex = Catalog.RivalsPerTier; // first boss beaten: starter pack and tier-1 car appear
        Assert.That(Products.Offered(p, c), Is.EqualTo(new[] { Products.RemoveAds, Products.StarterPack, Products.CarPrefix + "c1",
            Products.CashSmall, Products.CashMedium, Products.CashLarge }));

        p.RemoveAds = true; p.StarterPackBought = true; p.GiveCar(c.Car("c1"));
        Assert.That(Products.Offered(p, c), Is.EqualTo(new[] { Products.CashSmall, Products.CashMedium, Products.CashLarge }));
    }

    [Test]
    public void StarterPackStillGivesTheKestrel()
    {
        var c = Catalog.Default; var p = PlayerProfile.NewGame(c.Cars[0]);
        Products.Fulfill(Products.StarterPack, "t1", false, p, c);
        Assert.That(p.OwnedCars, Is.EqualTo(new[] { "street_coupe", "kestrel_r" }));
    }

    [Test]
    public void EveryProductIdIsListed()
    {
        Assert.That(Products.AllIds(Catalog.Default), Is.EquivalentTo(new[] { "remove_ads", "cash_small", "cash_medium", "cash_large",
            "starter_pack", "car_kestrel_r", "car_ironclad_gt", "car_halcyon_x",
            "car_kurogane_kx", "car_monarch_rs8", "car_nordic_680", "car_aether_v12" }));
    }

    private static List<string> CarOffers(PlayerProfile p) =>
        Products.Offered(p, Catalog.Default).FindAll(id => id.StartsWith(Products.CarPrefix));

    [Test]
    public void ShopNeverShowsMoreThanThreeCars() // the panel has room for eight rows
    {
        var p = PlayerProfile.NewGame(Catalog.Default.Cars[0]);
        p.LadderIndex = 40;
        Assert.That(CarOffers(p).Count, Is.EqualTo(3));
        Assert.That(Products.Offered(p, Catalog.Default).Count, Is.LessThanOrEqualTo(8));
    }

    [Test]
    public void ShopOffersTheHighestUnlockedCarsFirst()
    {
        var p = PlayerProfile.NewGame(Catalog.Default.Cars[0]);
        p.LadderIndex = 40;
        Assert.That(CarOffers(p), Is.EqualTo(new[] { "car_aether_v12", "car_halcyon_x", "car_nordic_680" }));
        p.LadderIndex = 20;
        Assert.That(CarOffers(p), Is.EqualTo(new[] { "car_ironclad_gt", "car_monarch_rs8", "car_kestrel_r" }));
    }
}
