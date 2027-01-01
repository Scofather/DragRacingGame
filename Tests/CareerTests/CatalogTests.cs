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
    public void VortexBorrowsTheHatchbackModel() // its tier's rivals have a real model, so boxes would stand out
    {
        Assert.That(C.Car("vortex_gt4").ModelPath, Is.EqualTo(C.Car("street_coupe").ModelPath));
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

    [TestCase(4, "Viper Jax", "vortex_gt4", 0.43f)]
    [TestCase(24, "Rook Sterling", "monarch_rs8", 0.42f)]
    [TestCase(34, "Astrid Vance", "nordic_680", 0.42f)]
    public void CrewBossesDriveApexCars(int position, string name, string carId, float skill)
    {
        RivalSpec r = C.Rivals[position];
        Assert.That(r.Name, Is.EqualTo(name));
        Assert.That(r.CarId, Is.EqualTo(carId));
        Assert.That(r.Skill, Is.EqualTo(skill));
    }

    [Test]
    public void ViperJaxDrivesAStockVortex() // it beats an upgraded Coupe as it is
    {
        Assert.That(C.Rivals[4].Levels, Is.All.EqualTo(0));
    }

    [Test]
    public void NoOtherRivalSharesRookSterlingsNames()
    {
        Assert.That(C.Rivals.Select(r => r.Name), Has.None.EqualTo("Rook").And.None.EqualTo("Sterling"));
    }

    [Test]
    public void RivalIdsKeepTheirPositions() // saves store progress as a position
    {
        for (int i = 0; i < C.Rivals.Count; i++) Assert.That(C.Rivals[i].Id, Is.EqualTo("rival_" + i));
    }
}
