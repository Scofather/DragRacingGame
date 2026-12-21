/// <summary>One rung of the ladder: who you race, in what car and how well they drive.</summary>
public sealed class RivalSpec
{
    public string Id;
    public string Name;
    public string CarId;
    public int[]  Levels;       // upgrade levels on their car, indexed by UpgradeKind
    public float  Skill;        // 0..1, as AIOpponent.Configure takes it
    public float  Reaction;     // seconds
    public float  WeatherGrip;  // 1 sunny, 0.8 rain, 0.6 snow
    public bool   IsBoss;
    public int    WinReward;

    public RivalSpec(string id, string name, string carId, int[] levels, float skill, float reaction,
                     float weatherGrip, bool isBoss, int winReward)
    {
        Id = id; Name = name; CarId = carId; Levels = levels; Skill = skill; Reaction = reaction;
        WeatherGrip = weatherGrip; IsBoss = isBoss; WinReward = winReward;
    }
}
