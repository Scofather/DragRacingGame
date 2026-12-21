# Release setup — steps only the owner can do

Claude prepared the code and settings; these steps need your accounts and are yours to do. Claude
never uploads or submits.

## 1. Player settings (already set, check them)

`Edit → Project Settings → Player → Android`:
- Company `Scofather`, product `Quarter Mile Rivals`, package `com.scofather.quartermilerivals`.
  **The package name can never change once uploaded to Play**, so change it now if you want another.
- Version 1.0.0, bundle version code 1 (raise it for every upload).
- Landscape only (portrait rotation off), IL2CPP, ARM64, minimum API 26, target API 36 (Google
  Play's rule for new apps since 31 August 2026).
- **Icon:** not set yet. Add a 1024×1024 PNG under `Assets/Art/`, then set it under Player → Icon
  (default icon plus the Android adaptive icon layers).

## 2. Upload key

`Player → Publishing Settings → Keystore Manager → Create new`. Keep the keystore file and its
passwords **outside the repository** (a password manager plus an offline backup). Don't commit
them. Turn on Play App Signing when you first upload, so losing the upload key can be fixed.

## 3. Ads (LevelPlay + AdMob)

1. Create the app in the LevelPlay dashboard, and add AdMob as a network (an AdMob app with
   rewarded and interstitial units).
2. Install the **Ads Mediation (LevelPlay)** package and the **Google Mobile Ads** package (it
   carries the UMP consent SDK), plus the AdMob adapter, through the LevelPlay Integration Manager.
3. Put the app key and ad unit IDs in `Assets/Scripts/Ads/AdConfig.cs`.
4. In AdMob → Privacy & messaging, create a GDPR consent message (EEA/UK/Switzerland).
5. Add `DRAG_ADS` to `Player → Scripting Define Symbols` for Android.
6. Add your test phones as test devices in LevelPlay and AdMob before you tap any ads.

## 4. Purchases (Unity IAP)

1. Install **In-App Purchasing** from the Package Manager, then add `DRAG_IAP` to the scripting
   define symbols.
2. In Play Console, create the products listed in `docs/store-listing.md` with exactly those IDs.
   (Play only lets you create products after the first build with billing is uploaded.)
3. Add your Google account as a licence tester (Play Console → Settings → License testing).

## 5. Build and test

1. `File → Build Profiles → Android`, tick **Build App Bundle (Google Play)**, build the `.aab`.
2. Upload it to the **internal test** track; install from the Play link on two phones.
3. Run the device checklists again on the store build: shift buttons and notch layout, garage
   save/reload, backgrounding mid-race, a red-light foul, airplane mode, a rewarded ad closed
   early, a test purchase, uninstall/reinstall and restore.
4. Fill in `docs/privacy-policy.md`, host it (e.g. GitHub Pages), and complete the store listing,
   Data safety and content rating from `docs/store-listing.md`.
5. Closed test with testers (Play requires one before production for new personal developer
   accounts; check the current numbers in Play Console), then submit to production yourself.
