using NUnit.Framework;

public class DrivetrainSpecTests
{
    // Apex Shift's Vortex GT-4.
    private static DrivetrainSpec Vortex() => DrivetrainSpec.RoadCar(1290f, 0.31f, 2.15f, 0.315f, 950f, 7600f, 5400f,
        6650f, 7250f, 3.92f, 3.38f, 2.12f, 1.48f, 1.12f, 0.89f, 0.74f);

    private static DragDrivetrain With(DrivetrainSpec spec)
    {
        var d = new DragDrivetrain();
        spec.ApplyTo(d);
        return d;
    }

    [Test]
    public void StandardMatchesDrivetrainDefaults()
    {
        var expected = new DragDrivetrain();
        var d = With(DrivetrainSpec.Standard);
        Assert.That(d.mass, Is.EqualTo(expected.mass));
        Assert.That(d.wheelRadius, Is.EqualTo(expected.wheelRadius));
        Assert.That(d.rpmPerMetrePerSecond, Is.EqualTo(expected.rpmPerMetrePerSecond));
        Assert.That(d.dragCoefficient, Is.EqualTo(expected.dragCoefficient));
        Assert.That(d.rollingResistance, Is.EqualTo(0f));
        Assert.That(d.idleRPM, Is.EqualTo(expected.idleRPM));
        Assert.That(d.maxRPM, Is.EqualTo(expected.maxRPM));
        Assert.That(d.peakTorqueRPM, Is.EqualTo(0f));
        Assert.That(d.perfectShiftFraction, Is.EqualTo(expected.perfectShiftFraction).Within(1e-4));
        Assert.That(d.perfectShiftMaxFraction, Is.EqualTo(1f));
        Assert.That(d.goodShiftFraction, Is.EqualTo(expected.goodShiftFraction).Within(1e-4));
        Assert.That(d.autoShiftRPM, Is.EqualTo(expected.autoShiftRPM));
        Assert.That(d.gearRatios, Is.EqualTo(expected.gearRatios));
    }

    [Test]
    public void StandardTorqueIsUnchanged()
    {
        var d = With(DrivetrainSpec.Standard);
        for (float rpm = 1000f; rpm <= 8000f; rpm += 500f)
            Assert.That(d.TorqueAt(rpm), Is.EqualTo(DragDrivetrain.TorqueCurve(rpm / d.maxRPM)), rpm + " rpm");
    }

    [Test]
    public void RoadCarConvertsGearing()
    {
        Assert.That(Vortex().RpmPerMps, Is.EqualTo(118.8f).Within(0.1f));
        Assert.That(Vortex().DragCoefficient, Is.EqualTo(0.408f).Within(0.001f));
        Assert.That(Vortex().AutoShiftRPM, Is.EqualTo(6950f));
    }

    [Test]
    public void RoadCarTorquePeaksWhereTheCarDoes()
    {
        var d = With(Vortex());
        Assert.That(d.TorqueAt(5400f), Is.EqualTo(1f).Within(0.001f));
        Assert.That(d.TorqueAt(950f), Is.EqualTo(0.62f).Within(0.001f));
        Assert.That(d.TorqueAt(7600f), Is.EqualTo(0.84f).Within(0.001f));
    }

    [Test]
    public void ShiftAboveTheWindowIsGood()
    {
        var d = With(Vortex());
        Assert.That(d.Grade(7000f, 0f), Is.EqualTo(ShiftGrade.Perfect));
        Assert.That(d.Grade(7400f, 0f), Is.EqualTo(ShiftGrade.Good));
        Assert.That(With(DrivetrainSpec.Standard).Grade(7900f, 0f), Is.EqualTo(ShiftGrade.Perfect));
    }

    [Test]
    public void RollingResistanceSlowsACoastingCar()
    {
        var spec = Vortex();
        var rolling = With(spec);
        var free = With(spec);
        free.rollingResistance = 0f;
        rolling.velocity = free.velocity = 10f;
        rolling.Step(0.1f, 0f);
        free.Step(0.1f, 0f);
        Assert.That(free.velocity - rolling.velocity, Is.EqualTo(0.015f * 9.81f * 0.1f).Within(1e-4));
    }
}
