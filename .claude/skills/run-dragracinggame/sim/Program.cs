// Headless drag-strip runs of Assets/Scripts/DragDrivetrain.cs, stepped at 60 fps the way
// CarPhysics steps it in the game. Usage (via driver.sh):
//   sim run [--weather sunny|rain|snow] [--gearbox auto|manual] [--launch 4000] [--shift 7900]
//           [--lift 1.0] [--reaction 0.25] [--bias 1.0] [--trace]
//   sim rivals     each rival difficulty vs reference player runs, per weather
//   sim selftest   checks the rival balance rules below; exits 1 if one breaks
using System.Globalization;
using System.Text.RegularExpressions;

const float QuarterMile = 402.33f, Dt = 1f / 60f;
var grips = new Dictionary<string, float> { ["sunny"] = 1f, ["rain"] = 0.8f, ["snow"] = 0.6f }; // WeatherSystem.cs
var inv = CultureInfo.InvariantCulture;
string[] Names = { "EASY", "MEDIUM", "HARD" };

var argv = args.ToList();
string Opt(string name, string def) { int i = argv.IndexOf("--" + name); return i >= 0 && i + 1 < argv.Count ? argv[i + 1] : def; }
float F(string name, float def) => float.Parse(Opt(name, def.ToString(inv)), inv);

string mode = argv.Count > 0 ? argv[0] : "run";
if (mode == "run")
{
    string weather = Opt("weather", "sunny");
    bool manual = Opt("gearbox", "auto") == "manual";
    var r = Race(grips[weather], manual, F("shift", 7900), F("launch", 4000), F("bias", 1), F("lift", 1), F("reaction", 0.25f), argv.Contains("--trace"));
    Console.WriteLine($"weather={weather} gearbox={(manual ? "manual" : "auto")} launch={F("launch", 4000)} ideal_launch={r.Ideal}");
    Console.WriteLine($"reaction={F("reaction", 0.25f):F3}s  60ft={r.SixtyFt:F3}s  eighth={r.Eighth:F2}s  ET={r.Et:F2}s  total={r.Et + F("reaction", 0.25f):F2}s  trap={r.TrapKmh:F0}km/h");
    Console.WriteLine($"wheelspin={r.SpinTime:F2}s  shifts={string.Join(",", r.Grades)}");
}
else if (mode == "rivals")
{
    foreach (var (w, g) in grips)
    {
        var b = Balance(g);
        Console.WriteLine($"== {w} (ideal launch {b.Ideal})");
        for (int i = 0; i < 3; i++) Console.WriteLine($"  rival {Names[i],-6}            {b.Rival[i]:F2}s");
        Console.WriteLine($"  player auto, launch 4000, RT .30   {b.Auto:F2}s");
        Console.WriteLine($"  player manual perfect, RT .20      {b.Manual:F2}s");
        Console.WriteLine($"  ...and feathering wheelspin        {b.Feathered:F2}s");
    }
}
else if (mode == "selftest")
{
    // The tuning promise (SKILL.md): Easy is beatable on auto, Hard needs near-perfect manual driving.
    // "Faster" means by at least one 60 fps frame: the sim moves in whole frames, so a smaller gap is a tie.
    int failed = 0;
    bool Faster(float a, float b) => a <= b - Dt + 1e-4f;
    void Check(bool ok, string what)
    {
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {what}");
        if (!ok) failed++;
    }
    foreach (var (w, g) in grips)
    {
        var b = Balance(g);
        string t(float x) => x.ToString("F3", inv);
        Check(Faster(b.Rival[1], b.Rival[0]) && Faster(b.Rival[2], b.Rival[1]),
            $"{w}: rivals get faster with difficulty ({t(b.Rival[0])} > {t(b.Rival[1])} > {t(b.Rival[2])})");
        Check(Faster(b.Auto, b.Rival[0]), $"{w}: auto player beats EASY ({t(b.Auto)} < {t(b.Rival[0])})");
        Check(Faster(b.Auto, b.LuckyEasy), $"{w}: auto player beats EASY on its luckiest race ({t(b.Auto)} < {t(b.LuckyEasy)})");
        Check(Faster(b.Rival[2], b.Auto), $"{w}: HARD beats the auto player ({t(b.Rival[2])} < {t(b.Auto)})");
        Check(Faster(b.Feathered, b.Rival[2]), $"{w}: the best manual driving beats HARD ({t(b.Feathered)} < {t(b.Rival[2])})");
    }
    Console.WriteLine(failed == 0 ? "SELFTEST OK" : $"SELFTEST FAILED ({failed})");
    return failed == 0 ? 0 : 1;
}
else
{
    Console.Error.WriteLine("usage: sim run [options] | sim rivals | sim selftest");
    return 2;
}
return 0;

static float Lerp(float a, float b, float t) => a + (b - a) * t;

// Total times (reaction + ET) for each rival difficulty and the reference player runs at grip `g`.
// Difficulty tables are read from GameManager.cs so this stays in step with the game.
static BalanceResult Balance(float g)
{
    var inv = CultureInfo.InvariantCulture;
    string gm = File.ReadAllText(Path.Combine(Environment.GetEnvironmentVariable("REPO") ?? ".", "Assets/Scripts/GameManager.cs"));
    float[] Arr(string name) => Regex.Match(gm, name + @"\s*=\s*\{([^}]*)\}").Groups[1].Value
        .Split(',').Select(s => float.Parse(s.Trim().TrimEnd('f'), inv)).ToArray();
    float[] bias = Arr("DifficultyBias"), react = Arr("DifficultyReaction"), skill = Arr("DifficultySkill");
    float ideal = new DragDrivetrain { gripMultiplier = g }.IdealLaunchRPM();
    float bestMenu = Math.Clamp(MathF.Round(ideal / 1000) * 1000, 2000, 6000); // menu steps
    // Mirrors AIOpponent.Configure/Stage. `miss` is the launch RPM miss draw (800..2500), `shiftJitter` the
    // shift point's (-150..150).
    float Rival(float b, float reaction, float s, float miss, float shiftJitter)
    {
        float aiIdeal = new DragDrivetrain { gripMultiplier = g, maxTorque = 2000 * b }.IdealLaunchRPM();
        return Race(g, true, 8000 * Lerp(0.8f, 0.96f, s) + shiftJitter, Math.Min(7500, aiIdeal + (1 - s) * miss), b, Lerp(1, 0.6f, s), reaction, false).Et + reaction;
    }
    var rival = new float[3];
    for (int i = 0; i < 3; i++) rival[i] = Rival(bias[i], react[i], skill[i], 1650, 0); // average race
    // AIOpponent's per-race luck all at its best: speed +randomVariance (0.05), reaction -0.08 s,
    // smallest launch miss, latest shift point.
    float luckyEasy = Rival(bias[0] + 0.05f, react[0] - 0.08f, skill[0], 800, 150);
    return new BalanceResult(ideal, rival, luckyEasy,
        Race(g, false, 0, 4000, 1, 1, .30f, false).Et + .30f,
        Race(g, true, 7900, bestMenu, 1, 1, .20f, false).Et + .20f,
        Race(g, true, 7900, bestMenu, 1, 0.6f, .20f, false).Et + .20f);
}

static Result Race(float grip, bool manual, float shiftRpm, float launch, float bias, float lift, float reaction, bool trace)
{
    var d = new DragDrivetrain { gripMultiplier = grip, manual = manual, launchRPM = launch };
    d.maxTorque *= bias; d.maxVelocity *= bias;
    float ideal = d.IdealLaunchRPM();
    d.lineLock = true;
    for (int i = 0; i < 120; i++) d.Step(Dt, 1f); // staged: rev against the two-step
    d.lineLock = false;
    float t = 0, z = 0, spin = 0, sixty = 0, eighth = 0, nextTrace = 0;
    var grades = new List<string>();
    while (z < QuarterMile && t < 60)
    {
        if (manual && !d.IsShifting && d.WheelRPM >= shiftRpm)
        {
            var g = d.ShiftUp();
            if (g != ShiftGrade.None) grades.Add(g.ToString());
        }
        d.Step(Dt, d.IsSpinning ? lift : 1f);
        z += d.velocity * Dt; t += Dt;
        if (d.IsSpinning) spin += Dt;
        if (sixty == 0 && z >= 18.288f) sixty = t;
        if (eighth == 0 && z >= QuarterMile / 2) eighth = t;
        if (trace && t >= nextTrace)
        {
            Console.WriteLine($"t={t,5:F2} z={z,6:F1}m gear={d.gear} rpm={d.EngineRPM,5:F0} kmh={d.velocity * 3.6f,5:F0}{(d.IsSpinning ? " SPIN" : "")}{(d.IsShifting ? " shift" : "")}");
            nextTrace += 0.25f;
        }
    }
    if (!manual) grades.Add("(auto)");
    return new Result(t, d.velocity * 3.6f, sixty, eighth, spin, ideal, grades);
}

record BalanceResult(float Ideal, float[] Rival, float LuckyEasy, float Auto, float Manual, float Feathered);
record Result(float Et, float TrapKmh, float SixtyFt, float Eighth, float SpinTime, float Ideal, List<string> Grades);
