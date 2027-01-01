# Apex Shift Physics and Cars in Quarter Mile Rivals: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Race Apex Shift's five cars, each with its own engine, gearing, weight and shift window, in the Unity game without breaking the career, saves or store products.

**Architecture:** Keep the one engine, `DragDrivetrain`. Move the per-car numbers that are fixed today into a `DrivetrainSpec` that each `CarSpec` carries. The four existing cars use `DrivetrainSpec.Standard`, which equals today's values, so they drive exactly as before. No second physics engine.

**Tech Stack:** Unity 6000.6.2f1, C# 9, NUnit through `dotnet test` (.NET 8), the repo's `driver.sh` simulator.

**Repo:** `Scofather/DragRacingGame`, base branch `master`. **Source of the car data:** `src/drag-engine.mjs` in `Scofather/cleanroom-mobile-arcade`.

**Spec:** the repo's `docs/superpowers/specs/2026-12-19-mobile-monetization-design.md` (balance rules), plus the owner's request: "moving Apex Shift's physics and cars into Quarter Mile Rivals".

## What was measured

A throwaway copy of the repo's real drivetrain and career code was changed as this plan describes. Neither repo was touched. Baseline before any change: 74/74 tests pass, `sim selftest` OK.

| Check in the prototype | Result |
|---|---|
| The 40 existing rivals after the engine change | every balance check passes |
| All nine cars and 3 new crew bosses, player buys the original cars | 125 of 125 checks pass, 66 races, worst rival 5 |
| Same, player starts in the Street Coupe and buys the Apex cars | 125 of 125 checks pass, 71 races, worst rival 5 |
| Same, player races tier 0 in the Vortex from the start | 125 of 125 checks pass, 77 races, worst rival 5 |

With Apex Shift's own power and grip the cars are 0.9 to 1.8 s slower than this game's cars of the same tier, so they would lose every race. They keep their character (torque curve, gears, weight, drag, redline, shift window); torque and grip are re-rated for this strip.

The Monarch is the strong pick of its tier. At equal upgrades a good player wins 47% to 100% of races in it, against about 57% in the Ironclad. The career checks still pass, and weaker settings near it failed them. The other three Apex cars stay much closer to their tier's original.

Not measured: anything inside the Unity editor. That needs Task 6.

## Decisions

1. **Settled by the owner:** the display names are "Kurogane KX" (was Kurogane RZ-34) and "Nordic 680" (was Valkyrie 680), because the old ones match a Nissan chassis code and an Aston Martin model. Their IDs are `kurogane_kx` and `nordic_680`.
2. **Proposed:** Aether V12 is the trophy car. It unlocks after the last boss, Queen Aurelia, so it can't make the career too easy.
3. **To check before store products are created:** "Monarch RS-8" is close to Audi's RS model names. IDs become permanent store product IDs in the release step.

## Global Constraints

- Code in `Assets/Scripts/Career/` must not use `UnityEngine` and must stay C# 9 (no `record`, no `init`).
- Never reorder or insert rivals: saves store progress as a position in the list (`LadderIndex`).
- Keep exactly five upgrade tracks. `ProfileCodec` rejects a whole save whose level list is not five long.
- Existing car IDs, rival IDs and product IDs do not change. Street Coupe stays `Cars[0]`.
- Balance rules: at most 5 races per normal rival; 8 per boss and per first rival of a new tier.
- No third-party car art without a row in `Assets/ThirdParty/LICENSES.md`.

## Review Focus

- A car behaves in the simulator but not in the game, because `CarPhysics.SyncSettings` overwrites settings every frame (Task 2).
- An existing save loads with its cash, cars and progress intact (Task 3).
- Buying an upgrade for the tier 4 Aether reads past the end of `Tuning.TierScale` (Task 3).
- The shop runs off the bottom of the screen: 8 rows fit, nine cars would make up to 12 (Task 5).
- The garage only ever offers the first unowned car, so skipping one blocks all the others (Task 5).

---

### Task 1: Per-car drivetrain data

**Files:** Create `Assets/Scripts/Career/DrivetrainSpec.cs`; modify `Assets/Scripts/DragDrivetrain.cs`; test `Tests/CareerTests/DrivetrainSpecTests.cs`.

**Produces:**
- `sealed class DrivetrainSpec` with fields `Mass, WheelRadius, RpmPerMps, DragCoefficient, RollingResistance, IdleRPM, MaxRPM, PeakTorqueRPM, PerfectShiftRPM, PerfectShiftMaxRPM, AutoShiftRPM` (float) and `GearRatios` (float[])
- `static readonly DrivetrainSpec Standard`; `void ApplyTo(DragDrivetrain d)`
- `static DrivetrainSpec RoadCar(float massKg, float cd, float areaM2, float wheelRadius, float idle, float redline, float peakTorqueRpm, float shiftMin, float shiftMax, float finalDrive, params float[] ratios)`
- On `DragDrivetrain`: `float rollingResistance = 0f`, `float peakTorqueRPM = 0f`, `float perfectShiftMaxFraction = 1f`, `float TorqueAt(float rpm)`

- [ ] **Step 1: Write failing tests**
  - `StandardMatchesDrivetrainDefaults`: apply `Standard` to a new `DragDrivetrain`; every field equals an untouched one (within 0.0001).
  - `StandardTorqueIsUnchanged`: `TorqueAt(rpm) == TorqueCurve(rpm / maxRPM)` for 1,000 to 8,000 in steps of 500.
  - `RoadCarConvertsGearing`: Vortex values give `RpmPerMps` 118.8 ± 0.1 and `DragCoefficient` 0.408 ± 0.001.
  - `RoadCarTorquePeaksWhereTheCarDoes`: Vortex `TorqueAt(5400)` is 1, `TorqueAt(950)` is 0.62, `TorqueAt(7600)` is 0.84 (± 0.001).
  - `ShiftAboveTheWindowIsGood`: Vortex `Grade(7000, 0)` is `Perfect`, `Grade(7400, 0)` is `Good`; a standard car's `Grade(7900, 0)` stays `Perfect`.
- [ ] **Step 2:** Run `.claude/skills/run-dragracinggame/driver.sh test`. Expect a compile failure: `DrivetrainSpec` not found.
- [ ] **Step 3: Implement.**
  - `RoadCar`: `RpmPerMps = 60 / (2π × wheelRadius) × finalDrive`; `DragCoefficient = 0.5 × 1.225 × cd × area`; `RollingResistance = 0.015`; `AutoShiftRPM` is the middle of the shift window.
  - `Standard`: peak 0 (use the shared curve), perfect 7,360 to 8,000, auto 6,900.
  - `TorqueAt`: when `peakTorqueRPM` is 0, today's `TorqueCurve`. Otherwise Apex's curve: 0.62 at or below idle; `0.62 + 0.38 × sin(π/2 × t)` from idle to peak; `1 − 0.16 × t²` from peak to redline.
  - `Step` and `IdealLaunchRPM` call `TorqueAt`. `Step` also subtracts `rollingResistance × mass × 9.81` while moving faster than 0.05 m/s.
  - `ApplyTo` sets `goodShiftFraction` to the perfect fraction minus 0.12 (0.80 for `Standard`, as now).
- [ ] **Step 4:** Run `driver.sh test` and `driver.sh sim selftest`. Expect all tests to pass and `SELFTEST OK`.
- [ ] **Step 5:** Commit: `Give each car its own drivetrain data`.

### Task 2: Carry the data from catalog to the car on the strip

**Files:** Modify `Career/CarSpec.cs`, `Career/CarStats.cs`, `Career/Tuning.cs`, `CarPhysics.cs`, `GameManager.cs` (all in `Assets/Scripts/`) and `.claude/skills/run-dragracinggame/sim/Ladder.cs`; test `Tests/CareerTests/TuningTests.cs`.

**Consumes:** `DrivetrainSpec` from Task 1.
**Produces:** `CarSpec.Drivetrain` (a final optional constructor argument; null means `Standard`), `CarStats.Drivetrain`, `CarPhysics.PerfectShiftMaxRPM`.

- [ ] **Step 1: Write failing tests:** `ComputeCarriesTheDrivetrain` and `ApplyToSetsGearsMassAndRedline` (a `RoadCar` spec's ratios, mass and redline reach `DragDrivetrain`). `default(CarStats).ApplyTo` must fall back to `Standard`.
- [ ] **Step 2:** Run `driver.sh test`. Expect failure.
- [ ] **Step 3: Implement.** `CarStats.ApplyTo` calls `Drivetrain.ApplyTo(d)` first, then its own fields. `CarPhysics` stores the spec in `ApplyStats`, copies `MaxRPM` to its public `maxRPM`, and `SyncSettings` calls the same `DrivetrainSpec.ApplyTo` before the live fields (torque, top speed, grip, weather, launch). Remove its separate copies of gears, mass, drag and auto-shift RPM, so game and simulator share one path.
- [ ] **Step 4:** In `Ladder.cs`, replace the fixed `8000f` and `7500f` with the car's `MaxRPM` and `MaxRPM - 500`. In `GameManager.UpdateRpmColor`, show green only between `PerfectShiftRPM` and `PerfectShiftMaxRPM`.
- [ ] **Step 5:** Run `driver.sh check`, `test` and `sim selftest`. Expect `CHECK OK`, all pass, `SELFTEST OK`.
- [ ] **Step 6:** Commit: `Drive each car on its own drivetrain`.

### Task 3: Add the five cars

**Files:** Modify `Career/CatalogDefault.cs`, `Career/Tuning.cs`; test `CatalogTests.cs`, `ProductsTests.cs`, `ProfileSlotsTests.cs`.

Append these after the four existing cars, in this order:

| ID | Name | Tier | Price | Torque | Top speed (m/s) | Grip |
|---|---|---|---|---|---|---|
| `vortex_gt4` | Vortex GT-4 | 0 | 1,500 | 1860 | 86 | 1.98 |
| `kurogane_kx` | Kurogane KX | 1 | 6,000 | 2100 | 96 | 1.88 |
| `monarch_rs8` | Monarch RS-8 | 2 | 20,000 | 2540 | 123 | 2.87 |
| `nordic_680` | Nordic 680 | 3 | 55,000 | 2640 | 131 | 2.56 |
| `aether_v12` | Aether V12 | 4 | 120,000 | 2770 | 142 | 2.75 |

`RoadCar` arguments come from the matching `CAR_ROSTER` entry in `drag-engine.mjs`: `baseMassKg, dragCoeff, frontalAreaM2, wheelRadiusM, idleRpm, redlineRpm, peakTorqueRpm, shiftBand[0], shiftBand[1], defaultTuning.finalDrive, gearRatios`. Do not use its torque or grip.

- [ ] **Step 1: Write failing tests**
  - Replace `FourCarsTenRivalsEach` with `NineCarsFortyRivals`.
  - Replace `CarPricesRiseWithTier` with: the first four cars are the originals in order, and every tier 1+ car costs more than every car of a lower tier.
  - `AetherUnlocksAfterTheLastBoss`: locked at `LadderIndex` 39, unlocked at 40.
  - `EveryCarHasUpgradeCosts`: `Tuning.UpgradeCost(car.Tier, 1..5)` works for all nine cars; tier 4 level 1 costs 9,000.
  - `SaveFromBeforeTheApexCarsLoads`: a version 1 save with two original cars keeps its cash, cars, levels and `LadderIndex`.
  - `EveryProductIdIsListed`: add `car_kurogane_kx`, `car_monarch_rs8`, `car_nordic_680`, `car_aether_v12`.
- [ ] **Step 2:** Run `driver.sh test`. Expect failure.
- [ ] **Step 3: Implement:** the five cars, added to `cars` after the existing loop in `BuildDefault`, and `TierScale = { 1, 3, 8, 18, 30 }`. Do not add them to `CarIds`: the rival loop runs once per entry in `CarIds`, so extra entries would build too many rivals and read past the end of `RivalSkill`. The starter pack must still give Kestrel R; it does while the originals come first.
- [ ] **Step 4:** Run `driver.sh test` and `sim selftest`. Expect all pass and `SELFTEST OK`.
- [ ] **Step 5:** Commit: `Add the five Apex Shift cars`.

### Task 4: Put three Apex bosses on the ladder

**Files:** Modify `Career/CatalogDefault.cs`, `sim/Ladder.cs`, `sim/Program.cs`; test `CatalogTests.cs`.

Same positions, rival IDs, levels, reactions and rewards. Only name, car and skill change:

| Position | Now | Becomes | Car | Skill |
|---|---|---|---|---|
| 4 | Tango | Viper Jax | `vortex_gt4` (stock, no upgrades) | 0.43 |
| 24 | Marlow | Rook Sterling | `monarch_rs8` | 0.42 |
| 34 | Mirage | Astrid Vance | `nordic_680` | 0.42 |

Rename rival 2 "Rook" to "Rune" and rival 38 "Sterling" to "Argent", so neither clashes with Rook Sterling. The fourth Apex boss, Darius, waits for the half-mile plan.

- [ ] **Step 1: Write failing tests:** `CrewBossesDriveApexCars` (the table above) and `RivalIdsKeepTheirPositions` (`Rivals[i].Id == "rival_" + i`).
- [ ] **Step 2:** Run `driver.sh test`. Expect failure.
- [ ] **Step 3: Implement** as overrides at positions 4, 24 and 34 inside the rival loop, and make `selftest` run `Ladder.Check` twice: once with the catalog as it is, once with a copy whose Apex cars come before the original of the same tier (Street Coupe stays first), so the simulated player buys those.
- [ ] **Step 4:** Run `driver.sh sim selftest` and `sim ladder`. Expect `SELFTEST OK` for both careers. If a check fails, adjust only that car's torque (steps of 20) or grip (steps of 0.03), or that rival's skill (steps of 0.01).
- [ ] **Step 5:** Commit: `Race Viper Jax, Rook Sterling and Astrid Vance`.

### Task 5: Choose between cars in the garage and shop

**Files:** Modify `Career/CareerSession.cs`, `Career/Products.cs`, `GarageScreen.cs`; test `CareerSessionTests.cs`, `ProductsTests.cs`.

**Produces:** `List<CarSpec> CareerSession.CarsForSale()`: unowned cars by tier, then catalog order. `const int Products.MaxCarOffers = 3`.

- [ ] **Step 1: Write failing tests:** `CarsForSaleSkipsOwnedCars`; `SkippingACarStillOffersTheNext`; `ShopNeverShowsMoreThanThreeCars` (everything unlocked, one car owned, at most 8 rows in total); `ShopOffersTheHighestUnlockedCarsFirst`.
- [ ] **Step 2:** Run `driver.sh test`. Expect failure.
- [ ] **Step 3: Implement.** `Offered` lists the three highest-tier unlocked, unowned cars. In `GarageScreen`, replace `NextCarToBuy()` with an index into `CarsForSale()`, and add a "▶" button (80 × 80 at x 90, y 170) that cycles it; move the shop text to x 380, width 480. Wrap the index after a purchase.
- [ ] **Step 4:** Run `driver.sh check` and `test`. Expect `CHECK OK` and all pass.
- [ ] **Step 5:** Commit: `Browse every car for sale`.

### Task 6: Check it in Unity

**Files:** Modify `docs/store-listing.md` (four new product IDs, car count) and `Assets/ThirdParty/LICENSES.md` (five new car IDs).

- [ ] **Step 1:** In Unity, run **Tools > Build Complete Drag Racing Game**, then Play.
- [ ] **Step 2:** Race one original car and one Apex car, in automatic and manual. The Vortex's rev bar turns green from about 6,650 rpm and stops at 7,250; Monarch, Nordic and Aether have seven gears.
- [ ] **Step 3:** Load a career saved before this work: cash, cars and next rival are unchanged.
- [ ] **Step 4:** On a phone, every shop row is on screen and the "▶" button works.
- [ ] **Step 5:** Commit: `Document the new cars`.

The Street Coupe has a model (the rally hatchback) and the Vortex borrows it. The other seven cars use the built-in block shapes until models exist.

## Later plans, in order

1. **Tuning bench:** tyre pressure, final drive and nitrous sliders, a dyno screen, and the body and intake upgrades. Needs a save-format change.
2. **Half mile and fifth tier:** a longer strip, ten new rivals ending with Darius, half-mile versions of the crew bosses.
3. **Car models and look:** nine original models and the night strip from the landing page.
4. **Release:** create the products in the store, update the listing and landing page. The page's power figures and two car names must match the merged game.
