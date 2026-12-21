using NUnit.Framework;

public class AdPolicyTests
{
    private static readonly CarSpec Starter = new CarSpec("starter", "Starter", 0, 0, 1600f, 85f, 1.5f);

    private static PlayerProfile Ready()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Sessions = 2;
        p.RacesSinceInterstitial = 3;
        return p;
    }

    [Test]
    public void NoInterstitialInFirstSession()
    {
        var p = Ready();
        p.Sessions = 1;
        Assert.That(AdPolicy.CanShowInterstitial(p, 999), Is.False);
    }

    [Test]
    public void NoInterstitialWithRemoveAds()
    {
        var p = Ready();
        p.RemoveAds = true;
        Assert.That(AdPolicy.CanShowInterstitial(p, 999), Is.False);
    }

    [Test]
    public void NeedsThreeRaces()
    {
        var p = Ready();
        p.RacesSinceInterstitial = 2;
        Assert.That(AdPolicy.CanShowInterstitial(p, 999), Is.False);
    }

    [Test]
    public void NeedsTwoMinutesSinceLastAd()
    {
        Assert.That(AdPolicy.CanShowInterstitial(Ready(), 119), Is.False);
    }

    [Test]
    public void AllowedOtherwise()
    {
        Assert.That(AdPolicy.CanShowInterstitial(Ready(), 120), Is.True);
    }

    [Test]
    public void ShowingOneResetsTheRaceCount()
    {
        var p = Ready();
        AdPolicy.RecordInterstitial(p);
        Assert.That(p.RacesSinceInterstitial, Is.EqualTo(0));
        Assert.That(AdPolicy.CanShowInterstitial(p, 999), Is.False);
    }

    [Test]
    public void DoubleWinningsPaysTheRaceAgainOnce()
    {
        var p = Ready();
        var r = new RaceReward { Cash = 250, Won = true };
        p.Cash = 250;
        Assert.That(AdPolicy.TryDoubleWinnings(p, r), Is.True);
        Assert.That(p.Cash, Is.EqualTo(500));
        Assert.That(AdPolicy.TryDoubleWinnings(p, r), Is.False);
        Assert.That(p.Cash, Is.EqualTo(500));
    }

    [Test]
    public void NitroBonusEnlargesTheNextRacesTankOnly()
    {
        var catalog = CareerSessionTests.TestCatalog();
        var p = PlayerProfile.NewGame(catalog.Car("c0"));
        var s = new CareerSession(catalog, p);
        float stock = s.StartRace().Player.NitroCapacity;
        s.AbandonRace();

        s.NitroBonusNextRace = true;
        Assert.That(s.StartRace().Player.NitroCapacity, Is.EqualTo(stock * AdPolicy.NitroBonusFactor).Within(1e-4));
        s.FinishRace(true, 0);
        Assert.That(s.NitroBonusNextRace, Is.False);
        Assert.That(s.StartRace().Player.NitroCapacity, Is.EqualTo(stock));
    }
}
