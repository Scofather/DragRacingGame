/// <summary>Plain wheel-rolling arithmetic, kept free of Unity so it can be unit tested.</summary>
public static class WheelMath
{
    /// <summary>Most a wheel may visibly turn in one frame. Past half the gap between spokes
    /// (30° on a six-spoke rim) a wheel appears to spin backwards.</summary>
    public const float MaxStepDegrees = 25f;

    /// <summary>Degrees a wheel of <paramref name="radius"/> turns while rolling a signed distance.</summary>
    public static float RollDegrees(float distance, float radius)
    {
        if (radius <= 0f) return 0f;
        float degrees = distance / radius * (180f / 3.14159265f);
        if (degrees > MaxStepDegrees) return MaxStepDegrees;
        return degrees < -MaxStepDegrees ? -MaxStepDegrees : degrees;
    }
}
