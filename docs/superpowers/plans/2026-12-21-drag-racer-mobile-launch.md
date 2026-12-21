# Drag Racer Mobile Launch & Monetization Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the drag racer into a store-ready mobile game with a rival ladder, upgrades, cars, rewarded/interstitial ads and in-app purchases, balanced "challenging but beatable", ready for a Google Play submission the owner makes by hand.

**Architecture:** All rules (upgrades, cash, ladder, saves, ad pacing, purchase fulfilment) live in plain C# under `Assets/Scripts/Career/` with no `UnityEngine` dependency, so they are unit-tested with `dotnet test` and driven by the existing headless physics sim for balance checks. Thin MonoBehaviours connect those rules to the existing `CarPhysics`, `AIOpponent`, `NitroBoost` and `GameManager`, and build the garage UI in code the way today's menus are built. Ad and purchase SDKs sit behind interfaces, compiled only when their packages are installed.

**Tech Stack:** Unity 6000.6.2f1, C# 9, NUnit via `dotnet test` (net8.0), existing `driver.sh check` / `sim`, Unity LevelPlay (ads, with AdMob in mediation), Google UMP (consent), Unity IAP.

**Spec:** `docs/superpowers/specs/2026-12-19-mobile-monetization-design.md`

## Global Constraints

- Unity 6000.6.2f1. Existing physics (`DragDrivetrain`, `CarPhysics`), AI (`AIOpponent`), shift grading and code-built scene (`MasterAutomator`) stay.
- `Assets/Scripts/Career/**` must not reference `UnityEngine`; C# 9 only (no `record`, no `init` setters: Unity lacks `IsExternalInit`).
- Follow the repo's style: 4-space indent, one class per file, comments only where the why isn't obvious.
- Publishing stays manual: tasks prepare builds and listings; the owner submits.
- No loot boxes or random purchases; everything sold is shown up front.
- No ad during or straight before a race; no ad in the first session.
- Paying only skips races; it never unlocks anything a free player can't reach.
- Original car and rival names only: no real brands or trademarks.
- Asset Store art must have a licence that allows use in a sold app; licence noted in `Assets/ThirdParty/LICENSES.md`.
- Every task ends with `driver.sh check` → `CHECK OK`; tasks touching `Career/` also `driver.sh test` → all pass; tasks touching balance also `driver.sh sim selftest` → `SELFTEST OK`.

## Review Focus

1. **Corrupt or old save data** (truncated string, unknown version, missing keys): the player keeps their progress if a backup is readable, otherwise starts fresh; never a crash or negative cash. → Task 3.
2. **A purchase delivered twice or left pending** (store re-sends the callback, app killed mid-purchase): cash is granted exactly once per transaction; pending purchases are finished on next launch. → Task 9.
3. **No network / ad not loaded / rewarded ad closed early:** the game plays normally, the reward is given only on a completed view, buttons for unavailable ads are hidden. → Task 8.
4. **App backgrounded or quit mid-race, red-light foul:** a quit gives no reward and no penalty; a foul counts as a loss (loss payout). → Task 4 and Task 7.
5. **Buying with too little cash, past max level, or a car not yet unlocked:** refused with no change to cash or levels. → Task 2.

---

### Task 1: Test harness and car tuning

**Files:**
- Create: `Tests/CareerTests/CareerTests.csproj` (net8.0, NUnit 4, NUnit3TestAdapter, Microsoft.NET.Test.Sdk; `<Compile Include="$(REPO)/Assets/Scripts/Career/**/*.cs" />` and `$(REPO)/Assets/Scripts/DragDrivetrain.cs`)
- Create: `Tests/CareerTests/TuningTests.cs`
- Create: `Assets/Scripts/Career/UpgradeKind.cs`, `CarSpec.cs`, `CarStats.cs`, `Tuning.cs`
- Modify: `.claude/skills/run-dragracinggame/driver.sh` (add `test` command), `.claude/skills/run-dragracinggame/SKILL.md` (document it)
- Modify: `.gitignore` (`Tests/**/bin/`, `Tests/**/obj/`)

**Interfaces:**
- Produces:
  - `public enum UpgradeKind { Engine, Turbo, Tyres, Gearbox, Nitro }`; `public const int MaxLevel = 5` on `Tuning`.
  - `public sealed class CarSpec { string Id; string Name; int Tier; int Price; float Torque; float MaxVelocity; float Grip; }` (public fields, constructor taking all).
  - `public struct CarStats { float MaxTorque, MaxVelocity, TyreGrip, ManualShiftTime, AutoShiftTime, NitroBoost, NitroCapacity; void ApplyTo(DragDrivetrain d); }`
  - `public static CarStats Tuning.Compute(CarSpec car, int[] levels)` — `levels` indexed by `(int)UpgradeKind`, length 5.
  - `public static int Tuning.UpgradeCost(int tier, int nextLevel)`.

- [ ] **Step 1: Write the failing tests** in `TuningTests.cs`:

```csharp
[Test] public void StockCarMatchesSpec() {
    var car = new CarSpec("c", "C", 0, 0, 1600f, 85f, 1.5f);
    var s = Tuning.Compute(car, new int[5]);
    Assert.That(s.MaxTorque, Is.EqualTo(1600f)); Assert.That(s.MaxVelocity, Is.EqualTo(85f));
    Assert.That(s.TyreGrip, Is.EqualTo(1.5f)); Assert.That(s.ManualShiftTime, Is.EqualTo(0.2f));
    Assert.That(s.AutoShiftTime, Is.EqualTo(0.35f)); Assert.That(s.NitroBoost, Is.EqualTo(1.4f));
    Assert.That(s.NitroCapacity, Is.EqualTo(60f));
}
[Test] public void EachUpgradeMovesItsStat() { /* level 5 per kind vs stock:
    Engine torque ×1.30; Turbo torque ×1.20 and velocity ×1.20; Tyres grip ×1.30;
    Gearbox shift times ×0.5; Nitro boost 1.65 and capacity 110 (within 1e-4) */ }
[Test] public void UpgradeCostRisesWithLevelAndTier() {
    Assert.That(Tuning.UpgradeCost(0, 1), Is.EqualTo(300));
    Assert.That(Tuning.UpgradeCost(0, 5), Is.EqualTo(2500));
    Assert.That(Tuning.UpgradeCost(1, 1), Is.EqualTo(900));
}
[Test] public void ApplyToSetsDrivetrainFields() { /* torque, maxVelocity, tyreGrip, manualShiftTime, autoShiftTime copied */ }
```

- [ ] **Step 2: Add `driver.sh test`**: copies nothing; runs `dotnet test "$repo/Tests/CareerTests" -p:REPO="$repo" --nologo` with output in `$work/tests`. Run `driver.sh test`. Expected: build FAIL, `Tuning` not found.

- [ ] **Step 3: Implement the four Career files.** Per-level effects (starting values, tunable in Task 5): Engine +6% torque; Turbo +4% torque and +4% max velocity; Tyres +6% grip; Gearbox −10% of stock shift times per level; Nitro +0.05 boost (base 1.4) and +10 capacity (base 60). Costs: `round(BaseCost[nextLevel-1] * TierScale[tier])`, `BaseCost = {300, 600, 1000, 1600, 2500}`, `TierScale = {1, 3, 8, 20}`.

- [ ] **Step 4: Run** `driver.sh test` → all PASS; `driver.sh check` → `CHECK OK`.

- [ ] **Step 5: Commit** `Add career tuning model and a dotnet test command`.

---

### Task 2: Player profile, payouts and buying

**Files:**
- Create: `Assets/Scripts/Career/PlayerProfile.cs`, `Payouts.cs`, `RivalSpec.cs`
- Test: `Tests/CareerTests/ProfileTests.cs`

**Interfaces:**
- Consumes: `CarSpec`, `UpgradeKind`, `Tuning.UpgradeCost`, `Tuning.MaxLevel`.
- Produces:
  - `public sealed class RivalSpec { string Id; string Name; string CarId; int[] Levels; float Skill; float Reaction; float WeatherGrip; bool IsBoss; int WinReward; }`
  - `public sealed class PlayerProfile` with public fields `int Cash; string CurrentCarId; List<string> OwnedCars; Dictionary<string,int[]> Levels; int LadderIndex /* rivals beaten, 0-based across all tiers */; bool RemoveAds; bool StarterPackBought; int Sessions; int RacesSinceInterstitial; HashSet<string> FulfilledTransactions;`
  - `static PlayerProfile PlayerProfile.NewGame(CarSpec starter)` — owns starter, cash 0, all levels 0.
  - `bool TryBuyUpgrade(UpgradeKind kind, CarSpec car)`; `bool TryBuyCar(CarSpec car, bool unlocked)`; `int[] LevelsFor(string carId)`.
  - `static int Payouts.For(RivalSpec rival, int tier, bool won, int perfectShifts)` — win `WinReward`; loss `round(0.4 × WinReward)`; plus `25 × (tier + 1)` per Perfect shift.

- [ ] **Step 1: Write failing tests**: `NewGameOwnsStarterWithNoCash`; `BuyUpgradeSpendsCashAndRaisesLevel`; `BuyUpgradeRefusedWhenTooPoor` (cash and levels unchanged); `BuyUpgradeRefusedAtMaxLevel` (level 5, cash unchanged); `BuyCarRefusedWhenLocked`; `BuyCarRefusedWhenAlreadyOwned`; `BuyCarSwitchesCurrentCar`; `LossPaysFortyPercent` (WinReward 250 → 100); `PerfectShiftsAddBonus` (tier 1, 3 perfects, won, 900 → 1050).
- [ ] **Step 2: Run** `driver.sh test` → FAIL (types missing).
- [ ] **Step 3: Implement.** `TryBuyCar` sets `CurrentCarId` and creates a zeroed levels entry.
- [ ] **Step 4: Run** `driver.sh test` → PASS.
- [ ] **Step 5: Commit** `Add player profile, payouts and purchases with cash`.

---

### Task 3: Save format

**Files:**
- Create: `Assets/Scripts/Career/ProfileCodec.cs`
- Test: `Tests/CareerTests/ProfileCodecTests.cs`

**Interfaces:**
- Consumes: `PlayerProfile`.
- Produces: `public const int Version = 1`; `static string ProfileCodec.Encode(PlayerProfile p)`; `static bool ProfileCodec.TryDecode(string text, out PlayerProfile p)`.

Format: one `key=value` line per field, first line `v=1`, lists comma-separated, levels as `lv.<carId>=0,2,1,0,0`, plus a last line `sum=<FNV-1a 32 of all preceding lines>` so truncated or edited saves are detected.

- [ ] **Step 1: Write failing tests**: `RoundTripKeepsEveryField`; `TruncatedTextIsRejected`; `BadChecksumIsRejected`; `UnknownNewerVersionIsRejected` (`v=2`); `MissingOptionalKeysGetDefaults` (a v1 save without `ads=` decodes with `RemoveAds=false`); `NegativeCashIsRejected`; `LevelsOutOfRangeAreClamped` (7 → 5).
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** with `CultureInfo.InvariantCulture` for all numbers.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `Add versioned, checksummed save format`.

(The Unity side, two PlayerPrefs slots `Profile` and `Profile.bak`, is in Task 7.)

---

### Task 4: Career session

**Files:**
- Create: `Assets/Scripts/Career/Catalog.cs` (data container only; content in Task 5), `CareerSession.cs`, `RaceSetup.cs`, `RaceReward.cs`
- Test: `Tests/CareerTests/CareerSessionTests.cs`

**Interfaces:**
- Consumes: Tasks 1–3.
- Produces:
  - `public sealed class Catalog { IReadOnlyList<CarSpec> Cars; IReadOnlyList<RivalSpec> Rivals; /* Rivals[i] belongs to tier i / RivalsPerTier */ public const int RivalsPerTier = 10; CarSpec Car(string id); }` and `static Catalog Catalog.Default` (filled in Task 5; a tiny test catalog is built in the tests).
  - `public sealed class RaceSetup { CarStats Player; CarStats Rival; float RivalReaction; float RivalSkill; float WeatherGrip; RivalSpec RivalSpec; }`
  - `public sealed class RaceReward { int Cash; bool Won; bool BeatBoss; bool AdvancedLadder; }`
  - `public sealed class CareerSession(Catalog catalog, PlayerProfile profile)` with `RivalSpec NextRival`, `int Tier(RivalSpec r)`, `bool CarUnlocked(CarSpec c)` (tier 0 always; tier n after the boss ending tier n−1), `RaceSetup StartRace()` (nearest unbeaten rival; if the ladder is finished, the last boss), `RaceReward FinishRace(bool won, int perfectShifts)`, `void AbandonRace()`, `RivalSpec RivalAt(int index)` for re-racing beaten rivals, `bool RaceInProgress`.

- [ ] **Step 1: Write failing tests**: `WinAdvancesLadderAndPays`; `LossPaysButDoesNotAdvance`; `ReRacingABeatenRivalPaysButDoesNotAdvance`; `BeatingBossUnlocksNextTierCar`; `AbandonedRaceGivesNothing` (cash and ladder unchanged, `RaceInProgress` false); `FinishWithoutStartThrows` (`InvalidOperationException`); `RaceSetupUsesPlayersCurrentCarLevels`; `RaceSetupUsesRivalCarAndLevels`; `FinishedLadderKeepsOfferingLastBoss`.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement.** A foul is reported by the caller as `FinishRace(false, 0)`.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `Add career session: ladder, race setup and rewards`.

---

### Task 5: Content and the balance simulation

**Files:**
- Modify: `Assets/Scripts/Career/Catalog.cs` (`Catalog.Default` content)
- Modify: `.claude/skills/run-dragracinggame/sim/sim.csproj` (compile `Assets/Scripts/Career/**/*.cs`), `sim/Program.cs` (new `ladder` mode, ladder checks in `selftest`), `SKILL.md`
- Test: `Tests/CareerTests/CatalogTests.cs`

**Interfaces:**
- Consumes: everything from Tasks 1–4; `DragDrivetrain`.
- Produces: `Catalog.Default` with 4 cars × 10 rivals; `sim ladder`, plus ladder checks within `sim selftest`.

Starting content (tune numbers only; names are the builder's, original):

| Tier | Car price | Torque | Max vel | Grip | Win reward, rung r (0–9) |
|------|-----------|--------|---------|------|--------------------------|
| 0 | 0 | 1600 | 85 | 1.5 | round(250 × (1 + 0.12r)) |
| 1 | 15,000 | 2000 | 100 | 1.8 | base 900 |
| 2 | 60,000 | 2600 | 115 | 2.0 | base 2,400 |
| 3 | 200,000 | 3400 | 130 | 2.3 | base 6,000 |

Rung 9 of each tier is the boss (×2 reward, skill 0.95, reaction 0.20). Other rivals: skill `lerp(0.15, 0.9, r/8)`, reaction `lerp(0.55, 0.22, r/8)`, they drive their tier's car with upgrade levels rising with r. Weather is sunny unless the builder adds rain rivals; the sim honours `WeatherGrip`.

Sim definitions (mirror `Balance()` in `Program.cs`):
- **Rival run:** as today's rival formula, but with `Tuning.Compute(rival car, rival levels).ApplyTo(d)`, bias 1. For win-rate checks, sample bias ±0.05 and reaction ±0.08 as `AIOpponent.Configure` does, seeded `Random(1234)`, 200 races.
- **Good player:** manual, shift at 0.88 × maxRPM, reaction 0.25 s, launch = the 1,000-step menu value nearest `IdealLaunchRPM`, no feathering, no nitro.
- **Skilled player:** shift 0.94 × maxRPM, reaction 0.20 s, feathering 0.6.
- **Grind run:** a good player starts `NewGame`, races `NextRival` through `CareerSession`, after each race buys the cheapest affordable upgrade until none is affordable, and buys the next car as soon as it is unlocked and affordable. Perfect-shift bonus counts as 0 (good player).

- [ ] **Step 1: Write failing tests** in `CatalogTests.cs`: `FourCarsTenRivalsEach`; `LastRivalOfEachTierIsBoss`; `IdsAreUnique`; `CarPricesRiseWithTier`; `StarterCarIsFree`.
- [ ] **Step 2: Run** → FAIL. **Step 3:** fill `Catalog.Default`. **Step 4:** run → PASS.
- [ ] **Step 5: Add `sim ladder`**, printing per rival: races needed in the grind run, good-player win rate at equal levels, skilled-player win rate at equal levels (bosses), good-player win rate with +1 Engine level (bosses).
- [ ] **Step 6: Add ladder checks to `sim selftest`** (each prints PASS/FAIL like the existing ones). These encode the spec's balance rules:
  1. Grind run clears the whole ladder (no rival stuck after 30 races).
  2. Races per normal rung ≤ 5; per boss ≤ 8; races from a boss win to owning the next car count toward the next tier's first rung, ≤ 8.
  3. Normal rivals, equal levels: good-player win rate 0.45–0.70 (target 0.50–0.65).
  4. Bosses, equal levels: good player ≤ 0.40; skilled player ≥ 0.60; good player with +1 Engine ≥ 0.60.
  5. Rivals within a tier get strictly faster (median rival time).
- [ ] **Step 7: Tune** the numbers in `Catalog.cs` / `Tuning.cs` until `driver.sh sim selftest` → `SELFTEST OK`. Keep the old difficulty checks passing until Task 7 removes those tables.
- [ ] **Step 8: Run** `driver.sh test`, `driver.sh check` → pass. Commit `Add launch content and ladder balance checks`, with `sim ladder` output in the commit body.

---

### Task 6: Unity cars take upgrade stats; touch shifting

**Files:**
- Modify: `Assets/Scripts/CarPhysics.cs`, `AIOpponent.cs`, `NitroBoost.cs`, `GameManager.cs`

**Interfaces:**
- Consumes: `CarStats`.
- Produces:
  - `public void CarPhysics.ApplyStats(CarStats s)` — sets torque, max velocity, grip, shift times.
  - `public void NitroBoost.ApplyStats(CarStats s)` — sets `boostMultiplier`, `startingNitro`, refills, and re-captures its base torque/velocity from the car (today it captures once in `Start`, so stats applied later would be undone by nitro).
  - `public void AIOpponent.ConfigureRival(CarStats stats, float reaction, float skill)` — applies stats to its car, resets its captured base, then runs the existing `Configure(1f, reaction, skill)`.
  - In `GameManager`: `SHIFT ▲` and `SHIFT ▼` tap buttons (new `MakeTapButton`, sized ≥ 120 px, inside the safe area), shown only when the gearbox is manual and a race is running.

- [ ] **Step 1:** Implement the three `Apply`/`Configure` methods. **Step 2:** add the shift buttons; keep the keyboard keys.
- [ ] **Step 3: Run** `driver.sh check` → `CHECK OK`; `driver.sh sim selftest` → OK.
- [ ] **Step 4: Owner check in Unity (Device Simulator, a small phone and a notched phone):** manual gearbox → both shift buttons work during a race, are hidden in menus, don't overlap NOS/Brake or the notch.
- [ ] **Step 5: Commit** `Let cars take upgrade stats and add touch shift buttons`.

---

### Task 7: Garage, ladder and saving in the game

**Files:**
- Create: `Assets/Scripts/GarageScreen.cs` (code-built UI), `Assets/Scripts/ProfileStore.cs`
- Modify: `Assets/Scripts/GameManager.cs` (remove difficulty menu and `Difficulty*` tables; race from `CareerSession`; results panel shows cash earned), `Assets/Editor/MasterAutomator.cs` (create the garage screen), `.claude/skills/run-dragracinggame/sim/Program.cs` (drop the difficulty-table checks and `sim rivals`, now replaced by `sim ladder`), `SKILL.md`

**Interfaces:**
- Consumes: `CareerSession`, `ProfileCodec`, Task 6 methods.
- Produces:
  - `ProfileStore.Load() -> PlayerProfile` (reads `Profile`; on decode failure reads `Profile.bak`; else `NewGame`), `ProfileStore.Save(PlayerProfile)` (writes `Profile.bak` with the old value first, then `Profile`, then `PlayerPrefs.Save()`). Save after every race result and every purchase, and in `OnApplicationPause(true)`.
  - `GarageScreen` shows: current car, cash, five upgrade rows (bars + price, greyed when unaffordable or maxed), next rival with their best time, a rival list for re-racing, a car shop (locked / buy / owned), and RACE. Layout per the spec's sketch; landscape.
  - Mid-race `OnApplicationPause(true)` or quitting calls `AbandonRace()`; a red-light foul calls `FinishRace(false, 0)`.

- [ ] **Step 1:** `ProfileStore`. **Step 2:** `GarageScreen`. **Step 3:** wire `GameManager` and `MasterAutomator`. **Step 4:** update the sim and SKILL.md.
- [ ] **Step 5: Run** `driver.sh check`, `driver.sh test`, `driver.sh sim selftest` → all pass.
- [ ] **Step 6: Owner check in Unity:** fresh install → garage → race rival 1 → cash shown → buy an upgrade → quit and reopen → cash, levels and ladder kept; background the app mid-race → no reward; red-light → loss payout.
- [ ] **Step 7: Commit** `Add garage, rival ladder and saved career`.

---

### Task 8: Ads and consent

**Files:**
- Create: `Assets/Scripts/Career/AdPolicy.cs`, `Assets/Scripts/Ads/IAdService.cs`, `Ads/FakeAdService.cs`, `Ads/LevelPlayAdService.cs` (whole file inside `#if DRAG_ADS`)
- Modify: `GarageScreen.cs`, `GameManager.cs` (results panel buttons)
- Test: `Tests/CareerTests/AdPolicyTests.cs`

**Interfaces:**
- Produces:
  - `static bool AdPolicy.CanShowInterstitial(PlayerProfile p, double secondsSinceLastAd)` — false if `RemoveAds`, `Sessions <= 1`, `RacesSinceInterstitial < 3`, or `secondsSinceLastAd < 120`.
  - `enum RewardedOffer { DoubleWinnings, NitroRefill, BossRetry }`.
  - `interface IAdService { void Init(Action ready); bool RewardedReady { get; } void ShowRewarded(Action<bool> completed); bool InterstitialReady { get; } void ShowInterstitial(Action closed); }` — `completed(true)` only when the user finished the ad.
  - Interstitial only on results → garage. Rewarded buttons: Double Winnings (results panel, once per race), Nitro Refill (garage, before a race), Boss Retry (results after a boss loss: re-race with the same setup, without the loss payout being added again). Hidden when `RewardedReady` is false.
- Owner steps: create the LevelPlay app and AdMob app, add the LevelPlay package and the Google Mobile Ads plugin (which includes UMP), add the `DRAG_ADS` define. Show the UMP consent form before `IAdService.Init`, following LevelPlay's current AdMob-mediation consent guide.

- [ ] **Step 1: Failing tests**: `NoInterstitialInFirstSession`; `NoInterstitialWithRemoveAds`; `NeedsThreeRacesAndTwoMinutes`; `AllowedOtherwise`.
- [ ] **Step 2: Run** → FAIL. **Step 3:** implement `AdPolicy`. **Step 4:** run → PASS.
- [ ] **Step 5:** `IAdService`, `FakeAdService` (editor/no-package default: rewarded always "completes" after 1 s, toggle to simulate not-ready/closed-early), `LevelPlayAdService`; wire the buttons.
- [ ] **Step 6: Run** `driver.sh check` (without `DRAG_ADS`) → OK.
- [ ] **Step 7: Owner check on a device in airplane mode:** game plays, no ad buttons, no errors. Online with test ads: rewarded closed early → no reward; finished → reward once.
- [ ] **Step 8: Commit** `Add rewarded and interstitial ads behind a pacing policy`.

---

### Task 9: In-app purchases

**Files:**
- Create: `Assets/Scripts/Career/Products.cs`, `Assets/Scripts/Store/IPurchaseService.cs`, `Store/FakePurchaseService.cs`, `Store/UnityPurchaseService.cs` (inside `#if DRAG_IAP`)
- Modify: `GarageScreen.cs` (shop tab, Restore Purchases button), `CareerSession.cs` (starter-pack offer after the first boss)
- Test: `Tests/CareerTests/ProductsTests.cs`

**Interfaces:**
- Produces:
  - Product IDs: `remove_ads` (non-consumable), `cash_small` / `cash_medium` / `cash_large` (consumable: 5,000 / 30,000 / 150,000), `starter_pack` (non-consumable, one time: 20,000 cash + the tier-1 car), `car_<id>` (non-consumable, tiers 1–3: grants the car once its tier is unlocked; before that it isn't offered).
  - `static bool Products.Fulfill(string productId, string transactionId, PlayerProfile p, Catalog c)` — returns false and changes nothing if `transactionId` is already in `FulfilledTransactions`; otherwise grants and records it.
  - `interface IPurchaseService { void Init(Action ready); string PriceText(string productId); void Buy(string productId); void Restore(); event Action<string,string> Purchased /* productId, transactionId */; }`
  - `UnityPurchaseService` marks a purchase complete with the store only after `Fulfill` and `ProfileStore.Save` have run, so an app killed mid-purchase gets it again on next launch.
- Owner steps: create the products in Play Console, add the Unity IAP package, add the `DRAG_IAP` define.

- [ ] **Step 1: Failing tests**: `CashPackGrantsCash`; `SameTransactionTwiceGrantsOnce`; `RemoveAdsSetsFlag`; `StarterPackOnlyOnce`; `CarProductRefusedWhileTierLocked`; `UnknownProductChangesNothing`.
- [ ] **Step 2: Run** → FAIL. **Step 3:** implement `Products`. **Step 4:** run → PASS.
- [ ] **Step 5:** services and the shop UI; prices come from `PriceText` (never hard-coded).
- [ ] **Step 6: Run** `driver.sh check` → OK.
- [ ] **Step 7: Owner check with Play license testers:** each product buys and grants once; Restore brings back Remove Ads and cars after a reinstall.
- [ ] **Step 8: Commit** `Add in-app purchases with once-only fulfilment`.

---

### Task 10: Art and polish

**Files:**
- Create: `Assets/ThirdParty/LICENSES.md`
- Modify: `Assets/Scripts/Career/CarSpec.cs` (add `string ModelPath`, a `Resources` path), `Assets/Editor/MasterAutomator.cs` and a small `CarVisual.cs` (swap the car body for the model at runtime, falling back to today's primitives when the model is missing), camera shake on launch and shifts, tyre-smoke and nitro flame effects.

- [ ] **Step 1: Owner:** buy or pick an Asset Store low-poly car pack whose licence allows use in a sold game; note it in `LICENSES.md`; import it under `Assets/ThirdParty/`.
- [ ] **Step 2:** implement the model swap with fallback, then the effects.
- [ ] **Step 3: Run** `driver.sh check` → OK.
- [ ] **Step 4: Owner check in Unity:** all four cars and rival cars show their models; a missing model shows the old shapes, not an error.
- [ ] **Step 5: Commit** `Add car models and race effects`.

---

### Task 11: Android release build and store listing

**Files:**
- Modify: `ProjectSettings/ProjectSettings.asset` (company/product name, `applicationIdentifier`, landscape only, IL2CPP, ARM64, the target API level Google Play currently requires, app icon)
- Create: `docs/privacy-policy.md` (what the ad and purchase SDKs collect, contact address supplied by the owner), `docs/store-listing.md` (title, short and full description, Data safety answers, content-rating answers, screenshot shot list)

- [ ] **Step 1:** settings and documents. The upload keystore is created and kept by the owner, never committed.
- [ ] **Step 2: Run** `driver.sh check`, `test`, `sim selftest` → all pass.
- [ ] **Step 3: Owner:** build an `.aab` in Unity; upload to the Play **internal test** track; install from the Play link on two phones; run the Task 6–9 owner checks again on the store build.
- [ ] **Step 4: Commit** `Add Android release settings, privacy policy and store listing`.
- [ ] **Step 5: Owner:** closed test (Play requires a closed test with testers before production for new personal accounts; check the current rule in Play Console), then submit to production. Claude does not submit.

---

### Task 12: Launch marketing

**Files:**
- Create: `docs/launch-marketing.md`

- [ ] **Step 1:** write a short plan: 5 clip ideas (perfect-shift launches, boss wins, before/after upgrade times), where to post (YouTube Shorts, TikTok), a posting schedule for launch week, and the numbers to watch afterwards (day-1 and day-7 retention and purchases in Play Console; ad revenue per user in LevelPlay) with what each would change in Task 5's tuning.
- [ ] **Step 2: Commit** `Add launch marketing plan`.
