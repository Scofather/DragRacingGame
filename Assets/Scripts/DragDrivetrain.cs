using System;

public enum ShiftGrade { None, Early, Good, Perfect, Late }

// Engine, clutch, gearbox and tyre model for one car. Plain C# with no UnityEngine
// dependency, so it can be stepped and tuned outside the editor; CarPhysics wraps it.
public sealed class DragDrivetrain
{
    // ── Engine & gearbox ───────────────────────────────────────────────────
    public float maxTorque = 2000f;
    public float[] gearRatios = { 3.5f, 2.5f, 1.8f, 1.3f, 1.0f, 0.8f };
    public float maxRPM = 8000f;
    public float idleRPM = 1000f;
    public float rpmPerMetrePerSecond = 100f; // engine RPM per m/s per unit of gear ratio
    public float wheelRadius = 0.3f;
    public float peakTorqueRPM = 0f;          // where this engine peaks; 0 = the shared TorqueCurve

    // ── Body ───────────────────────────────────────────────────────────────
    public float mass = 1500f;
    public float dragCoefficient = 0.5f;
    public float rollingResistance = 0f;      // share of the car's weight
    public float maxVelocity = 100f;

    // ── Tyres ──────────────────────────────────────────────────────────────
    public float tyreGrip = 1.8f;           // drag slicks on a prepped strip
    public float gripMultiplier = 1f;       // weather: 1 sunny, 0.8 rain, 0.6 snow (WeatherSystem)
    public float spinGripFraction = 0.6f;   // a spinning tyre only pushes this share of its grip
    public float regainGripFraction = 0.9f; // drive must fall below this share of grip to hook up again

    // ── Launch ─────────────────────────────────────────────────────────────
    public float launchRPM = 4500f;       // two-step limiter while the car is held on the line
    public float clutchSlipRate = 4000f;  // RPM per second the slipping clutch pulls the engine down
    public float launchKick = 0.9f;       // extra torque from a clutch dump, per (slip RPM / maxRPM)

    // ── Shifting ───────────────────────────────────────────────────────────
    public bool manual;
    public float manualShiftTime = 0.2f;
    public float autoShiftTime = 0.35f;
    public float autoShiftRPM = 6900f;
    public float perfectShiftFraction = 0.92f; // of maxRPM
    public float perfectShiftMaxFraction = 1f; // past this a shift is only good; 1 = perfect up to the limiter
    public float goodShiftFraction = 0.80f;
    public float limiterGrace = 0.12f;         // seconds on the limiter before a shift counts as late

    // ── State ──────────────────────────────────────────────────────────────
    public float velocity;
    public int gear = 1;
    public bool lineLock;       // held on the line: throttle revs the engine, the car stays put

    public float EngineRPM { get; private set; }
    public float WheelRPM => velocity * Ratio * rpmPerMetrePerSecond;
    public bool IsSpinning { get; private set; }
    public bool IsShifting => shiftTimer > 0f;
    public bool IsClutchSlipping => slipRPM > WheelRPM;
    public bool OnLimiter => WheelRPM >= maxRPM;
    public float GripForce => tyreGrip * gripMultiplier * mass * 9.81f;

    private float Ratio => Math.Max(gearRatios[Math.Clamp(gear, 1, gearRatios.Length) - 1], 0.01f);

    private float slipRPM;
    private float shiftTimer;
    private float limiterTimer;
    private float spinFlare;

    public DragDrivetrain() { EngineRPM = idleRPM; }

    // Normalised torque by RPM: soft below 4,000, peak near 6,000, tailing off to the limiter.
    public static float TorqueCurve(float rpmFraction)
    {
        float x = rpmFraction;
        if (x <= 0.125f) return 0.5f;
        if (x <= 0.5f)   return Lerp(0.5f, 0.85f, (x - 0.125f) / 0.375f);
        if (x <= 0.75f)  return Lerp(0.85f, 1.0f, (x - 0.5f) / 0.25f);
        if (x <= 0.9f)   return Lerp(1.0f, 0.97f, (x - 0.75f) / 0.15f);
        return Lerp(0.97f, 0.88f, Math.Min(1f, (x - 0.9f) / 0.1f));
    }

    /// <summary>This engine's share of peak torque at <paramref name="rpm"/>.</summary>
    public float TorqueAt(float rpm)
    {
        if (peakTorqueRPM <= 0f)  return TorqueCurve(rpm / maxRPM);
        if (rpm <= idleRPM)       return 0.62f;
        if (rpm <= peakTorqueRPM)
            return 0.62f + 0.38f * (float)Math.Sin((rpm - idleRPM) / (peakTorqueRPM - idleRPM) * Math.PI / 2.0);
        float t = Math.Min(1f, (rpm - peakTorqueRPM) / (maxRPM - peakTorqueRPM));
        return 1f - 0.16f * t * t;
    }

    public void Step(float dt, float throttle)
    {
        if (dt <= 0f) return;
        throttle = Math.Clamp(throttle, 0f, 1f);

        if (lineLock)
        {
            // Revs build against the two-step; the clutch dump on release uses whatever is stored here.
            float target = Math.Min(idleRPM + throttle * (maxRPM - idleRPM), Math.Max(launchRPM, idleRPM));
            float rate = target > EngineRPM ? 12000f : 6000f;
            EngineRPM = MoveTowards(EngineRPM, target, rate * dt);
            slipRPM = EngineRPM;
            IsSpinning = false;
            spinFlare = 0f;
            shiftTimer = Math.Max(0f, shiftTimer - dt);
            return;
        }

        float wheelRPM = WheelRPM;
        if (slipRPM > wheelRPM) slipRPM = Math.Max(wheelRPM, slipRPM - clutchSlipRate * dt);
        bool slipping = slipRPM > wheelRPM;

        float drive = 0f;
        if (shiftTimer > 0f)
        {
            shiftTimer -= dt;
        }
        else if (wheelRPM >= maxRPM)
        {
            limiterTimer += dt; // fuel cut
        }
        else if (throttle > 0f)
        {
            float rpm = slipping ? slipRPM : Math.Max(wheelRPM, idleRPM);
            float kick = slipping ? 1f + launchKick * (slipRPM - wheelRPM) / maxRPM : 1f;
            drive = maxTorque * TorqueAt(rpm) * kick * throttle * Ratio / wheelRadius;
        }

        float grip = GripForce;
        if (!IsSpinning && drive > grip)                           IsSpinning = true;
        else if (IsSpinning && drive < grip * regainGripFraction)  IsSpinning = false;

        float delivered = IsSpinning ? grip * spinGripFraction : drive;
        float rolling = velocity > 0.05f ? rollingResistance * mass * 9.81f : 0f;
        float accel = (delivered - dragCoefficient * velocity * velocity - rolling) / mass;
        velocity = Math.Clamp(velocity + accel * dt, 0f, maxVelocity);

        if (!manual && gear < gearRatios.Length && shiftTimer <= 0f && WheelRPM >= autoShiftRPM)
            Shift(+1);

        spinFlare = MoveTowards(spinFlare, IsSpinning ? 1800f : 0f, 8000f * dt);
        float shown;
        if (slipping)            shown = slipRPM;
        else if (velocity <= 0f) shown = MoveTowards(EngineRPM, idleRPM, 6000f * dt);
        else                     shown = Math.Max(WheelRPM, idleRPM);
        EngineRPM = Math.Min(maxRPM, shown + spinFlare);
    }

    // Returns the grade of a manual upshift made while racing; None for anything else.
    public ShiftGrade ShiftUp()
    {
        if (gear >= gearRatios.Length) return ShiftGrade.None;
        ShiftGrade grade = velocity > 1f && !lineLock ? Grade(WheelRPM, limiterTimer) : ShiftGrade.None;
        Shift(+1);
        return grade;
    }

    public void ShiftDown()
    {
        if (gear > 1) Shift(-1);
    }

    public ShiftGrade Grade(float rpm, float timeOnLimiter)
    {
        if (timeOnLimiter > limiterGrace)            return ShiftGrade.Late;
        if (perfectShiftMaxFraction < 1f && rpm > perfectShiftMaxFraction * maxRPM) return ShiftGrade.Good;
        if (rpm >= perfectShiftFraction * maxRPM)    return ShiftGrade.Perfect;
        if (rpm >= goodShiftFraction * maxRPM)       return ShiftGrade.Good;
        return ShiftGrade.Early;
    }

    // The highest launch RPM whose clutch dump in first gear stays inside the tyres' grip.
    public float IdealLaunchRPM()
    {
        float best = idleRPM;
        float ratio = Math.Max(gearRatios[0], 0.01f);
        for (float rpm = idleRPM; rpm <= maxRPM; rpm += 100f)
        {
            float kick = 1f + launchKick * rpm / maxRPM;
            float drive = maxTorque * TorqueAt(rpm) * kick * ratio / wheelRadius;
            if (drive <= GripForce) best = rpm;
        }
        return best;
    }

    public void ResetState()
    {
        velocity = 0f; gear = 1; lineLock = false;
        EngineRPM = idleRPM; slipRPM = 0f; shiftTimer = 0f; limiterTimer = 0f; spinFlare = 0f;
        IsSpinning = false;
    }

    private void Shift(int dir)
    {
        gear = Math.Clamp(gear + dir, 1, gearRatios.Length);
        shiftTimer = manual ? manualShiftTime : autoShiftTime;
        limiterTimer = 0f;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
    private static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
}
