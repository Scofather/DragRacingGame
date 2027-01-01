// Headless drag-strip runs of Assets/Scripts/DragDrivetrain.cs, stepped at 60 fps the way
// CarPhysics steps it in the game. Usage (via driver.sh):
//   sim run [--weather sunny|rain|snow] [--gearbox auto|manual] [--launch 4000] [--shift 7900]
//           [--lift 1.0] [--reaction 0.25] [--bias 1.0] [--trace]
//   sim selftest   checks the career ladder's balance rules (Ladder.cs); exits 1 if one breaks
//   sim ladder     the career ladder: races each rung takes a free good player, and win rates (Ladder.cs)
using System.Globalization;

const float QuarterMile = 402.33f, Dt = 1f / 60f;
var grips = new Dictionary<string, float> { ["sunny"] = 1f, ["rain"] = 0.8f, ["snow"] = 0.6f }; // WeatherSystem.cs
var inv = CultureInfo.InvariantCulture;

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
else if (mode == "ladder")
{
    Ladder.Print(Catalog.Default);
}
else if (mode == "selftest")
{
    int failed = 0;
    void Check(bool ok, string what)
    {
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {what}");
        if (!ok) failed++;
    }
    Ladder.Check(Catalog.Default, Check);
    // The simulated player buys the first car of each tier, so list the Apex cars first to check that career too.
    var d = Catalog.Default;
    var apexFirst = d.Cars.Take(1).Concat(d.Cars.Skip(1)
        .OrderBy(c => c.Tier).ThenBy(c => c.Drivetrain == DrivetrainSpec.Standard)).ToList();
    Ladder.Check(new Catalog(apexFirst, d.Rivals), (ok, what) => Check(ok, "apex cars: " + what));
    Console.WriteLine(failed == 0 ? "SELFTEST OK" : $"SELFTEST FAILED ({failed})");
    return failed == 0 ? 0 : 1;
}
else
{
    Console.Error.WriteLine("usage: sim run [options] | sim ladder | sim selftest");
    return 2;
}
return 0;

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

record Result(float Et, float TrapKmh, float SixtyFt, float Eighth, float SpinTime, float Ideal, List<string> Grades);
