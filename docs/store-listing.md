# Google Play store listing — Quarter Mile Rivals

Draft text for the owner to paste into Play Console. Everything here should be checked against the
build you upload; the owner submits, not Claude.

## App details

- **App name** (30 max): `Quarter Mile Rivals`
- **Short description** (80 max):
  `Nail the launch, hit perfect shifts and beat 40 rivals in quarter-mile duels.`
- **Category:** Game → Racing. **Tags:** Drag racing, Racing, Cars, Offline.
- **Full description** (4000 max):

```
Launch hard. Shift perfectly. Beat your rival to the line.

Quarter Mile Rivals is a head-to-head drag racing game where timing wins races. Pick your launch
RPM, react to the lights, and hit each gear change in the green for a PERFECT shift.

• 40 rivals across 4 tiers, each tier ending with a boss
• 9 cars to earn, from a street coupe to a hypercar
• Upgrade engine, turbo, tyres, gearbox and nitro, 5 levels each
• Manual or automatic gearbox, with launch control
• Rain, dusk and dry tracks that change your grip
• Plays offline. No energy timers. No loot boxes.

Every rival can be beaten with skill and the upgrades you earn by racing. Cash packs and the
starter pack only save you time; nothing in the shop is locked away from free players.
```

## Graphics (owner makes these)

- App icon 512×512 PNG; feature graphic 1024×500.
- Phone screenshots, landscape 1920×1080, at least 4. Shot list:
  1. The Christmas-tree lights, both cars staged (shows the head-to-head).
  2. Mid-race at high speed with the gauge in the green zone and "PERFECT" on screen.
  3. Nitro firing (flame and camera shake).
  4. Garage: upgrade levels and cash.
  5. Finish panel with a win, the time and the cash earned.
  6. A boss intro / rival name in the garage.
- Optional 30-second trailer: use clip ideas 1–3 from `docs/launch-marketing.md`.

## Data safety form

| Question | Answer |
|---|---|
| Does your app collect or share user data? | Yes (through the ads SDK) |
| Is all collected data encrypted in transit? | Yes |
| Can users request deletion? | Career data is on the device only; uninstalling deletes it. Point to the ad providers' policies for ad data. |
| Location → Approximate location | Collected and shared; Advertising or marketing, Fraud prevention. Not required: optional (consent) |
| Device or other IDs | Collected and shared; Advertising or marketing, Analytics, Fraud prevention |
| App activity → App interactions | Collected and shared; Advertising or marketing, Analytics |
| App info and performance → Crash logs, Diagnostics | Collected; Analytics |
| Financial info → Purchase history | Collected (on device, by Google Play Billing); App functionality |
| Personal info, messages, photos, contacts, health | Not collected |

Check this against the current LevelPlay and AdMob data-disclosure pages for the SDK versions you
install: they publish the exact entries to tick.

## Content rating questionnaire (IARC)

- Category: Game.
- Violence: none. Blood: none. Sexuality, nudity, language, drugs, alcohol, tobacco: none.
- Gambling: no simulated gambling; no random rewards for money.
- User interaction: none (no chat, no user-generated content, no sharing of location).
- In-app purchases: yes. Ads: yes.
- Expected rating: Everyone / PEGI 3.

## Other Play Console sections

- **Ads:** Yes, the app contains ads. Where consent is required, the garage shows an "AD PRIVACY" button that reopens the consent choice.
- **Target audience:** 13+ (keeps the game out of the Families programme rules for ad SDKs).
- **Privacy policy URL:** host `docs/privacy-policy.md` (for example with GitHub Pages) after
  filling in the bracketed fields.
- **In-app products** (IDs must match `Assets/Scripts/Career/Products.cs`): `remove_ads`
  (non-consumable), `cash_small`, `cash_medium`, `cash_large` (consumable), `starter_pack`
  (non-consumable), `car_kestrel_r`, `car_ironclad_gt`, `car_halcyon_x`, `car_kurogane_kx`,
  `car_monarch_rs8`, `car_nordic_680`, `car_aether_v12` (non-consumable). Prices are set in Play Console.
