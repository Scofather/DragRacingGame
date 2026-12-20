# Drag Racer Progression Core Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the single-race prototype into a phone-playable game with a rival ladder, cash, per-car upgrades that change the real physics, a car shop, local saves and an automated balance check, ready for ads and purchases to plug into.

**Architecture:** All rules (cars, upgrades, rivals, payouts, profile, save format) are plain C# with no `UnityEngine` dependency in `Assets/Scripts/Progression/`, unit-tested with xUnit via `dotnet test` and exercised by the existing headless race sim against the real `DragDrivetrain`. Thin MonoBehaviours connect them to the existing `GameManager`, `CarPhysics` and `AIOpponent`, and the garage UI is built in code like today's menus.

**Tech Stack:** Unity 6000.6.2f1, C#; .NET 8 SDK + xUnit for tests; `.claude/skills/run-dragracinggame/driver.sh` (`check`, `sim`, new `test`).

**Spec:** `docs/superpowers/specs/2026-12-19-mobile-monetization-design.md`

**Scope:** The spec is four subsystems. This plan is the first (progression core). Monetization, art/polish and launch each get their own plan afterwards (outline at the end). This plan ships working, testable software on its own: a complete free-to-play game loop with no ads.

## Global Constraints

- Unity 6000.6.2f1. Existing physics (`DragDrivetrain`, `CarPhysics`), AI (`AIOpponent`), shift grading and code-built scene (`MasterAutomator`) stay.
- Everything in `Assets/Scripts/Progression/` compiles without `UnityEngine` (it is compiled by plain `dotnet`).
- No random purchases: everything sold is shown up front.
- Paying only **skips races**, it never unlocks anything a free player can't.
- A loss pays ~40% of a win (no dead ends); small bonus per Perfect shift.
- Rival and car names are original: no real brands or trademarks.
- About 10 rivals per car tier with a boss at the end of each tier; 3–4 cars; 5 upgrade slots (engine, turbo, tyres, gearbox, nitro) × 5 levels per car.
- Saves are versioned so updates don't wipe progress.
- Landscape only; publishing stays manual (nothing in this plan submits anything).
- New `.cs` files under `Assets/` get their `.meta` files when the owner next opens the project in Unity; commit those then.

## Review Focus

1. **Red-light farming:** a false start ends the race instantly; if it paid the 40% loss payout, jumping the light every race would earn cash ~10× faster than racing. Expect: a foul pays nothing. (Test in Task 2.)
2. **Corrupt, truncated or older save:** the app is killed mid-write, or an update changes the format. Expect: progress is never silently reset; an unreadable save falls back to the last good copy, and an older version is migrated. (Tests in Task 4.)
3. **Buying with too little cash, or double-tapping Buy:** expect cash never goes negative and one tap buys one level; a level-5 slot can't be bought. (Tests in Task 3.)
4. **End of the ladder:** the last boss is beaten or every upgrade is maxed. Expect: no crash; the garage shows that the ladder is complete and re-racing any rival still pays. (Tests in Task 3, UI in Task 7.)
5. **Rain and snow:** weather cuts grip for both cars. Expect: every rival stays beatable in every weather, not just sunny. (Sim check in Task 5.)

---

### Task 1: Car stats, catalog and upgrades (+ test harness)

**Files:**
- Create: `Assets/Scripts/Progression/CarStats.cs`
- Create: `Assets/Scripts/Progression/CarCatalog.cs`
- Create: `Assets/Scripts/Progression/Upgrades.cs`
- Create: `Tests/Progression.Tests/Progression.Tests.csproj` (net8.0, xUnit; `<Compile Include>` of `../../Assets/Scripts/Progression/*.cs` and `../../Assets/Scripts/DragDrivetrain.cs`). `Tests/` sits outside `Assets/`, so Unity ignores it.
- Modify: `.claude/skills/run-dragracinggame/driver.sh` (add `test` subcommand: copies nothing, runs `dotnet test Tests/Progression.Tests -nologo`, prints `TEST OK`/`TEST FAILED`, exit code follows)
- Test: `Tests/Progression.Tests/UpgradeTests.cs`

**Interfaces:**
- Produces:
  - `public struct CarStats { float maxTorque, maxVelocity, tyreGrip, mass, manualShiftTime, autoShiftTime, nitroMultiplier, nitroCapacity; void ApplyTo(DragDrivetrain d); }`
  - `public sealed class CarSpec { string Id; string Name; int Tier; int Price; CarStats BaseStats; }`
  - `public static class CarCatalog { IReadOnlyList<CarSpec> All; CarSpec Get(string id); CarSpec StarterCar; }`
  - `public enum UpgradeSlot { Engine, Turbo, Tyres, Gearbox, Nitro }`
  - `public sealed class UpgradeLevels { const int Max = 5; int Get(UpgradeSlot s); void Set(UpgradeSlot s, int level); int Total; UpgradeLevels Clone(); }` (levels clamp to 0..5)
  - `public static class Upgrades { int Cost(CarSpec car, UpgradeSlot slot, int toLevel); CarStats Apply(CarSpec car, UpgradeLevels levels); }`

Starting values (Task 5 retunes them until the balance sim passes):

| Car (original names) | Id | Tier | Price | maxTorque | tyreGrip | maxVelocity | mass |
|---|---|---|---|---|---|---|---|
| Street Coupe | `coupe` | 1 | 0 | 1500 | 1.5 | 80 | 1400 |
| Muscle GT | `muscle` | 2 | 20000 | 2000 | 1.8 | 95 | 1600 |
| Tuner R | `tuner` | 3 | 65000 | 2400 | 2.1 | 105 | 1300 |
| Hyper V | `hyper` | 4 | 160000 | 3200 | 2.4 | 120 | 1450 |

All cars: `manualShiftTime 0.2`, `autoShiftTime 0.35`, `nitroMultiplier 1.6`, `nitroCapacity 100` (today's `CarPhysics`/`NitroBoost` defaults).

Per upgrade level: Engine `maxTorque +6%`; Turbo `maxTorque +3%` and `maxVelocity +4%`; Tyres `tyreGrip +6%`; Gearbox both shift times `−10%`; Nitro `nitroMultiplier +0.06`, `nitroCapacity +10`. Effects compound per level (`base × (1 + p)^level`) except Nitro (additive).

Cost to reach level `L` (1..5) = `TierBase[tier] × {1, 1.8, 3, 4.5, 6.5}[L−1]`, `TierBase = {1: 400, 2: 1500, 3: 4000, 4: 9000}`, rounded to the nearest 10.

- [ ] **Step 1: Write the failing tests** in `UpgradeTests.cs`:

```csharp
[Fact] public void NoUpgrades_ReturnsBaseStats() =>
    Assert.Equal(CarCatalog.Get("coupe").BaseStats.maxTorque,
                 Upgrades.Apply(CarCatalog.Get("coupe"), new UpgradeLevels()).maxTorque);
[Fact] public void EngineLevel2_CompoundsSixPercent() {
    var l = new UpgradeLevels(); l.Set(UpgradeSlot.Engine, 2);
    Assert.Equal(1500f * 1.06f * 1.06f, Upgrades.Apply(CarCatalog.Get("coupe"), l).maxTorque, 2); }
[Fact] public void GearboxLevel5_CutsShiftTime() {
    var l = new UpgradeLevels(); l.Set(UpgradeSlot.Gearbox, 5);
    Assert.Equal(0.2f * MathF.Pow(0.9f, 5), Upgrades.Apply(CarCatalog.Get("coupe"), l).manualShiftTime, 4); }
[Fact] public void LevelsClampToFive() {
    var l = new UpgradeLevels(); l.Set(UpgradeSlot.Tyres, 9); Assert.Equal(5, l.Get(UpgradeSlot.Tyres)); }
[Fact] public void CostRisesPerLevel_AndTier() {
    Assert.Equal(400, Upgrades.Cost(CarCatalog.Get("coupe"), UpgradeSlot.Engine, 1));
    Assert.Equal(2600, Upgrades.Cost(CarCatalog.Get("coupe"), UpgradeSlot.Engine, 5));
    Assert.True(Upgrades.Cost(CarCatalog.Get("muscle"), UpgradeSlot.Engine, 1) > 400); }
[Fact] public void UpgradedCarIsFasterInRealPhysics() // quarter-mile ET via DragDrivetrain, helper in test file
    => Assert.True(QuarterMileEt(Maxed("coupe")) < QuarterMileEt(Stock("coupe")));
[Fact] public void CatalogHasOneStarterAtPriceZero_AndTiersOneToFour() { ... }
```

- [ ] **Step 2: Run** `.claude/skills/run-dragracinggame/driver.sh test` — Expected: build fails (types missing), `TEST FAILED`.
- [ ] **Step 3: Implement** the types above with the starting tables. `CarStats.ApplyTo` copies the physics fields onto a `DragDrivetrain` (nitro fields are not physics; they're read by `NitroBoost` in Task 6).
- [ ] **Step 4: Run** `driver.sh test` → `TEST OK`; `driver.sh check` → `CHECK OK`.
- [ ] **Step 5: Commit** `Add car catalog and upgrades with a dotnet test harness`.

---

### Task 2: Rival ladder and payouts

**Files:**
- Create: `Assets/Scripts/Progression/RivalLadder.cs`
- Create: `Assets/Scripts/Progression/Economy.cs`
- Test: `Tests/Progression.Tests/LadderTests.cs`, `Tests/Progression.Tests/EconomyTests.cs`

**Interfaces:**
- Consumes: `CarCatalog`, `UpgradeLevels` (Task 1).
- Produces:
  - `public sealed class RivalSpec { int Index; /* 0..39 global */ int Tier; int Rung; /* 0..9 in tier */ bool IsBoss; string Name; string CarId; UpgradeLevels Levels; float Bias; float Reaction; float Skill; }`
  - `public static class RivalLadder { const int RungsPerTier = 10; IReadOnlyList<RivalSpec> All; RivalSpec Get(int index); int Count; }`
  - `public enum RaceOutcome { Win, Loss, Foul }`
  - `public static class Economy { int WinPayout(RivalSpec r); int Payout(RivalSpec r, RaceOutcome o, int perfectShifts); }`

Starting rules (Task 5 retunes): rival on tier `t` drives tier `t`'s car; `Rung 9` is the boss. Upgrade levels: `2 × Rung` levels spread round-robin over the 5 slots (Engine first), boss `+2`. `Bias = 0.92 + 0.01 × Rung`, `Reaction = lerp(0.50, 0.22, Rung/9)`, `Skill = lerp(0.30, 0.90, Rung/9)`. 40 original rival names in a fixed array.

Payouts: `WinPayout = TierWin[t] × (1 + 0.12 × Rung)`, `TierWin = {1: 600, 2: 1800, 3: 4500, 4: 10000}`, boss `× 2.5`, rounded to 10. Loss = 40% of `WinPayout`. Each Perfect shift adds 5% of `WinPayout`, at most 4. **Foul pays 0** (Review Focus 1).

- [ ] **Step 1: Write the failing tests:**

```csharp
[Fact] public void LadderHasFortyRivals_TenPerTier_BossLast() {
    Assert.Equal(40, RivalLadder.Count);
    Assert.True(RivalLadder.Get(9).IsBoss); Assert.False(RivalLadder.Get(8).IsBoss);
    Assert.Equal(2, RivalLadder.Get(10).Tier); }
[Fact] public void RivalsGetTougherWithinATier() {  // bias, levels, skill non-decreasing, reaction non-increasing per rung
    ... }
[Fact] public void RivalNamesAreUnique() => Assert.Equal(40, RivalLadder.All.Select(r => r.Name).Distinct().Count());
[Fact] public void LossPaysFortyPercentOfWin() {
    var r = RivalLadder.Get(3);
    Assert.Equal((int)MathF.Round(Economy.WinPayout(r) * 0.4f), Economy.Payout(r, RaceOutcome.Loss, 0)); }
[Fact] public void FoulPaysNothing() => Assert.Equal(0, Economy.Payout(RivalLadder.Get(0), RaceOutcome.Foul, 4));
[Fact] public void PerfectShiftBonusCapsAtFour() =>
    Assert.Equal(Economy.Payout(RivalLadder.Get(0), RaceOutcome.Win, 4), Economy.Payout(RivalLadder.Get(0), RaceOutcome.Win, 9));
[Fact] public void BossPaysMoreThanRungBefore() => Assert.True(Economy.WinPayout(RivalLadder.Get(9)) > Economy.WinPayout(RivalLadder.Get(8)));
```

- [ ] **Step 2: Run** `driver.sh test` → fails on missing types.
- [ ] **Step 3: Implement** `RivalLadder` (built once, static) and `Economy` with the rules above.
- [ ] **Step 4: Run** `driver.sh test` → `TEST OK`.
- [ ] **Step 5: Commit** `Add rival ladder and race payouts`.

---

### Task 3: Player profile and purchase rules

**Files:**
- Create: `Assets/Scripts/Progression/PlayerProfile.cs`
- Test: `Tests/Progression.Tests/ProfileTests.cs`

**Interfaces:**
- Consumes: Tasks 1–2.
- Produces:
  - `public sealed class PlayerProfile`
    - `int Cash { get; }` · `string SelectedCarId { get; }` · `IReadOnlyCollection<string> OwnedCars` · `int HighestBeatenRival { get; }` (−1 = none)
    - `bool AdsRemoved` (set by monetization plan; stored now so saves don't need a migration later)
    - `UpgradeLevels LevelsFor(string carId)`
    - `RivalSpec NextRival` — first unbeaten rival, or `null` when the ladder is complete
    - `bool LadderComplete`
    - `bool IsCarUnlocked(string carId)` — tier 1 always; tier `t` once the tier `t−1` boss is beaten
    - `bool CanRace(RivalSpec r)` — any beaten rival, or `NextRival`, and only with a car of that rival's tier or higher
    - `bool TryBuyUpgrade(UpgradeSlot slot)` — next level for the selected car; false if maxed or too little cash
    - `bool TryBuyCar(string carId)` — false if owned, locked or too little cash; selects it on success
    - `bool TrySelectCar(string carId)` — owned only
    - `int RecordRace(RivalSpec r, RaceOutcome o, int perfectShifts)` — adds payout, marks beaten on Win, returns cash earned
    - `void GrantCash(int amount)` (for purchases/rewarded ads later; amount > 0)
    - `static PlayerProfile NewGame()` — 0 cash, owns `coupe`, selected `coupe`

- [ ] **Step 1: Write the failing tests:**

```csharp
[Fact] public void NewGame_OwnsStarter_ZeroCash_NextRivalIsFirst() { ... Assert.Equal(0, p.NextRival.Index); }
[Fact] public void BuyUpgrade_DeductsCost_RaisesLevel() { var p = WithCash(1000); Assert.True(p.TryBuyUpgrade(UpgradeSlot.Engine));
    Assert.Equal(600, p.Cash); Assert.Equal(1, p.LevelsFor("coupe").Get(UpgradeSlot.Engine)); }
[Fact] public void BuyUpgrade_TooLittleCash_ChangesNothing() { var p = WithCash(100); Assert.False(p.TryBuyUpgrade(UpgradeSlot.Engine)); Assert.Equal(100, p.Cash); }
[Fact] public void BuyUpgrade_AtLevelFive_Refused() { ... }
[Fact] public void TwoBuyCalls_BuyTwoLevels_NeverNegativeCash() { var p = WithCash(1100); p.TryBuyUpgrade(UpgradeSlot.Engine); Assert.False(p.TryBuyUpgrade(UpgradeSlot.Engine)); Assert.Equal(700, p.Cash); }
[Fact] public void UpgradesArePerCar() { ... }
[Fact] public void CarLockedUntilPreviousBossBeaten() { var p = WithCash(1_000_000); Assert.False(p.TryBuyCar("muscle"));
    BeatUpTo(p, 9); Assert.True(p.TryBuyCar("muscle")); Assert.Equal("muscle", p.SelectedCarId); }
[Fact] public void Win_MarksBeaten_AdvancesNextRival() { ... }
[Fact] public void Loss_PaysButDoesNotAdvance() { ... }
[Fact] public void CannotRaceAheadOfLadder() => Assert.False(PlayerProfile.NewGame().CanRace(RivalLadder.Get(1)));
[Fact] public void BeatingLastBoss_CompletesLadder_ReRacingStillPays() { var p = PlayerProfile.NewGame(); BeatUpTo(p, 39);
    Assert.True(p.LadderComplete); Assert.Null(p.NextRival); Assert.True(p.RecordRace(RivalLadder.Get(39), RaceOutcome.Win, 0) > 0); }
[Fact] public void EveryCarCanBeBoughtWithCash() => Assert.All(CarCatalog.All, c => Assert.True(c.Price >= 0)); // nothing purchase-only
```

`BeatUpTo` must record wins **in ladder order** through `RecordRace` (and buy the tier car when a new tier starts, granting cash as needed) — no back door setters.

- [ ] **Step 2: Run** `driver.sh test` → fails.
- [ ] **Step 3: Implement** `PlayerProfile` (state private; mutate only through the methods above; plus an internal constructor/fields used by `ProfileCodec` in Task 4).
- [ ] **Step 4: Run** `driver.sh test` → `TEST OK`.
- [ ] **Step 5: Commit** `Add player profile with upgrade, car and race rules`.

---

### Task 4: Versioned save format

**Files:**
- Create: `Assets/Scripts/Progression/ProfileCodec.cs`
- Create: `Assets/Scripts/Progression/ProfileStore.cs`
- Create: `Assets/Scripts/PlayerPrefsProfileStorage.cs` (Unity side, implements `IProfileStorage` with `PlayerPrefs` keys `Profile.Main` / `Profile.Backup`, calls `PlayerPrefs.Save()`)
- Test: `Tests/Progression.Tests/SaveTests.cs`

**Interfaces:**
- Consumes: `PlayerProfile` (Task 3).
- Produces:
  - `public static class ProfileCodec { const int Version = 1; string Encode(PlayerProfile p); bool TryDecode(string text, out PlayerProfile p); }`
    Format: one `key=value` per line, invariant culture, first line `v=1`, last line `sum=<FNV-1a 32-bit hex of all previous lines>`. Keys: `cash`, `car`, `owned` (comma list), `beaten`, `adsRemoved`, `lv.<carId>` (5 comma ints, slot order). Unknown keys are ignored (forward compatibility); a missing or wrong `sum`, unknown car ids or out-of-range numbers fail decoding.
  - `public interface IProfileStorage { string Read(string key); void Write(string key, string value); }`
  - `public sealed class ProfileStore { ProfileStore(IProfileStorage s); PlayerProfile Load(); void Save(PlayerProfile p); }`
    `Save` writes the new text to `Main`, then copies it to `Backup` only after re-reading `Main` decodes. `Load` tries `Main`, then `Backup`, then `PlayerProfile.NewGame()` only if both are empty (never when both exist but are unreadable: then it returns the decodable one or, if none, a new game **and** keeps the unreadable text under `Profile.Corrupt` for support).
  - Migration hook: `TryDecode` switches on `v`; versions `< Version` run `Migrate(int from, Dictionary<string,string>)`. v1 has none yet; the test pins the hook.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Fact] public void RoundTrip_KeepsEverything() { ... cash, owned, selected, beaten, levels per car, adsRemoved ... }
[Fact] public void TamperedText_FailsChecksum() => Assert.False(ProfileCodec.TryDecode(Encode().Replace("cash=500", "cash=999999"), out _));
[Fact] public void TruncatedMain_LoadsBackup() { var mem = new MemoryStorage(); var s = new ProfileStore(mem); s.Save(P(cash: 500));
    mem.Write("Profile.Main", mem.Read("Profile.Main")[..10]); Assert.Equal(500, s.Load().Cash); }
[Fact] public void BothUnreadable_KeepsCorruptCopy() { ... Assert.NotNull(mem.Read("Profile.Corrupt")); }
[Fact] public void UnknownKey_Ignored() { ... }
[Fact] public void NumbersUseInvariantCulture() { CultureInfo.CurrentCulture = new CultureInfo("de-DE"); /* round trip still equal */ }
[Fact] public void EmptyStorage_StartsNewGame() => Assert.Equal(0, new ProfileStore(new MemoryStorage()).Load().Cash);
```

- [ ] **Step 2: Run** `driver.sh test` → fails.
- [ ] **Step 3: Implement** codec, store and the `PlayerPrefs` adapter.
- [ ] **Step 4: Run** `driver.sh test` → `TEST OK`; `driver.sh check` → `CHECK OK`.
- [ ] **Step 5: Commit** `Add versioned, checksummed profile saves with a backup copy`.

---

### Task 5: Balance simulation ("challenging but beatable")

**Files:**
- Modify: `.claude/skills/run-dragracinggame/sim/sim.csproj` (also compile `Assets/Scripts/Progression/*.cs`)
- Modify: `.claude/skills/run-dragracinggame/sim/Program.cs` (refactor `Race(...)` to take a prepared `DragDrivetrain`; add `ladder` and extend `selftest`)
- Modify (tuning only): starting tables in `CarCatalog.cs`, `Upgrades.cs`, `RivalLadder.cs`, `Economy.cs`
- Modify: `.claude/skills/run-dragracinggame/SKILL.md` (document `sim ladder`, `test`)

**Interfaces:**
- Consumes: `CarStats.ApplyTo`, `Upgrades.Apply`, `RivalLadder`, `Economy`, `PlayerProfile` (Tasks 1–3).
- Produces: `driver.sh sim ladder [--weather sunny|rain|snow] [--verbose]` and `driver.sh sim selftest` exiting 1 on any rule break.

Drivers (all seeded, 200 races per matchup; win rate = share of races the player's total time beats the rival's):
- **Good driver:** reaction `0.25 ± 0.05`, manual, upshift at `0.86 × maxRPM` (Good grade), launch `IdealLaunchRPM() + 300`, lift `0.8` while spinning.
- **Near-perfect driver:** reaction `0.18 ± 0.03`, upshift at `0.93 × maxRPM` (Perfect), launch at ideal, lift `0.6`.
- **Rival:** mirrors `AIOpponent.Configure/Stage` (bias ± `randomVariance 0.05` on torque and top speed, reaction ± 0.08, shift and launch-miss formulas, spin throttle), with its car's `Upgrades.Apply` stats.
- Nitro is not simulated for either car (rivals have none; leaving it out makes the player's check conservative).

**Free-player bot** (the grind check): starts from `PlayerProfile.NewGame()`; repeatedly races `NextRival` and records `RecordRace` with the **expected** payout (`p × win + (1−p) × loss`, perfect shifts = 0) — implement as `GrantCash` of the expected value plus a `Win` record once `p ≥ 0.5`; between races buys the upgrade with the best win-rate gain per dollar against `NextRival`; after a boss, buys the next car as soon as affordable. Counts races per rival.

Rules checked by `selftest` (from the spec; failing any prints the rival and numbers):
1. Every rival: good driver reaches `p ≥ 0.5` with free-earned cash (bot finishes the ladder).
2. Races spent on a normal rival `≤ 5`; on a boss `≤ 8`; to afford the next car after its boss `≤ 8` (Claude's call; the spec doesn't set this one).
3. Normal rivals: good driver in the rival's car **at the rival's upgrade levels** wins `50–65%`; one extra level in any one slot raises it to `≥ 65%` for at least one slot.
4. Bosses: good driver at equal levels `< 50%`; near-perfect driver at equal levels `≥ 50%`; good driver with one extra level in the best slot `≥ 50%`.
5. Rule 1 also holds for `--weather rain` and `--weather snow` (Review Focus 5).

- [ ] **Step 1: Write the rule checks** in `selftest` against the starting tables.
- [ ] **Step 2: Run** `driver.sh sim selftest` — Expected: `SELFTEST FAILED (n)` with a list of broken rules (starting values are untuned).
- [ ] **Step 3: Retune** the tables in Tasks 1–2 (prices, payouts, rival bias/reaction/skill/levels). Don't change rules or drivers to make it pass. Keep the Task 1–3 tests passing; update a pinned number in those tests only when it's a table value that was retuned on purpose.
- [ ] **Step 4: Run** `driver.sh sim selftest` → `SELFTEST OK`; `driver.sh test` → `TEST OK`. Paste `driver.sh sim ladder` (sunny) output, races per rival, into the commit message.
- [ ] **Step 5: Commit** `Add ladder balance simulation and tune the economy to pass it`.

---

### Task 6: Touch shifting and upgrade-aware nitro

**Files:**
- Modify: `Assets/Scripts/GameManager.cs` (`EnsureHudControls`: add tap buttons `ShiftUp` / `ShiftDown`, left side, shown only when `car.isManual`; at least 140×110 canvas units each, inside a 60-unit safe margin from screen edges)
- Modify: `Assets/Scripts/NitroBoost.cs` (add `public void Configure(float multiplier, float capacity)`, setting `boostMultiplier` and `startingNitro`)
- Modify: `Assets/Editor/MasterAutomator.cs` (landscape-only player settings: `PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation` with only the two landscape orientations allowed)

**Interfaces:**
- Consumes: `CarPhysics.ShiftUp()`, `CarPhysics.ShiftDown()` (existing).
- Produces: `NitroBoost.Configure(float multiplier, float capacity)` used by Task 7.

Tap buttons fire once per press (a `Button.onClick`, not the hold pattern of `MakeHoldButton`); a shift tap during the countdown is ignored like the keys are today.

- [ ] **Step 1:** Implement the buttons and `Configure`.
- [ ] **Step 2: Run** `driver.sh check` → `CHECK OK`.
- [ ] **Step 3: Owner playtest** (Unity, Device Simulator, a small phone and a notched phone, landscape): manual gearbox can be driven by touch only; Perfect/Good grading still flashes; buttons don't overlap NOS/Brake.
- [ ] **Step 4: Commit** `Add touch shift buttons and landscape-only orientation`.

---

### Task 7: Progression in the race, and the garage screen

**Files:**
- Create: `Assets/Scripts/ProgressionController.cs` (MonoBehaviour; owns the `PlayerProfile` and `ProfileStore`)
- Create: `Assets/Scripts/GarageScreen.cs` (code-built UI, same style and font as the existing menu panel)
- Modify: `Assets/Scripts/GameManager.cs` (menu → garage; difficulty tables replaced by the rival; finish → record result)
- Modify: `Assets/Editor/MasterAutomator.cs` (add the `ProgressionController` and `GarageScreen` to the built scene and wire references)
- Modify: `.claude/skills/run-dragracinggame/sim/Program.cs` `rivals` mode: keep working after the difficulty tables go (read rungs from `RivalLadder` instead of regex on `GameManager.cs`), or remove it and its SKILL.md section if `ladder` covers it.

**Interfaces:**
- Consumes: Tasks 1–4, `NitroBoost.Configure` (Task 6), `AIOpponent.Configure(float bias, float reaction, float driverSkill)`, `CarPhysics` fields.
- Produces (for the monetization plan):
  - `ProgressionController.Profile` (`PlayerProfile`), `ProgressionController.Save()`
  - `ProgressionController.SelectedRival` (`RivalSpec`)
  - `event Action<RaceResult> RaceRecorded` with `public readonly struct RaceResult { RivalSpec Rival; RaceOutcome Outcome; int CashEarned; int PerfectShifts; }`
  - `GarageScreen.Show()` / `Hide()` and `event Action RaceRequested`

Behaviour:
- **Before a race:** apply `Upgrades.Apply(selectedCar, levels)` to the player's `CarPhysics` fields (`maxTorque`, `maxVelocity`, `tyreGrip`, `mass`, `manualShiftTime`, `autoShiftTime`) and `NitroBoost.Configure`; apply the rival car's upgraded stats to the AI car's `CarPhysics` **before** calling `aiOpponent.Configure(rival.Bias, rival.Reaction, rival.Skill)` (Configure captures base torque/top speed on first call; make it re-capture each race, or the second race compounds the bias).
- **Weather, gearbox and launch RPM** stay player options in the garage; the **RIVAL difficulty** button goes (the ladder replaces it).
- **Finish:** `ShowFinish` decides Win/Loss as today; `Foul()` records `RaceOutcome.Foul`; count Perfect grades from `OnShifted`. Call `RecordRace`, `Save()`, raise `RaceRecorded`; the finish panel adds a line `+$1,240` (cash earned) and `RIVAL BEATEN` on a first win.
- **Garage screen** (sketch from the spec): cash; selected car name; five upgrade rows each with level bar, next cost and a Buy button (disabled and labelled `MAX` at 5, greyed when unaffordable); next rival name with the time they beat you by last race (or `—` if not raced yet; stored in the profile as `lastRivalTime.<index>`, add it to the Task 4 codec); RACE (races `NextRival`, or, after `LadderComplete`, a picker of beaten rivals with the text `LADDER COMPLETE`); a Cars list showing each car's price, locked state (`Beat <boss name>`), owned/selected state, and Buy/Select.
- One Buy tap = one `TryBuyUpgrade` call; the button is disabled until the screen refreshes (Review Focus 3).
- Best-time saving (`BestTimeKey`) stays as is.

- [ ] **Step 1:** Implement `ProgressionController` and its `GameManager` hooks.
- [ ] **Step 2:** Implement `GarageScreen` and the `MasterAutomator` wiring.
- [ ] **Step 3: Run** `driver.sh check` → `CHECK OK`; `driver.sh test` → `TEST OK`; `driver.sh sim selftest` → `SELFTEST OK`.
- [ ] **Step 4: Owner playtest** in Unity (Tools → Build Complete Drag Racing Game → Play): new game starts with the Street Coupe and $0; beat rival 1 → cash shown and saved; buy an upgrade → cash drops, car is quicker; quit and reopen → progress kept; jump the light → `$0` earned; a locked car shows which boss unlocks it.
- [ ] **Step 5: Commit** `Add the garage, rival ladder and saved progression to the game`.

---

## Next plans (outline only, written when this one is done)

1. **Monetization:** Unity LevelPlay (with AdMob in its mix) rewarded ads (double winnings, nitro refill, boss retry) and interstitials (results → garage only, not in the first session, at most one per few races, off with Remove Ads); Unity IAP (Remove Ads, 3 cash packs, Starter Pack after the first boss, direct car unlocks, Restore Purchases); ad consent prompt for EU/UK. Hooks: `RaceRecorded`, `PlayerProfile.GrantCash`, `AdsRemoved`.
2. **Art & polish:** Asset Store low-poly cars (licence recorded in the repo), strip, lights, camera shake, launch effects, app icon, store screenshots.
3. **Launch:** Google Play internal → closed → production track (owner submits), privacy policy, Data safety form, age rating, gameplay clips for Shorts/TikTok, retention and revenue tracking; App Store afterwards.
