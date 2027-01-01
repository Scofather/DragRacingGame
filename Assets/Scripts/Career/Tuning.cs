using System;

/// <summary>What each upgrade level does and costs. The numbers are tuned against the ladder checks
/// in <c>driver.sh sim selftest</c>.</summary>
public static class Tuning
{
    public const int MaxLevel = 5;

    public const float StockManualShiftTime = 0.2f;   // DragDrivetrain defaults
    public const float StockAutoShiftTime   = 0.35f;
    public const float StockNitroBoost      = 1.4f;
    public const float StockNitroCapacity   = 60f;

    public const float EngineTorquePerLevel   = 0.06f;
    public const float TurboTorquePerLevel    = 0.04f;
    public const float TurboVelocityPerLevel  = 0.04f;
    public const float TyreGripPerLevel       = 0.08f;
    public const float ShiftTimeCutPerLevel   = 0.10f;  // share of the stock shift time
    public const float NitroBoostPerLevel     = 0.05f;
    public const float NitroCapacityPerLevel  = 10f;

    private static readonly int[]   BaseCost  = { 300, 600, 1000, 1600, 2500 };
    private static readonly float[] TierScale = { 1f, 3f, 8f, 18f, 30f };

    public static CarStats Compute(CarSpec car, int[] levels)
    {
        int engine = levels[(int)UpgradeKind.Engine], turbo = levels[(int)UpgradeKind.Turbo];
        int tyres = levels[(int)UpgradeKind.Tyres], gearbox = levels[(int)UpgradeKind.Gearbox];
        int nitro = levels[(int)UpgradeKind.Nitro];
        float shift = 1f - ShiftTimeCutPerLevel * gearbox;
        return new CarStats
        {
            MaxTorque       = car.Torque * (1f + EngineTorquePerLevel * engine + TurboTorquePerLevel * turbo),
            MaxVelocity     = car.MaxVelocity * (1f + TurboVelocityPerLevel * turbo),
            TyreGrip        = car.Grip * (1f + TyreGripPerLevel * tyres),
            ManualShiftTime = StockManualShiftTime * shift,
            AutoShiftTime   = StockAutoShiftTime * shift,
            NitroBoost      = StockNitroBoost + NitroBoostPerLevel * nitro,
            NitroCapacity   = StockNitroCapacity + NitroCapacityPerLevel * nitro,
            Drivetrain      = car.Drivetrain,
        };
    }

    /// <summary>Price of going up to <paramref name="nextLevel"/> (1..MaxLevel) on a car of <paramref name="tier"/>.</summary>
    public static int UpgradeCost(int tier, int nextLevel) =>
        (int)Math.Round(BaseCost[nextLevel - 1] * TierScale[tier]);
}
