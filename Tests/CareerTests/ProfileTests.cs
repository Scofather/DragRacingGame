using NUnit.Framework;

public class ProfileTests
{
    private static readonly CarSpec Starter = new CarSpec("starter", "Starter", 0, 0, 1600f, 85f, 1.5f);
    private static readonly CarSpec Tier1   = new CarSpec("t1", "Tier One", 1, 15000, 2000f, 100f, 1.8f);

    private static RivalSpec Rival(int reward) =>
        new RivalSpec("r", "Rival", "starter", new int[5], 0.5f, 0.3f, 1f, false, reward);

    [Test]
    public void NewGameOwnsStarterWithNoCash()
    {
        var p = PlayerProfile.NewGame(Starter);
        Assert.That(p.Cash, Is.EqualTo(0));
        Assert.That(p.CurrentCarId, Is.EqualTo("starter"));
        Assert.That(p.OwnedCars, Is.EquivalentTo(new[] { "starter" }));
        Assert.That(p.LevelsFor("starter"), Is.EqualTo(new int[5]));
        Assert.That(p.LadderIndex, Is.EqualTo(0));
    }

    [Test]
    public void BuyUpgradeSpendsCashAndRaisesLevel()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 1000;
        Assert.That(p.TryBuyUpgrade(UpgradeKind.Engine, Starter), Is.True);
        Assert.That(p.Cash, Is.EqualTo(700));
        Assert.That(p.LevelsFor("starter")[(int)UpgradeKind.Engine], Is.EqualTo(1));
    }

    [Test]
    public void BuyUpgradeRefusedWhenTooPoor()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 299;
        Assert.That(p.TryBuyUpgrade(UpgradeKind.Engine, Starter), Is.False);
        Assert.That(p.Cash, Is.EqualTo(299));
        Assert.That(p.LevelsFor("starter")[(int)UpgradeKind.Engine], Is.EqualTo(0));
    }

    [Test]
    public void BuyUpgradeRefusedAtMaxLevel()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.LevelsFor("starter")[(int)UpgradeKind.Tyres] = Tuning.MaxLevel;
        p.Cash = 100000;
        Assert.That(p.TryBuyUpgrade(UpgradeKind.Tyres, Starter), Is.False);
        Assert.That(p.Cash, Is.EqualTo(100000));
        Assert.That(p.LevelsFor("starter")[(int)UpgradeKind.Tyres], Is.EqualTo(Tuning.MaxLevel));
    }

    [Test]
    public void BuyUpgradeRefusedForCarNotOwned()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 100000;
        Assert.That(p.TryBuyUpgrade(UpgradeKind.Engine, Tier1), Is.False);
        Assert.That(p.Cash, Is.EqualTo(100000));
    }

    [Test]
    public void BuyCarRefusedWhenLocked()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 100000;
        Assert.That(p.TryBuyCar(Tier1, unlocked: false), Is.False);
        Assert.That(p.Cash, Is.EqualTo(100000));
        Assert.That(p.OwnedCars, Does.Not.Contain("t1"));
    }

    [Test]
    public void BuyCarRefusedWhenTooPoor()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 14999;
        Assert.That(p.TryBuyCar(Tier1, unlocked: true), Is.False);
        Assert.That(p.Cash, Is.EqualTo(14999));
    }

    [Test]
    public void BuyCarRefusedWhenAlreadyOwned()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 100000;
        Assert.That(p.TryBuyCar(Tier1, unlocked: true), Is.True);
        Assert.That(p.TryBuyCar(Tier1, unlocked: true), Is.False);
        Assert.That(p.Cash, Is.EqualTo(85000));
    }

    [Test]
    public void BuyCarSwitchesCurrentCar()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 15000;
        Assert.That(p.TryBuyCar(Tier1, unlocked: true), Is.True);
        Assert.That(p.Cash, Is.EqualTo(0));
        Assert.That(p.CurrentCarId, Is.EqualTo("t1"));
        Assert.That(p.LevelsFor("t1"), Is.EqualTo(new int[5]));
    }

    [Test]
    public void WinPaysReward() => Assert.That(Payouts.For(Rival(250), 0, true, 0), Is.EqualTo(250));

    [Test]
    public void LossPaysFortyPercent() => Assert.That(Payouts.For(Rival(250), 0, false, 0), Is.EqualTo(100));

    [Test]
    public void PerfectShiftsAddBonus() => Assert.That(Payouts.For(Rival(900), 1, true, 3), Is.EqualTo(1050));

    [Test]
    public void SelectOwnedCarSwitchesCurrentCar()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.GiveCar(Tier1);
        Assert.That(p.TrySelectCar("starter"), Is.True);
        Assert.That(p.CurrentCarId, Is.EqualTo("starter"));
    }

    [Test]
    public void SelectCarNotOwnedIsRefused()
    {
        var p = PlayerProfile.NewGame(Starter);
        Assert.That(p.TrySelectCar("t1"), Is.False);
        Assert.That(p.CurrentCarId, Is.EqualTo("starter"));
    }
}
