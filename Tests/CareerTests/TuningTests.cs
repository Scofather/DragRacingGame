using NUnit.Framework;

public class TuningTests
{
    private static readonly CarSpec Car = new CarSpec("c", "C", 0, 0, 1600f, 85f, 1.5f);

    private static int[] Only(UpgradeKind kind, int level)
    {
        var levels = new int[5];
        levels[(int)kind] = level;
        return levels;
    }

    [Test]
    public void StockCarMatchesSpec()
    {
        var s = Tuning.Compute(Car, new int[5]);
        Assert.That(s.MaxTorque, Is.EqualTo(1600f));
        Assert.That(s.MaxVelocity, Is.EqualTo(85f));
        Assert.That(s.TyreGrip, Is.EqualTo(1.5f));
        Assert.That(s.ManualShiftTime, Is.EqualTo(0.2f));
        Assert.That(s.AutoShiftTime, Is.EqualTo(0.35f));
        Assert.That(s.NitroBoost, Is.EqualTo(1.4f));
        Assert.That(s.NitroCapacity, Is.EqualTo(60f));
    }

    [Test]
    public void EachUpgradeMovesItsStat()
    {
        var engine = Tuning.Compute(Car, Only(UpgradeKind.Engine, 5));
        Assert.That(engine.MaxTorque, Is.EqualTo(1600f * 1.30f).Within(1e-2));
        Assert.That(engine.MaxVelocity, Is.EqualTo(85f));

        var turbo = Tuning.Compute(Car, Only(UpgradeKind.Turbo, 5));
        Assert.That(turbo.MaxTorque, Is.EqualTo(1600f * 1.20f).Within(1e-2));
        Assert.That(turbo.MaxVelocity, Is.EqualTo(85f * 1.20f).Within(1e-3));

        var tyres = Tuning.Compute(Car, Only(UpgradeKind.Tyres, 5));
        Assert.That(tyres.TyreGrip, Is.EqualTo(1.5f * 1.40f).Within(1e-4));

        var gearbox = Tuning.Compute(Car, Only(UpgradeKind.Gearbox, 5));
        Assert.That(gearbox.ManualShiftTime, Is.EqualTo(0.1f).Within(1e-4));
        Assert.That(gearbox.AutoShiftTime, Is.EqualTo(0.175f).Within(1e-4));

        var nitro = Tuning.Compute(Car, Only(UpgradeKind.Nitro, 5));
        Assert.That(nitro.NitroBoost, Is.EqualTo(1.65f).Within(1e-4));
        Assert.That(nitro.NitroCapacity, Is.EqualTo(110f).Within(1e-4));
    }

    [Test]
    public void UpgradeCostRisesWithLevelAndTier()
    {
        Assert.That(Tuning.UpgradeCost(0, 1), Is.EqualTo(300));
        Assert.That(Tuning.UpgradeCost(0, 5), Is.EqualTo(2500));
        Assert.That(Tuning.UpgradeCost(1, 1), Is.EqualTo(900));
    }

    [Test]
    public void ApplyToSetsDrivetrainFields()
    {
        var s = Tuning.Compute(Car, new[] { 1, 2, 3, 4, 5 });
        var d = new DragDrivetrain();
        s.ApplyTo(d);
        Assert.That(d.maxTorque, Is.EqualTo(s.MaxTorque));
        Assert.That(d.maxVelocity, Is.EqualTo(s.MaxVelocity));
        Assert.That(d.tyreGrip, Is.EqualTo(s.TyreGrip));
        Assert.That(d.manualShiftTime, Is.EqualTo(s.ManualShiftTime));
        Assert.That(d.autoShiftTime, Is.EqualTo(s.AutoShiftTime));
    }

    [Test]
    public void ModelPathDefaultsToCarsFolderById()
    {
        Assert.That(Car.ModelPath, Is.EqualTo("Cars/c"));
        Assert.That(new CarSpec("x", "X", 0, 0, 1f, 1f, 1f, "Custom/Thing").ModelPath, Is.EqualTo("Custom/Thing"));
    }
}
