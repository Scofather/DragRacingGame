using System.Linq;
using NUnit.Framework;

public class ProfileCodecTests
{
    private static readonly CarSpec Starter = new CarSpec("starter", "Starter", 0, 0, 1600f, 85f, 1.5f);

    private static PlayerProfile Sample()
    {
        var p = PlayerProfile.NewGame(Starter);
        p.Cash = 12345;
        p.GiveCar(new CarSpec("t1", "T1", 1, 15000, 2000f, 100f, 1.8f));
        p.LevelsFor("starter")[0] = 3;
        p.LevelsFor("t1")[4] = 2;
        p.LadderIndex = 11;
        p.RemoveAds = true;
        p.StarterPackBought = true;
        p.Sessions = 7;
        p.RacesSinceInterstitial = 2;
        p.FulfilledTransactions.Add("GPA.1");
        p.FulfilledTransactions.Add("GPA.2");
        return p;
    }

    // Re-signs edited save text so a test can feed the decoder a valid checksum.
    private static string Resign(string body) => body + "sum=" + ProfileCodec.Checksum(body) + "\n";
    private static string Body(string text) => text.Substring(0, text.IndexOf("sum="));

    [Test]
    public void RoundTripKeepsEveryField()
    {
        var p = Sample();
        Assert.That(ProfileCodec.TryDecode(ProfileCodec.Encode(p), out var q), Is.True);
        Assert.That(q.Cash, Is.EqualTo(12345));
        Assert.That(q.CurrentCarId, Is.EqualTo("t1"));
        Assert.That(q.OwnedCars, Is.EqualTo(new[] { "starter", "t1" }));
        Assert.That(q.LevelsFor("starter"), Is.EqualTo(new[] { 3, 0, 0, 0, 0 }));
        Assert.That(q.LevelsFor("t1"), Is.EqualTo(new[] { 0, 0, 0, 0, 2 }));
        Assert.That(q.LadderIndex, Is.EqualTo(11));
        Assert.That(q.RemoveAds, Is.True);
        Assert.That(q.StarterPackBought, Is.True);
        Assert.That(q.Sessions, Is.EqualTo(7));
        Assert.That(q.RacesSinceInterstitial, Is.EqualTo(2));
        Assert.That(q.FulfilledTransactions, Is.EquivalentTo(new[] { "GPA.1", "GPA.2" }));
    }

    [Test]
    public void NitroBonusSurvivesASave()
    {
        var p = Sample();
        p.NitroBonusNextRace = true;
        Assert.That(ProfileCodec.TryDecode(ProfileCodec.Encode(p), out var q), Is.True);
        Assert.That(q.NitroBonusNextRace, Is.True);
    }

    [Test]
    public void TruncatedTextIsRejected()
    {
        string text = ProfileCodec.Encode(Sample());
        Assert.That(ProfileCodec.TryDecode(text.Substring(0, text.Length / 2), out _), Is.False);
    }

    [Test]
    public void EmptyOrNullIsRejected()
    {
        Assert.That(ProfileCodec.TryDecode("", out _), Is.False);
        Assert.That(ProfileCodec.TryDecode(null, out _), Is.False);
    }

    [Test]
    public void BadChecksumIsRejected()
    {
        string text = ProfileCodec.Encode(Sample()).Replace("cash=12345", "cash=99999");
        Assert.That(ProfileCodec.TryDecode(text, out _), Is.False);
    }

    [Test]
    public void UnknownNewerVersionIsRejected()
    {
        string body = Body(ProfileCodec.Encode(Sample())).Replace("v=1", "v=2");
        Assert.That(ProfileCodec.TryDecode(Resign(body), out _), Is.False);
    }

    [Test]
    public void MissingOptionalKeysGetDefaults()
    {
        string body = string.Join("\n", Body(ProfileCodec.Encode(Sample())).Split('\n')
            .Where(l => !l.StartsWith("ads=") && !l.StartsWith("tx="))) ;
        Assert.That(ProfileCodec.TryDecode(Resign(body), out var q), Is.True);
        Assert.That(q.RemoveAds, Is.False);
        Assert.That(q.FulfilledTransactions, Is.Empty);
        Assert.That(q.Cash, Is.EqualTo(12345));
    }

    [Test]
    public void NegativeCashIsRejected()
    {
        string body = Body(ProfileCodec.Encode(Sample())).Replace("cash=12345", "cash=-5");
        Assert.That(ProfileCodec.TryDecode(Resign(body), out _), Is.False);
    }

    [Test]
    public void GarbageNumberIsRejected()
    {
        string body = Body(ProfileCodec.Encode(Sample())).Replace("cash=12345", "cash=lots");
        Assert.That(ProfileCodec.TryDecode(Resign(body), out _), Is.False);
    }

    [Test]
    public void CurrentCarNotOwnedIsRejected()
    {
        string body = Body(ProfileCodec.Encode(Sample())).Replace("car=t1", "car=ghost");
        Assert.That(ProfileCodec.TryDecode(Resign(body), out _), Is.False);
    }

    [Test]
    public void LevelsOutOfRangeAreClamped()
    {
        string body = Body(ProfileCodec.Encode(Sample())).Replace("lv.starter=3,0,0,0,0", "lv.starter=7,-2,0,0,0");
        Assert.That(ProfileCodec.TryDecode(Resign(body), out var q), Is.True);
        Assert.That(q.LevelsFor("starter"), Is.EqualTo(new[] { 5, 0, 0, 0, 0 }));
    }
}
