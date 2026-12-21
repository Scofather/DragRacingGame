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
    private Action<bool> lateReward;   // the last closed-without-reward view, in case its reward is late
    private float rewardedRetryAt = -1f, interstitialRetryAt = -1f;
    private float rewardedBackoff = 5f, interstitialBackoff = 5f;

    public bool RewardedReady
    {
        get
        {
            if (rewarded == null) return false;
            RetryIfDue(rewarded.LoadAd, ref rewardedRetryAt);
            return rewarded.IsAdReady();
        }
    }

    public bool InterstitialReady
    {
        get
        {
            if (interstitial == null) return false;
            RetryIfDue(interstitial.LoadAd, ref interstitialRetryAt);
            return interstitial.IsAdReady();
        }
    }

    // A failed load is retried when the game next asks (the garage asks every frame), with a backoff
    // from 5 s to 60 s, so ads come back after the network does.
    private static void RetryIfDue(Action load, ref float retryAt)
    {
        if (retryAt < 0f || Time.realtimeSinceStartup < retryAt) return;
        retryAt = -1f;
        load();
    }

    private static void ScheduleRetry(ref float retryAt, ref float backoff)
    {
        retryAt = Time.realtimeSinceStartup + backoff;
        backoff = Mathf.Min(backoff * 2f, 60f);
    }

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
            rewarded.OnAdRewarded += (_, __) => OnRewarded();
            rewarded.OnAdClosed += _ => FinishRewarded();
            rewarded.OnAdDisplayFailed += _ => FinishRewarded();
            rewarded.OnAdLoaded += _ => rewardedBackoff = 5f;
            rewarded.OnAdLoadFailed += _ => ScheduleRetry(ref rewardedRetryAt, ref rewardedBackoff);
            rewarded.LoadAd();

            interstitial = new LevelPlayInterstitialAd(AdConfig.InterstitialAdUnitId);
            interstitial.OnAdClosed += _ => FinishInterstitial();
            interstitial.OnAdDisplayFailed += _ => FinishInterstitial();
            interstitial.OnAdLoaded += _ => interstitialBackoff = 5f;
            interstitial.OnAdLoadFailed += _ => ScheduleRetry(ref interstitialRetryAt, ref interstitialBackoff);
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
        lateReward = null;
        rewarded.ShowAd();
    }

    public void ShowInterstitial(Action closed)
    {
        if (!InterstitialReady) { closed(); return; }
        interstitialDone = closed;
        interstitial.ShowAd();
    }

    // The SDK doesn't promise the reward event comes before the close, so a reward that arrives after
    // the close is still paid (callers then see false followed by true).
    private void OnRewarded()
    {
        rewardEarned = true;
        var late = lateReward;
        lateReward = null;
        late?.Invoke(true);
    }

    private void FinishRewarded()
    {
        var done = rewardedDone;
        rewardedDone = null;
        if (done == null) return;
        if (!rewardEarned) lateReward = done;
        rewarded.LoadAd(); // the next one
        done(rewardEarned);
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
