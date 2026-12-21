#if DRAG_ADS
using System;
using GoogleMobileAds.Ump.Api;
using Unity.Services.LevelPlay;
using UnityEngine;

/// <summary>Real ads: Unity LevelPlay (with AdMob in its mediation). Asks for consent first with
/// Google's UMP form (shown only where the law needs it, e.g. EU/UK), then starts LevelPlay, which
/// reads the consent the form stores. Written against LevelPlay 8.x and Google Mobile Ads 9.x;
/// check both against their current docs when installing, since only this file touches them.</summary>
public sealed class LevelPlayAdService : IAdService
{
    private LevelPlayRewardedAd rewarded;
    private LevelPlayInterstitialAd interstitial;
    private Action<bool> rewardedDone;
    private bool rewardEarned;
    private Action interstitialDone;

    public bool RewardedReady => rewarded != null && rewarded.IsAdReady();
    public bool InterstitialReady => interstitial != null && interstitial.IsAdReady();

    public bool PrivacyOptionsRequired =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public void ShowPrivacyOptions()
    {
        ConsentForm.ShowPrivacyOptionsForm(error =>
        {
            if (error != null) Debug.LogWarning("Privacy options form failed: " + error.Message);
        });
    }

    public void Init(Action ready)
    {
        if (string.IsNullOrEmpty(AdConfig.LevelPlayAppKey)) { ready(); return; }
        ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
        {
            if (updateError != null) Debug.LogWarning("Consent info update failed: " + updateError.Message);
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
            {
                if (formError != null) Debug.LogWarning("Consent form failed: " + formError.Message);
                if (ConsentInformation.CanRequestAds()) StartLevelPlay(ready);
                else ready(); // no consent to ask for ads: play on without them
            });
        });
    }

    private void StartLevelPlay(Action ready)
    {
        LevelPlay.OnInitSuccess += _ =>
        {
            rewarded = new LevelPlayRewardedAd(AdConfig.RewardedAdUnitId);
            rewarded.OnAdRewarded += (_, __) => rewardEarned = true;
            rewarded.OnAdClosed += _ => FinishRewarded();
            rewarded.OnAdDisplayFailed += _ => FinishRewarded();
            rewarded.OnAdLoadFailed += _ => { };
            rewarded.LoadAd();

            interstitial = new LevelPlayInterstitialAd(AdConfig.InterstitialAdUnitId);
            interstitial.OnAdClosed += _ => FinishInterstitial();
            interstitial.OnAdDisplayFailed += _ => FinishInterstitial();
            interstitial.LoadAd();
            ready();
        };
        LevelPlay.OnInitFailed += error => { Debug.LogWarning("LevelPlay init failed: " + error); ready(); };
        LevelPlay.Init(AdConfig.LevelPlayAppKey);
    }

    public void ShowRewarded(Action<bool> completed)
    {
        if (!RewardedReady) { completed(false); return; }
        rewardedDone = completed;
        rewardEarned = false;
        rewarded.ShowAd();
    }

    public void ShowInterstitial(Action closed)
    {
        if (!InterstitialReady) { closed(); return; }
        interstitialDone = closed;
        interstitial.ShowAd();
    }

    private void FinishRewarded()
    {
        var done = rewardedDone;
        rewardedDone = null;
        rewarded.LoadAd(); // the next one
        done?.Invoke(rewardEarned);
    }

    private void FinishInterstitial()
    {
        var done = interstitialDone;
        interstitialDone = null;
        interstitial.LoadAd();
        done?.Invoke();
    }
}
#endif
