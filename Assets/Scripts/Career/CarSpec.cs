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

    public CarSpec(string id, string name, int tier, int price, float torque, float maxVelocity, float grip)
    {
        Id = id; Name = name; Tier = tier; Price = price;
        Torque = torque; MaxVelocity = maxVelocity; Grip = grip;
    }
}
