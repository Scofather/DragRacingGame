using System;

/// <summary>What makes one car's engine, gearbox and body its own: everything on <see cref="DragDrivetrain"/>
/// that upgrades don't change. The simulator and the game both apply it, so they can't drift apart.</summary>
public sealed class DrivetrainSpec
{
    private const float AirDensity = 1.225f, RoadRollingResistance = 0.015f;
    private const float GoodWindow = 0.12f; // share of max RPM below the perfect window that still counts as Good

    public float   Mass;
    public float   WheelRadius;
    public float   RpmPerMps;          // engine RPM per m/s per unit of gear ratio
    public float   DragCoefficient;
    public float   RollingResistance;
    public float   IdleRPM;
    public float   MaxRPM;
    public float   PeakTorqueRPM;      // 0 = the shared torque curve
    public float   PerfectShiftRPM;
    public float   PerfectShiftMaxRPM;
    public float   AutoShiftRPM;
    public float[] GearRatios;

    /// <summary>The drivetrain the game launched with (DragDrivetrain's defaults).</summary>
    public static readonly DrivetrainSpec Standard = new DrivetrainSpec
    {
        Mass = 1500f, WheelRadius = 0.3f, RpmPerMps = 100f, DragCoefficient = 0.5f, RollingResistance = 0f,
        IdleRPM = 1000f, MaxRPM = 8000f, PeakTorqueRPM = 0f,
        PerfectShiftRPM = 7360f, PerfectShiftMaxRPM = 8000f, AutoShiftRPM = 6900f,
        GearRatios = new[] { 3.5f, 2.5f, 1.8f, 1.3f, 1.0f, 0.8f },
    };

    /// <summary>A drivetrain from road-car figures: drag area, final drive and a perfect-shift window in RPM.</summary>
    public static DrivetrainSpec RoadCar(float massKg, float cd, float areaM2, float wheelRadius, float idle,
        float redline, float peakTorqueRpm, float shiftMin, float shiftMax, float finalDrive, params float[] ratios)
    {
        return new DrivetrainSpec
        {
            Mass = massKg, WheelRadius = wheelRadius,
            RpmPerMps = (float)(60.0 / (2.0 * Math.PI * wheelRadius)) * finalDrive,
            DragCoefficient = 0.5f * AirDensity * cd * areaM2, RollingResistance = RoadRollingResistance,
            IdleRPM = idle, MaxRPM = redline, PeakTorqueRPM = peakTorqueRpm,
            PerfectShiftRPM = shiftMin, PerfectShiftMaxRPM = shiftMax, AutoShiftRPM = (shiftMin + shiftMax) / 2f,
            GearRatios = ratios,
        };
    }

    public void ApplyTo(DragDrivetrain d)
    {
        d.mass                    = Mass;
        d.wheelRadius             = WheelRadius;
        d.rpmPerMetrePerSecond    = RpmPerMps;
        d.dragCoefficient         = DragCoefficient;
        d.rollingResistance       = RollingResistance;
        d.idleRPM                 = IdleRPM;
        d.maxRPM                  = MaxRPM;
        d.peakTorqueRPM           = PeakTorqueRPM;
        d.perfectShiftFraction    = PerfectShiftRPM / MaxRPM;
        d.perfectShiftMaxFraction = PerfectShiftMaxRPM / MaxRPM;
        d.goodShiftFraction       = d.perfectShiftFraction - GoodWindow;
        d.autoShiftRPM            = AutoShiftRPM;
        d.gearRatios              = GearRatios;
    }
}
