# Launch marketing — Quarter Mile Rivals

Small budget, short vertical clips. The game's hook is the feeling of a perfect launch and a
perfect shift, so every clip shows one in the first two seconds.

## Five clip ideas (15–30 s, vertical 1080×1920)

Record with the editor at 60 fps (or the phone's screen recorder) with sound on.

1. **The perfect run.** Lights drop, PERFECT launch, every shift PERFECT, win by a car length.
   On-screen text: "Can you hit every shift?"
2. **Boss fight.** A tier boss (e.g. Queen Aurelia) beaten by a hundredth of a second. Freeze on the
   finish-line photo, then show both times.
3. **Before / after upgrades.** The same rival raced twice: stock car loses, the car with three
   upgrades wins. Split-screen times in the corner.
4. **Fail compilation.** Red-light fouls, a missed shift into the red, wheelspin off the line, then
   one clean run at the end. Comedy pulls more views than skill clips.
5. **"Rate my reaction time."** Just the lights and the launch, with the reaction time big on
   screen. Ask viewers to comment their own best. Cheap to make, invites replies.

## Where to post

- **YouTube Shorts** and **TikTok**: the same clip on both, native upload (no watermarks).
- Instagram Reels if time allows (cross-post the TikTok file).
- One post in r/AndroidGaming's self-promotion thread, and in r/IndieGaming on launch day.
- Put the Play Store link in the channel bio/description; TikTok doesn't allow clickable links
  in captions.

## Launch week schedule

| Day | Post |
|---|---|
| Launch −3 | Clip 5 ("rate my reaction time"), says "out this week" |
| Launch −1 | Clip 1 (perfect run) |
| Launch day | Clip 2 (boss) + Reddit posts + store link everywhere |
| +1 | Clip 4 (fails) |
| +3 | Clip 3 (before/after upgrades) |
| +5 | Repost whichever clip got the most views, with a new caption |
| +7 | Read the numbers below; decide whether to keep posting daily |

Reply to every comment in the first week; ask for store reviews only inside the game's flow, never
for rewards (Play policy forbids paying for reviews).

## Numbers to watch, and what each one changes

Play Console (Statistics, Retention, Financial reports) and the LevelPlay dashboard. Wait for at
least ~200 installs before tuning on them.

| Number | Healthy for a small arcade racer | If low, change (in `CatalogDefault.cs` / `Tuning.cs`, then `driver.sh sim ladder`) |
|---|---|---|
| Day-1 retention | 30%+ | First rivals too hard or too slow: lower early `RivalSkill`, raise `RewardBase[0]` |
| Day-7 retention | 8–12%+ | Mid-tier grind too long: raise rewards or cut `TierScale` for tiers 1–2 |
| Where players stop | Smooth drop | The game sends no analytics, so read it from reviews and comments that name a rival; then lower that rival's skill or points |
| Rewarded ads per daily user | 1–3 | Offers not wanted: make the nitro or double-cash rewards bigger |
| Ad revenue per daily user (LevelPlay ARPDAU) | $0.02–0.08 | Low fill: check AdMob mediation and the consent rate before adding more ads |
| Purchase conversion (buyers / installs) | 1–3% | Starter pack too dear or too weak: change its price in Play Console first, not the game |
| One-star reviews mentioning "pay to win" or "too hard" | Few | Re-run `driver.sh sim ladder` and loosen the rival that players name |

Balance rules from the spec stay: every rival beatable by skill plus the upgrades free play earns,
and paying only saves races. Any tuning change must still pass `driver.sh sim selftest`.
