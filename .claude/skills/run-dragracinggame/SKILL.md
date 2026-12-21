---
name: run-dragracinggame
description: Build-check, test and simulate the Unity drag racing game headlessly. Use when asked to run, build, compile, test or check DragRacingGame scripts, tune or verify car physics (launch RPM, wheelspin, shift timing, quarter-mile times), or balance the rival AI difficulties. The Unity editor can't run in a container, so this checks the code and simulates races instead of playing the scene.
---

This is a Unity 6 project (`ProjectSettings/ProjectVersion.txt`: 6000.6.2f1). The scene is built by
the editor menu *Tools → Build Complete Drag Racing Game* (`Assets/Editor/MasterAutomator.cs`).
Agents can't open Unity here, so they use `.claude/skills/run-dragracinggame/driver.sh`:

- `check` compiles every script in `Assets/Scripts` and `Assets/Editor` against Unity reference
  assemblies from NuGet. It catches type and API errors before anyone opens the editor.
- `test` runs the unit tests in `Tests/CareerTests` (NUnit, `dotnet test`) against the plain-C# career
  rules in `Assets/Scripts/Career/` (upgrades, cash, ladder, saves, ad pacing, purchases). Code in
  `Career/` must not use `UnityEngine` and must stay C# 9 (no `record`, no `init`).
- `sim` runs quarter-mile races on the game's real `Assets/Scripts/DragDrivetrain.cs` (plain C#,
  no Unity), the engine/clutch/gearbox/tyre model that `CarPhysics` wraps. Most physics and
  balance changes can be checked here.

Paths are relative to the repo root. Builds happen in `/tmp/dragracing-driver`; the repo stays clean.

## Prerequisites

```bash
apt-get install -y dotnet-sdk-8.0
```

The first `check` downloads the `UnityEngine.Modules` and `Unity3D.UnityEngine.UI` packages from
nuget.org.

## Run (agent path)

```bash
.claude/skills/run-dragracinggame/driver.sh check
```

Prints `CHECK OK (ignored 3 known Unity-6-only errors in Assets/Editor)` and exits 0. Otherwise it
lists the errors with file and line, prints `CHECK FAILED` and exits 1.

```bash
.claude/skills/run-dragracinggame/driver.sh sim run --weather rain --gearbox manual --launch 3000
```

```
weather=rain gearbox=manual launch=3000 ideal_launch=2600
reaction=0.250s  60ft=1.900s  eighth=6.92s  ET=10.38s  total=10.63s  trap=229km/h
wheelspin=1.18s  shifts=Perfect,Perfect,Perfect,Perfect
```

`sim run` options (all optional): `--weather sunny|rain|snow`, `--gearbox auto|manual`,
`--launch <rpm>` (two-step RPM while staged), `--shift <rpm>` (manual upshift point, default 7900),
`--lift <0..1>` (throttle while the tyres spin; 1 = floor it), `--reaction <s>`, `--bias <x>`
(torque/top-speed multiplier, as the rival gets), `--trace` (a line every 0.25 s: gear, RPM, km/h,
`SPIN`, `shift`).

```bash
.claude/skills/run-dragracinggame/driver.sh sim rivals
```

Prints, per weather, each rival difficulty's quarter-mile time next to reference player runs (auto
with a 4,000 launch; perfect manual; perfect manual plus easing off when the tyres spin). It
reads `DifficultyBias/Reaction/Skill` from `GameManager.cs`, so it reflects edits there. The rival's
shift and launch formulas are copied from `AIOpponent.cs`, so update `sim/Program.cs` if those
change. Rule of thumb from the current tuning: Easy is beatable on auto, Hard needs near-perfect
manual driving.

```bash
.claude/skills/run-dragracinggame/driver.sh sim selftest
```

Turns that rule into checks, per weather, and exits 1 if one fails (`SELFTEST FAILED (n)`): the
rivals get faster from Easy to Hard, the auto reference run beats Easy, Hard beats the auto run,
and the feathering manual run beats Hard. Each must win by at least one 60 fps frame, since the
sim moves in whole frames and a smaller gap is a tie. Run it after changing the difficulty tables
in `GameManager.cs`, `AIOpponent.cs` or `DragDrivetrain.cs`.

```bash
.claude/skills/run-dragracinggame/driver.sh sim ladder
```

The career ladder (`Assets/Scripts/Career/CatalogDefault.cs`, drivers defined at the top of `sim/Ladder.cs`):
per rival, the races a free "good" player needs in a simulated career (spreading upgrades evenly, saving
for each new car), the rival's average time, and win rates over 200 seeded races: the good player at
equal upgrades, and for bosses the skilled player at equal upgrades and the good player one best
upgrade step up. `sim selftest` also checks the design's balance rules on it: every rival cleared,
at most 5 races per normal rival, 8 per boss and 8 for the first rival after a boss, equal-upgrade
win rate 0.45-0.70 for normal rivals, bosses <= 0.40 for the good player and >= 0.60 for the skilled
player and for one extra upgrade, and each rival faster than the one before. After changing car,
rival, reward or upgrade numbers, run `sim ladder` and `sim selftest`. Re-calibrating rival skill is
easiest with a throwaway program that searches each rival's skill against `Ladder.WinRate`.

## Run (human path)

Open the folder in Unity 6000.6.2f1 → *Tools → Build Complete Drag Racing Game* → Play. *(Auto
Demo)* builds a scene that drives itself. Not possible in this container.

## Gotchas

- **The Unity editor can't run here.** Unity's download hosts aren't on this environment's network
  allowlist, and the editor needs a signed-in license, so nothing here can play the scene or take
  a screenshot. `check` + `sim` is the whole headless surface. Gameplay feel, UI layout and the
  scene builder still need someone to press Play in Unity.
- **The reference assemblies are Unity 2021.3/2020.3, not Unity 6.** `Assets/Editor/MasterAutomator.cs`
  uses `FindObjectsByType<T>()` with no arguments and `UnityEngine.InputSystem`, which those
  don't have. `driver.sh` filters exactly those 3 errors. New code using other Unity-6-only APIs
  will show up as false errors; add the pattern to `known=` in `driver.sh`.
- **`UnityEditor` isn't on NuGet.** `check/EditorStubs.cs` stubs the few editor APIs the builder uses
  (`MenuItem`, `UnityEventTools`, `EditorSceneManager`). If the builder starts using more
  `UnityEditor` API, `check` fails in `Assets/Editor` with `CS0246: The type or namespace name
  '<Name>' could not be found`. Add a stub; that is not a real error.
- **The committed `Assets/Scenes/SampleScene.unity` is out of date.** It predates the menu, rival and
  launch UI, and has `autoRace: 1`. Read the builder, not the scene, to learn how objects are wired.
  `GameManager` adds missing controls at runtime for old scenes.
- **`sim` steps at a fixed 60 fps**; the game steps at the real frame rate. Times can differ by a
  frame or two from in-editor runs.

## Troubleshooting

- **`CHECK FAILED` with an error in a file you didn't touch, mentioning a Unity type or method**:
  probably a Unity 6 API missing from the 2021.3 reference assemblies. Check that it exists in
  Unity 6 before treating it as a bug, then add it to `known=`.
