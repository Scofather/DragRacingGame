# Drag Racer: Mobile Launch & Monetization — Design

Date: 2026-12-19 · Status: draft for approval

## Intent

Make real money from the drag racer on phones. Players stay for **faster
cars and beating tougher rivals**. The game must be **challenging but
beatable**, and players can pay to progress faster (cash and car sales).

## Goals

- A rival ladder players climb by racing, earning cash and upgrading.
- Upgrades that change the real physics, not cosmetic numbers.
- Rewarded ads, interstitials (lightly) and in-app purchases.
- Touch-complete controls, including manual shifting.
- Store-ready art and a Google Play launch, then the App Store.

## Non-goals (for launch)

- Online multiplayer, leaderboards, accounts, cloud saves.
- Car painting/cosmetics shop, events, season passes (candidates for updates).
- New tracks: one drag strip with the existing weather options.

## Anti-goals (a failure even if it "works")

- **Pay-walls:** any rival that a free player can't beat in reasonable time.
- **Random purchases:** no loot boxes or gacha. Everything sold is shown up front.
- **Ad spam:** no ad during or straight before a race; no ad in the first session.
- **Lost progress:** a save that resets or a purchase that doesn't arrive.

## Constraints

- Unity 6000.6.2f1; existing physics (`DragDrivetrain`, `CarPhysics`), AI
  (`AIOpponent`), shift grading and code-built scene (`MasterAutomator`) stay.
- Publishing stays manual: the builder prepares builds and listings; the
  owner submits.
- Store requirements: privacy policy, Google Play Data safety form, ad
  consent prompt (EU/UK), age rating questionnaire, Apple's "restore
  purchases" button.

## Approaches

| | Approach | Trade-off |
|-|----------|-----------|
| **A (chosen)** | Build on the existing code: economy as plain, unit-tested C#; garage and ladder screens built in code like today's menus; Unity Ads (LevelPlay, with AdMob in its mix) and Unity IAP; Asset Store low-poly cars | Keeps tuned physics, economy is testable; code-built UI needs care to look polished |
| B | Split into menu/garage/race scenes with editor-built UI | Easier UI polish, but a big rewrite before any money feature |
| C | Start from a store-bought drag racing kit | Fast art/menus, but throws away own physics and looks like other kit games |

Picked A (Claude's call, owner didn't object): keeps the owner's work and
lets the money rules be tested.

## The game, as the player meets it

**Loop:** race rival → win cash → upgrade → beat a tougher rival → every
few rivals, beat a boss → unlock and buy a faster car.

**Rival ladder:** about 10 named rivals per car tier, a boss at the end of
each tier. Each rival has a set car, upgrade levels and AI skill
(`speedBias`, `reactionDelay`, `skill`). Beaten rivals can be re-raced for
cash (grinding is always possible).

**Upgrades:** engine, turbo, tyres, gearbox, nitro; 5 levels each per car.
Each maps to physics fields (`maxTorque`, `tyreGrip`, gear ratios /
shift speed, `boostMultiplier` and nitro capacity). Costs rise per level.

**Cars:** 3–4 at launch, starter to supercar; each tier unlocked by its boss
and bought with cash (or bought directly with a purchase).

**Cash:** win pays full, a loss still pays ~40% (no dead ends), small bonus
per Perfect shift.

**Garage screen:** car, cash, upgrade bars with prices, next rival and their
best time, RACE button (see the sketch in the conversation).

## Challenging but beatable: the balance rules

These are testable targets, not vibes:

1. Every rival is beatable by a **"good" player** (reaction ~0.25 s, mostly
   Good shifts) using only cash a free player could have earned.
2. Reaching the upgrades needed for the next rival takes **at most ~3–5
   races** of free play for normal rivals, ~6–8 for bosses.
3. A rival should beat a good player at **equal upgrades** often enough to
   feel like a fight (target: player wins ~50–65%); upgrading one step past
   that makes it clearly winnable.
4. Bosses need either near-Perfect shifting **or** one extra upgrade step,
   so skill is a real shortcut past grinding.
5. Paying only **skips races**, it never unlocks anything a free player can't.

Enforced by an automated balance simulation: a scripted "good driver" runs
the ladder headlessly with free-earned cash and must clear every rung
within the race budgets above. Failing the sim fails the build check.

## Monetization

- **Rewarded ads (player chooses):** double winnings, refill nitro before a
  race, free retry of a lost boss race.
- **Interstitials:** at most one every few races, only on the results →
  garage transition, never in the first session; removed by "Remove Ads".
- **Purchases (Unity IAP, all shown up front):** Remove Ads; cash packs
  (3 sizes); a one-time Starter Pack (cash + early car, offered after the
  first boss); direct car unlocks.
- Restore Purchases button (Apple requirement).

## Controls

Hold-to-gas already works. Add touch shift up/down buttons (or swipe) so
manual gearbox works on phones; check button sizes and layout on small and
notched screens; landscape only.

## Art and polish

Replace primitive car models with Asset Store low-poly cars (permissive
licence, cheap or free; licence noted in the repo). Improve strip, lights,
camera shake and launch effects enough for good store screenshots.

## Saves

Local save of cash, owned cars, upgrade levels, ladder progress and
purchases (extend today's `PlayerPrefs` use; versioned so updates don't
wipe progress). Non-consumable purchases are restored from the store.

## Launch

1. Google Play first ($25 one-time): internal test track, then closed
   test, then production.
2. App Store after ($99/yr), once Play numbers look healthy.
3. Launch marketing: short gameplay clips (boss wins, perfect shifts) for
   YouTube Shorts / TikTok, store screenshots and trailer.
4. Track: day-1/day-7 retention, ad revenue per player, purchase rate —
   used to retune the economy after launch.

## Left to the builder

- Exact numbers (prices, cash payouts, rival stats), as long as the balance
  rules and simulation pass.
- Rival names and car names (original, no real brands or trademarks).
- Exact UI layout within the existing code-built style.
- Which Asset Store car pack, within the licence rule.
- Order of work, subject to: touch controls and economy before ads/IAP,
  balance sim before tuning numbers.
