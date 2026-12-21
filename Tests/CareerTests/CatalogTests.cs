using System.Linq;
using NUnit.Framework;

public class CatalogTests
{
    private static readonly Catalog C = Catalog.Default;

    [Test]
    public void FourCarsTenRivalsEach()
    {
        Assert.That(C.Cars.Count, Is.EqualTo(4));
        Assert.That(C.Rivals.Count, Is.EqualTo(4 * Catalog.RivalsPerTier));
    }

    [Test]
    public void LastRivalOfEachTierIsBoss()
    {
        for (int i = 0; i < C.Rivals.Count; i++)
            Assert.That(C.Rivals[i].IsBoss, Is.EqualTo(i % Catalog.RivalsPerTier == Catalog.RivalsPerTier - 1), C.Rivals[i].Id);
    }

    [Test]
    public void RivalsDriveTheirTiersCar()
    {
        for (int i = 0; i < C.Rivals.Count; i++)
            Assert.That(C.Car(C.Rivals[i].CarId).Tier, Is.EqualTo(i / Catalog.RivalsPerTier), C.Rivals[i].Id);
    }

    [Test]
    public void IdsAndNamesAreUnique()
    {
        Assert.That(C.Cars.Select(c => c.Id), Is.Unique);
        Assert.That(C.Rivals.Select(r => r.Id), Is.Unique);
        Assert.That(C.Rivals.Select(r => r.Name), Is.Unique);
    }

    [Test]
    public void CarPricesRiseWithTier()
    {
        for (int i = 1; i < C.Cars.Count; i++)
        {
            Assert.That(C.Cars[i].Tier, Is.EqualTo(i));
            Assert.That(C.Cars[i].Price, Is.GreaterThan(C.Cars[i - 1].Price));
        }
    }

    [Test]
    public void StarterCarIsFree() => Assert.That(C.Cars[0].Price, Is.EqualTo(0));

    [Test]
    public void RivalLevelsAreInRange()
    {
        foreach (var r in C.Rivals)
        {
            Assert.That(r.Levels.Length, Is.EqualTo(5), r.Id);
            Assert.That(r.Levels, Has.All.InRange(0, Tuning.MaxLevel), r.Id);
        }
    }
}
