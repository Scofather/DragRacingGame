using NUnit.Framework;

public class WheelMathTests
{
    [Test]
    public void OneCircumferenceIsOneTurn()
    {
        float circumference = 2f * 3.14159265f * 0.4f;
        Assert.That(WheelMath.RollDegrees(circumference / 20f, 0.4f), Is.EqualTo(18f).Within(0.01f));
    }

    [Test]
    public void RollingBackwardsTurnsTheOtherWay()
    {
        Assert.That(WheelMath.RollDegrees(-0.05f, 0.4f), Is.LessThan(0f));
    }

    [Test]
    public void FastWheelsAreCappedSoSpokesDoNotLookReversed()
    {
        Assert.That(WheelMath.RollDegrees(5f, 0.4f), Is.EqualTo(WheelMath.MaxStepDegrees));
        Assert.That(WheelMath.RollDegrees(-5f, 0.4f), Is.EqualTo(-WheelMath.MaxStepDegrees));
        Assert.That(WheelMath.MaxStepDegrees, Is.LessThan(30f)); // half the 60° gap of a 6-spoke rim
    }

    [Test]
    public void NoRadiusMeansNoSpin()
    {
        Assert.That(WheelMath.RollDegrees(1f, 0f), Is.EqualTo(0f));
    }
}
