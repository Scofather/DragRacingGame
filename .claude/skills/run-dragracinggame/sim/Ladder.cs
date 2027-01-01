// The career ladder's balance, run on the real DragDrivetrain.cs and Assets/Scripts/Career rules.
// Drivers (see the design doc's "Challenging but beatable" rules):
//   good player    manual, shifts at 0.88 x max RPM (a Good shift), reaction 0.25 s, the launch-menu
//                  step nearest the ideal launch RPM, no feathering, no nitro
//   skilled player shifts at 0.94 x max RPM (Perfect), reaction 0.20 s, feathers wheelspin (0.6)
//   rival          AIOpponent's formulas: average misses for single runs, sampled ones for win rates
using System.Globalization;

static class Ladder
{
    const float QuarterMile = 402.33f, Dt = 1f / 60f;
    public const int Samples = 200, Seed = 1234, StuckAfter = 30;
    public const int NormalBudget = 5, BossBudget = 8, NewCarBudget = 8;

    public static float Run(CarStats s, float grip, float shiftFraction, float launch, float lift, float reaction, float bias = 1f)
    {
        var d = new DragDrivetrain { gripMultiplier = grip, manual = true };
        s.ApplyTo(d);
        d.maxTorque *= bias; d.maxVelocity *= bias;
        d.launchRPM = launch;
        d.lineLock = true;
        for (int i = 0; i < 120; i++) d.Step(Dt, 1f);
        d.lineLock = false;
        float t = 0, z = 0, shiftRpm = d.maxRPM * shiftFraction;
        while (z < QuarterMile && t < 60)
        {
            if (!d.IsShifting && d.WheelRPM >= shiftRpm) d.ShiftUp();
            d.Step(Dt, d.IsSpinning ? lift : 1f);
            z += d.velocity * Dt; t += Dt;
        }
        return t + reaction;
    }

    static float Ideal(CarStats s, float grip, float bias = 1f)
    {
        var d = new DragDrivetrain { gripMultiplier = grip };
        s.ApplyTo(d);
        d.maxTorque *= bias; d.maxVelocity *= bias;
        return d.IdealLaunchRPM();
    }

    static float MenuLaunch(CarStats s, float grip) => Math.Clamp(MathF.Round(Ideal(s, grip) / 1000) * 1000, 2000, 6000);

    public static float Good(CarStats s, float grip) => Run(s, grip, 0.88f, MenuLaunch(s, grip), 1f, 0.25f);
    public static float Skilled(CarStats s, float grip) => Run(s, grip, 0.94f, MenuLaunch(s, grip), 0.6f, 0.20f);

    static float Lerp(float a, float b, float t) => a + (b - a) * t;

    // AIOpponent.Configure + Stage with the random parts at their average.
    public static float RivalAverage(RivalSpec r, CarStats s)
    {
        float launch = Math.Clamp(Ideal(s, r.WeatherGrip) + (1 - r.Skill) * 1650f, 1500f, s.Drivetrain.MaxRPM - 500f);
        return Run(s, r.WeatherGrip, Lerp(0.8f, 0.96f, r.Skill), launch, Lerp(1f, 0.6f, r.Skill), r.Reaction);
    }

    // AIOpponent.Configure + Stage with its random parts drawn from rng.
    public static float RivalSample(RivalSpec r, CarStats s, Random rng)
    {
        float U(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        float bias = Math.Clamp(1f + U(-0.05f, 0.05f), 0.7f, 1.2f);
        float reaction = Math.Max(0.05f, r.Reaction + U(-0.08f, 0.08f));
        float shift = Lerp(0.8f, 0.96f, r.Skill) + U(-150f, 150f) / s.Drivetrain.MaxRPM;
        float launch = Math.Clamp(Ideal(s, r.WeatherGrip, bias) + (1 - r.Skill) * U(800f, 2500f), 1500f, s.Drivetrain.MaxRPM - 500f);
        return Run(s, r.WeatherGrip, shift, launch, Lerp(1f, 0.6f, r.Skill), reaction, bias);
    }

    public static double WinRate(float playerTime, RivalSpec r, CarStats rivalStats)
    {
        var rng = new Random(Seed);
        int wins = 0;
        for (int i = 0; i < Samples; i++) if (playerTime < RivalSample(r, rivalStats, rng)) wins++;
        return wins / (double)Samples;
    }

    public static CarStats RivalStats(Catalog c, RivalSpec r) => Tuning.Compute(c.Car(r.CarId), r.Levels);

    /// <summary>The good player's time on the rival's car and levels plus the one extra upgrade step
    /// that helps most (an engine step can be worth nothing on a car whose tyres already spin).</summary>
    public static float GoodOneStepUp(Catalog c, RivalSpec r)
    {
        float best = float.MaxValue;
        foreach (var k in Useful)
        {
            if (r.Levels[(int)k] >= Tuning.MaxLevel) continue;
            var up = (int[])r.Levels.Clone();
            up[(int)k]++;
            best = Math.Min(best, Good(Tuning.Compute(c.Car(r.CarId), up), r.WeatherGrip));
        }
        return best;
    }

    static readonly UpgradeKind[] Useful = { UpgradeKind.Engine, UpgradeKind.Tyres, UpgradeKind.Turbo, UpgradeKind.Gearbox };

    /// <summary>A free good player's career: races the next rival, buys the next car as soon as it's
    /// unlocked (saving for it rather than upgrading the old one), otherwise spreads upgrades evenly
    /// over engine, tyres, turbo and gearbox until broke. Returns races spent on each rung; -1 marks a rung the player got stuck on.</summary>
    public static int[] Grind(Catalog c)
    {
        var p = PlayerProfile.NewGame(c.Cars[0]);
        var s = new CareerSession(c, p);
        var races = new int[c.Rivals.Count];
        while (p.LadderIndex < c.Rivals.Count)
        {
            int rung = p.LadderIndex;
            if (races[rung] >= StuckAfter) { races[rung] = -1; break; }
            races[rung]++;
            var setup = s.StartRace();
            bool won = Good(setup.Player, setup.WeatherGrip) < RivalAverage(setup.RivalSpec, setup.Rival);
            s.FinishRace(won, 0);

            CarSpec next = c.Cars.FirstOrDefault(car => car.Tier == s.CurrentCar.Tier + 1);
            if (next != null && s.CarUnlocked(next))
            {
                p.TryBuyCar(next, true);
                continue;
            }
            while (true)
            {
                var car = s.CurrentCar;
                var levels = p.LevelsFor(car.Id);
                // Even spread: the lowest track first (ties in Engine, Tyres, Turbo, Gearbox order).
                var cheapest = Useful.Where(k => levels[(int)k] < Tuning.MaxLevel)
                    .OrderBy(k => levels[(int)k]).Cast<UpgradeKind?>().FirstOrDefault();
                if (cheapest == null || !p.TryBuyUpgrade(cheapest.Value, car)) break;
            }
        }
        return races;
    }

    public static void Print(Catalog c)
    {
        var races = Grind(c);
        Console.WriteLine("rival                     tier  boss  grind-races  rival-avg  good@equal  skilled@equal  good+1@equal");
        for (int i = 0; i < c.Rivals.Count; i++)
        {
            var r = c.Rivals[i];
            var rs = RivalStats(c, r);
            string extra = r.IsBoss
                ? $"  {WinRate(Skilled(rs, r.WeatherGrip), r, rs),12:P0}  {WinRate(GoodOneStepUp(c, r), r, rs),11:P0}"
                : "";
            Console.WriteLine($"{i,2} {r.Name,-22} {c.Car(r.CarId).Tier,4}  {(r.IsBoss ? "yes" : "   "),4}  {(races[i] < 0 ? "STUCK" : races[i].ToString()),11}  {RivalAverage(r, rs),8:F2}s  {WinRate(Good(rs, r.WeatherGrip), r, rs),10:P0}{extra}");
        }
    }

    /// <summary>The design's balance rules. Returns the number of failed checks.</summary>
    public static int Check(Catalog c, Action<bool, string> check)
    {
        int before = failures;
        var inv = CultureInfo.InvariantCulture;
        var races = Grind(c);
        int stuck = Array.IndexOf(races, -1);
        Record(check, stuck < 0, stuck < 0 ? "ladder: a free good player clears every rival" : $"ladder: stuck on rival {stuck} after {StuckAfter} races");
        for (int i = 0; i < c.Rivals.Count && stuck < 0; i++)
        {
            var r = c.Rivals[i];
            bool firstOfNewTier = i > 0 && i % Catalog.RivalsPerTier == 0;
            int budget = r.IsBoss ? BossBudget : firstOfNewTier ? NewCarBudget : NormalBudget;
            Record(check, races[i] <= budget, $"ladder: rival {i} {r.Name} takes {races[i]} races (budget {budget})");
        }
        for (int i = 0; i < c.Rivals.Count; i++)
        {
            var r = c.Rivals[i];
            var rs = RivalStats(c, r);
            double good = WinRate(Good(rs, r.WeatherGrip), r, rs);
            string t(double x) => x.ToString("F2", inv);
            if (!r.IsBoss)
            {
                Record(check, good >= 0.45 && good <= 0.70, $"equal levels: good player beats rival {i} {r.Name} {t(good)} of races (0.45-0.70)");
                continue;
            }
            double skilled = WinRate(Skilled(rs, r.WeatherGrip), r, rs);
            double plusOne = WinRate(GoodOneStepUp(c, r), r, rs);
            Record(check, good <= 0.40, $"boss {i} {r.Name}: good player at equal levels wins {t(good)} (<= 0.40)");
            Record(check, skilled >= 0.60, $"boss {i} {r.Name}: skilled player at equal levels wins {t(skilled)} (>= 0.60)");
            Record(check, plusOne >= 0.60, $"boss {i} {r.Name}: good player one upgrade up wins {t(plusOne)} (>= 0.60)");
        }
        for (int i = 1; i < c.Rivals.Count; i++)
        {
            if (i % Catalog.RivalsPerTier == 0) continue;
            RivalSpec a = c.Rivals[i - 1], b = c.Rivals[i];
            float ta = RivalAverage(a, RivalStats(c, a)), tb = RivalAverage(b, RivalStats(c, b));
            Record(check, tb < ta, $"rival {i} {b.Name} is faster than rival {i - 1} ({tb.ToString("F3", inv)} < {ta.ToString("F3", inv)})");
        }
        // Paying more within a tier buys a faster car, whoever drives it.
        foreach (var dear in c.Cars)
            foreach (var cheap in c.Cars.Where(o => o.Tier == dear.Tier && o.Price < dear.Price))
                foreach (int level in new[] { 0, 1, 3, 5 })
                {
                    var levels = new[] { level, level, level, level, 0 };
                    CarStats a = Tuning.Compute(dear, levels), b = Tuning.Compute(cheap, levels);
                    float good = Good(b, 1f) - Good(a, 1f), skilled = Skilled(b, 1f) - Skilled(a, 1f);
                    Record(check, good > 0f && skilled > 0f, $"{dear.Name} beats {cheap.Name} at level {level} (good by {good.ToString("F2", inv)}s, skilled by {skilled.ToString("F2", inv)}s)");
                }
        return failures - before;
    }

    static int failures;
    static void Record(Action<bool, string> check, bool ok, string what)
    {
        if (!ok) failures++;
        check(ok, what);
    }
}
