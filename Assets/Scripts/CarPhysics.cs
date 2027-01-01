using System;
using UnityEngine;

public class CarPhysics : MonoBehaviour
{
    [Header("Engine")]
    public float maxTorque = 2000f;
    public float currentRPM = 0f;
    public int currentGear = 1;

    [Header("Physics")]
    [Tooltip("Tyre grip multiplier, set by WeatherSystem: 1 sunny, 0.8 rain, 0.6 snow.")]
    public float frictionCoefficient = 1.0f;
    public float maxVelocity = 100f;

    [Header("Launch & Traction")]
    [Tooltip("Grip of the tyres on a dry, prepped strip, before weather.")]
    public float tyreGrip = 1.8f;
    [Tooltip("Two-step limiter: the RPM the engine holds while the car is staged on the line.")]
    public float launchRPM = 4500f;

    [Header("Gearbox")]
    public bool isManual = false;
    public float manualShiftTime = 0.2f;
    public float autoShiftTime = 0.35f;

    [Header("State")]
    public float velocity = 0f;
    public bool isAccelerating = false;

    [Header("Audio & VFX")]
    public AudioSource engineAudio;
    public float minPitch = 0.8f;
    public float maxPitch = 2.5f;
    public ParticleSystem[] tireSmokeParticles;

    /// <summary>Raised for each graded manual upshift made while racing.</summary>
    public event Action<ShiftGrade> Shifted;

    /// <summary>Held on the line: throttle revs the engine to launchRPM and the car stays put.
    /// Releasing it dumps the clutch.</summary>
    public bool LineLock
    {
        get => drivetrain.lineLock;
        set => drivetrain.lineLock = value;
    }

    public bool  IsSpinning       => drivetrain.IsSpinning;
    public bool  IsShifting       => drivetrain.IsShifting;
    public bool  OnLimiter        => drivetrain.OnLimiter;
    public float WheelRPM         => drivetrain.WheelRPM;
    public float maxRPM             => spec.MaxRPM;
    public float PerfectShiftRPM    => spec.PerfectShiftRPM;
    public float PerfectShiftMaxRPM => spec.PerfectShiftMaxRPM;

    private readonly DragDrivetrain drivetrain = new DragDrivetrain();
    private DrivetrainSpec spec = DrivetrainSpec.Standard; // this car's gears, weight, redline and torque curve

    private void Awake()
    {
        var rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        SyncSettings();
        drivetrain.ResetState();
    }

    public void ApplyThrottle(float input)
    {
        isAccelerating = input > 0f;

        SyncSettings();
        drivetrain.velocity = velocity; // brakes and the AI's stop write velocity directly
        drivetrain.Step(Time.deltaTime, input);
        velocity    = drivetrain.velocity;
        currentRPM  = drivetrain.EngineRPM;
        currentGear = drivetrain.gear;

        // Not Rigidbody.MovePosition: that only applies on physics steps, so per-frame moves get dropped.
        transform.position += transform.forward * velocity * Time.deltaTime;

        UpdateEffects();
    }

    public void ShiftUp()
    {
        SyncSettings();
        drivetrain.velocity = velocity;
        ShiftGrade grade = drivetrain.ShiftUp();
        currentGear = drivetrain.gear;
        if (grade != ShiftGrade.None && isManual) Shifted?.Invoke(grade);
    }

    public void ShiftDown()
    {
        drivetrain.ShiftDown();
        currentGear = drivetrain.gear;
    }

    /// <summary>Sets the car's upgraded numbers. Call before AIOpponent/NitroBoost capture their base values.</summary>
    public void ApplyStats(CarStats s)
    {
        spec            = s.Drivetrain ?? DrivetrainSpec.Standard;
        maxTorque       = s.MaxTorque;
        maxVelocity     = s.MaxVelocity;
        tyreGrip        = s.TyreGrip;
        manualShiftTime = s.ManualShiftTime;
        autoShiftTime   = s.AutoShiftTime;
    }

    /// <summary>The highest launch RPM that stays inside the tyres' grip right now.</summary>
    public float IdealLaunchRPM()
    {
        SyncSettings();
        return drivetrain.IdealLaunchRPM();
    }

    // Nitro, the AI's difficulty and the weather change these fields at runtime, so copy them every step.
    private void SyncSettings()
    {
        spec.ApplyTo(drivetrain);
        drivetrain.maxTorque       = maxTorque;
        drivetrain.maxVelocity     = maxVelocity;
        drivetrain.tyreGrip        = tyreGrip;
        drivetrain.gripMultiplier  = frictionCoefficient;
        drivetrain.launchRPM       = launchRPM;
        drivetrain.manual          = isManual;
        drivetrain.manualShiftTime = manualShiftTime;
        drivetrain.autoShiftTime   = autoShiftTime;
    }

    private void UpdateEffects()
    {
        if (tireSmokeParticles == null) return;
        bool smokingWheels = drivetrain.IsSpinning;
        foreach (var ps in tireSmokeParticles)
        {
            if (ps == null) continue;
            var emission = ps.emission;
            emission.enabled = smokingWheels;
            if (smokingWheels && !ps.isPlaying) ps.Play();
            else if (!smokingWheels && ps.isPlaying) ps.Stop();
        }
    }

    private void Update()
    {
        if (engineAudio != null)
            engineAudio.pitch = Mathf.Lerp(minPitch, maxPitch, currentRPM / maxRPM);
    }
}
