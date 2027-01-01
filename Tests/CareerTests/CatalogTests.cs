using System.Linq;
using NUnit.Framework;

public class CatalogTests
{
    private static readonly Catalog C = Catalog.Default;

    [Test]
    public void NineCarsFortyRivals()
    {
        Assert.That(C.Cars.Count, Is.EqualTo(9));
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
    public void OriginalCarsComeFirst() // saves, the starter car and the starter pack rely on it
    {
        Assert.That(C.Cars.Take(4).Select(c => c.Id), Is.EqualTo(new[] { "street_coupe", "kestrel_r", "ironclad_gt", "halcyon_x" }));
    }

    [Test]
    public void CarPricesRiseWithTier()
    {
        foreach (CarSpec car in C.Cars)
            foreach (CarSpec lower in C.Cars.Where(c => c.Tier < car.Tier))
                Assert.That(car.Price, Is.GreaterThan(lower.Price), car.Id + " vs " + lower.Id);
    }

    [Test]
    public void AetherUnlocksAfterTheLastBoss()
    {
        int tier = C.Car("aether_v12").Tier;
        Assert.That(Catalog.TierUnlocked(tier, 39), Is.False);
        Assert.That(Catalog.TierUnlocked(tier, 40), Is.True);
    }

    [Test]
    public void EveryCarHasUpgradeCosts()
    {
        foreach (CarSpec car in C.Cars)
            for (int level = 1; level <= Tuning.MaxLevel; level++)
                Assert.That(Tuning.UpgradeCost(car.Tier, level), Is.GreaterThan(0), car.Id);
        Assert.That(Tuning.UpgradeCost(4, 1), Is.EqualTo(9000));
    }

    // Gears, redline and shift window per car, as in Apex Shift.
    [TestCase("vortex_gt4", 6, 7600f, 6650f, 7250f)]
    [TestCase("kurogane_kx", 6, 8000f, 7100f, 7650f)]
    [TestCase("monarch_rs8", 7, 8400f, 7500f, 8050f)]
    [TestCase("nordic_680", 7, 8900f, 7950f, 8550f)]
    [TestCase("aether_v12", 7, 9500f, 8600f, 9150f)]
    public void ApexCarsKeepTheirOwnDrivetrain(string id, int gears, float redline, float shiftMin, float shiftMax)
    {
        DrivetrainSpec d = C.Car(id).Drivetrain;
        Assert.That(d.GearRatios.Length, Is.EqualTo(gears));
        Assert.That(d.MaxRPM, Is.EqualTo(redline));
        Assert.That(d.PerfectShiftRPM, Is.EqualTo(shiftMin));
        Assert.That(d.PerfectShiftMaxRPM, Is.EqualTo(shiftMax));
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
