using System;
using System.Collections.Generic;

/// <summary>Launch content. The numbers are tuned so <c>driver.sh sim selftest</c>'s ladder checks pass:
/// a good (not perfect) driver can clear every rival on cash a free player earns, within a few races.
/// Change them here, then re-run the sim.</summary>
public sealed partial class Catalog
{
    private static readonly string[] CarIds   = { "street_coupe", "kestrel_r", "ironclad_gt", "halcyon_x" };
    private static readonly string[] CarNames = { "Street Coupe", "Kestrel R", "Ironclad GT", "Halcyon X" };
    private static readonly int[]    CarPrice = { 0, 6000, 20000, 55000 };
    private static readonly float[]  CarTorque = { 1600f, 2000f, 2600f, 3400f };
    private static readonly float[]  CarMaxVel = { 85f, 100f, 115f, 130f };
    private static readonly float[]  CarGrip   = { 1.5f, 1.8f, 2.0f, 2.3f };

    // Apex Shift's cars. Gearing, weight, drag, redline, torque peak and shift window are theirs; torque and
    // grip are re-rated for this strip with the sim. They go after the four originals and not into CarIds:
    // the rivals are built one tier per CarIds entry. The Aether's tier opens after the last boss.
    private static CarSpec[] ApexCars() => new[]
    {
        new CarSpec("vortex_gt4", "Vortex GT-4", 0, 1500, 1860f, 86f, 1.98f, "Cars/street_coupe", // borrows the hatchback until it has a model
            DrivetrainSpec.RoadCar(1290f, 0.31f, 2.15f, 0.315f, 950f, 7600f, 5400f, 6650f, 7250f, 3.92f,
                3.38f, 2.12f, 1.48f, 1.12f, 0.89f, 0.74f)),
        new CarSpec("kurogane_kx", "Kurogane KX", 1, 6000, 2100f, 96f, 1.88f, null,
            DrivetrainSpec.RoadCar(1410f, 0.29f, 2.18f, 0.328f, 900f, 8000f, 5800f, 7100f, 7650f, 3.72f,
                3.62f, 2.28f, 1.56f, 1.18f, 0.94f, 0.77f)),
        new CarSpec("monarch_rs8", "Monarch RS-8", 2, 20000, 2540f, 123f, 2.87f, null,
            DrivetrainSpec.RoadCar(1520f, 0.28f, 2.24f, 0.335f, 880f, 8400f, 6100f, 7500f, 8050f, 3.58f,
                3.82f, 2.41f, 1.66f, 1.24f, 0.97f, 0.79f, 0.67f)),
        new CarSpec("nordic_680", "Nordic 680", 3, 55000, 2640f, 131f, 2.56f, null,
            DrivetrainSpec.RoadCar(1360f, 0.26f, 2.04f, 0.34f, 1000f, 8900f, 6600f, 7950f, 8550f, 3.45f,
                3.55f, 2.34f, 1.68f, 1.28f, 1.01f, 0.83f, 0.7f)),
        new CarSpec("aether_v12", "Aether V12", 4, 120000, 2770f, 142f, 2.75f, null,
            DrivetrainSpec.RoadCar(1280f, 0.24f, 1.98f, 0.345f, 1100f, 9500f, 7200f, 8600f, 9150f, 3.35f,
                3.68f, 2.48f, 1.78f, 1.34f, 1.05f, 0.86f, 0.72f)),
    };

    private static readonly int[]    RewardBase = { 250, 900, 2400, 6600 };
    private const float RewardStepPerRung = 0.12f;
    // A boss win pays most of the next car, so beating a boss leads straight to the new car.
    private static readonly int[] BossReward = { 4000, 12000, 35000, 50000 };

    // Upgrade points on a rival's car by rung (0..9, 9 = boss), spread Engine, Tyres, Turbo, Gearbox in turn.
    private static readonly int[] RivalPoints = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
    private static readonly UpgradeKind[] PointOrder =
        { UpgradeKind.Engine, UpgradeKind.Tyres, UpgradeKind.Turbo, UpgradeKind.Gearbox };

    // Driving skill (AIOpponent's 0..1) per rival, in ladder order. Calibrated with the sim so a good
    // player beats each normal rival in about 57% of races at equal upgrades. Not a smooth climb on
    // purpose: more power means more wheelspin, which a feathering rival handles far better than a
    // player holding full throttle, so the ladder gets harder through the rivals' upgrades.
    private static readonly float[] RivalSkill =
    {
        0.45f, 0.45f, 0.41f, 0.42f, 0.43f, 0.37f, 0.37f, 0.38f, 0.38f, 0.40f,
        0.47f, 0.46f, 0.46f, 0.44f, 0.43f, 0.43f, 0.41f, 0.37f, 0.37f, 0.40f,
        0.49f, 0.42f, 0.45f, 0.39f, 0.42f, 0.38f, 0.44f, 0.38f, 0.37f, 0.43f,
        0.45f, 0.51f, 0.44f, 0.47f, 0.42f, 0.48f, 0.41f, 0.42f, 0.42f, 0.52f,
    };
    private const float RivalReactionFirst = 0.32f, RivalReactionLast = 0.26f;
    // Bosses: a good player at equal upgrades wins about a quarter of races; perfect shifting or one
    // extra upgrade step wins most of them.
    private static readonly float[] BossReaction = { 0.18f, 0.18f, 0.24f, 0.24f };

    private static readonly string[] RivalNames =
    {
        "Dusty", "Pip", "Rune", "Moxie", "Viper Jax", "Slate", "Juno", "Brisk", "Vex", "Old Man Harrow",
        "Flint", "Sable", "Nova", "Quill", "Ember", "Rivet", "Lark", "Cinder", "Wren", "Madame Kestler",
        "Bolt", "Onyx", "Talon", "Jinx", "Rook Sterling", "Sorrel", "Pike", "Vesper", "Dax", "The Foundry Twins",
        "Ash", "Corvid", "Halo", "Ricochet", "Astrid Vance", "Zephyr", "Grail", "Nyx", "Argent", "Queen Aurelia",
    };

    // Apex Shift's crew race their own cars; every other rival drives their tier's original car.
    private static readonly Dictionary<int, string> CrewCars = new Dictionary<int, string>
    {
        { 4, "vortex_gt4" }, { 24, "monarch_rs8" }, { 34, "nordic_680" },
    };
    private const int StockCarRival = 4; // Viper Jax's Vortex is quick enough for that rung without upgrades

    public static readonly Catalog Default = BuildDefault();

    private static Catalog BuildDefault()
    {
        var cars = new List<CarSpec>();
        for (int t = 0; t < CarIds.Length; t++)
            cars.Add(new CarSpec(CarIds[t], CarNames[t], t, CarPrice[t], CarTorque[t], CarMaxVel[t], CarGrip[t]));
        cars.AddRange(ApexCars());

        var rivals = new List<RivalSpec>();
        for (int t = 0; t < CarIds.Length; t++)
        {
            for (int r = 0; r < RivalsPerTier; r++)
            {
                bool boss = r == RivalsPerTier - 1;
                float k = r / (float)(RivalsPerTier - 2);
                int i = t * RivalsPerTier + r;
                var levels = new int[5];
                int points = i == StockCarRival ? 0 : RivalPoints[r];
                for (int pt = 0; pt < points; pt++)
                {
                    int kind = (int)PointOrder[pt % PointOrder.Length];
                    levels[kind] = Math.Min(Tuning.MaxLevel, levels[kind] + 1);
                }
                int reward = boss ? BossReward[t] : (int)Math.Round(RewardBase[t] * (1f + RewardStepPerRung * r));
                string carId = CrewCars.TryGetValue(i, out string crewCar) ? crewCar : CarIds[t];
                rivals.Add(new RivalSpec("rival_" + i, RivalNames[i], carId, levels,
                    RivalSkill[i],
                    boss ? BossReaction[t] : RivalReactionFirst + (RivalReactionLast - RivalReactionFirst) * k,
                    1f, boss, reward));
            }
        }
        return new Catalog(cars, rivals);
    }
}
