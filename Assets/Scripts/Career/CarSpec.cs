/// <summary>A buyable car's stock numbers. Upgrades scale these (see <see cref="Tuning"/>).</summary>
public sealed class CarSpec
{
    public string Id;
    public string Name;
    public int    Tier;
    public int    Price;
    public float  Torque;
    public float  MaxVelocity;
    public float  Grip;
    public string ModelPath;   // Resources path of the car's model prefab; missing = the built-in shapes
    public DrivetrainSpec Drivetrain;

    public CarSpec(string id, string name, int tier, int price, float torque, float maxVelocity, float grip,
                   string modelPath = null, DrivetrainSpec drivetrain = null)
    {
        Id = id; Name = name; Tier = tier; Price = price;
        Torque = torque; MaxVelocity = maxVelocity; Grip = grip;
        ModelPath = modelPath ?? "Cars/" + id;
        Drivetrain = drivetrain ?? DrivetrainSpec.Standard;
    }
}
