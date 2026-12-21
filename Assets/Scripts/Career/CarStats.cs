/// <summary>A car's numbers after upgrades, ready to copy onto the physics.</summary>
public struct CarStats
{
    public float MaxTorque;
    public float MaxVelocity;
    public float TyreGrip;
    public float ManualShiftTime;
    public float AutoShiftTime;
    public float NitroBoost;
    public float NitroCapacity;

    public void ApplyTo(DragDrivetrain d)
    {
        d.maxTorque       = MaxTorque;
        d.maxVelocity     = MaxVelocity;
        d.tyreGrip        = TyreGrip;
        d.manualShiftTime = ManualShiftTime;
        d.autoShiftTime   = AutoShiftTime;
    }
}
