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
        0.45f, 0.45f, 0.41f, 0.42f, 0.41f, 0.37f, 0.37f, 0.38f, 0.38f, 0.40f,
        0.47f, 0.46f, 0.46f, 0.44f, 0.43f, 0.43f, 0.41f, 0.37f, 0.37f, 0.40f,
        0.49f, 0.42f, 0.45f, 0.39f, 0.38f, 0.38f, 0.44f, 0.38f, 0.37f, 0.43f,
        0.45f, 0.51f, 0.44f, 0.47f, 0.46f, 0.48f, 0.41f, 0.42f, 0.42f, 0.52f,
    };
    private const float RivalReactionFirst = 0.32f, RivalReactionLast = 0.26f;
    // Bosses: a good player at equal upgrades wins about a quarter of races; perfect shifting or one
    // extra upgrade step wins most of them.
    private static readonly float[] BossReaction = { 0.18f, 0.18f, 0.24f, 0.24f };

    private static readonly string[] RivalNames =
    {
        "Dusty", "Pip", "Rook", "Moxie", "Tango", "Slate", "Juno", "Brisk", "Vex", "Old Man Harrow",
        "Flint", "Sable", "Nova", "Quill", "Ember", "Rivet", "Lark", "Cinder", "Wren", "Madame Kestler",
        "Bolt", "Onyx", "Talon", "Jinx", "Marlow", "Sorrel", "Pike", "Vesper", "Dax", "The Foundry Twins",
        "Ash", "Corvid", "Halo", "Ricochet", "Mirage", "Zephyr", "Grail", "Nyx", "Sterling", "Queen Aurelia",
    };

    public static readonly Catalog Default = BuildDefault();

    private static Catalog BuildDefault()
    {
        var cars = new List<CarSpec>();
        for (int t = 0; t < CarIds.Length; t++)
            cars.Add(new CarSpec(CarIds[t], CarNames[t], t, CarPrice[t], CarTorque[t], CarMaxVel[t], CarGrip[t]));

        var rivals = new List<RivalSpec>();
        for (int t = 0; t < CarIds.Length; t++)
        {
            for (int r = 0; r < RivalsPerTier; r++)
            {
                bool boss = r == RivalsPerTier - 1;
                float k = r / (float)(RivalsPerTier - 2);
                var levels = new int[5];
                for (int pt = 0; pt < RivalPoints[r]; pt++)
                {
                    int kind = (int)PointOrder[pt % PointOrder.Length];
                    levels[kind] = Math.Min(Tuning.MaxLevel, levels[kind] + 1);
                }
                int reward = boss ? BossReward[t] : (int)Math.Round(RewardBase[t] * (1f + RewardStepPerRung * r));
                int i = t * RivalsPerTier + r;
                rivals.Add(new RivalSpec("rival_" + i, RivalNames[i], CarIds[t], levels,
                    RivalSkill[i],
                    boss ? BossReaction[t] : RivalReactionFirst + (RivalReactionLast - RivalReactionFirst) * k,
                    1f, boss, reward));
            }
        }
        return new Catalog(cars, rivals);
    }
}
